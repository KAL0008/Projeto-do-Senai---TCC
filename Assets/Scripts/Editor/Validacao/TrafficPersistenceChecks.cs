using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public static class TrafficPersistenceChecks
{
    static GridCell.CellType Road(int r,int c)
    {
        if((r==4&&(c==0||c==8))||(c==4&&(r==0||r==8)))return GridCell.CellType.TrafficAccess;
        return r==2||r==4||r==6||c==2||c==4||c==6?GridCell.CellType.Road:GridCell.CellType.Empty;
    }
    public static List<string> RunChecks()
    {
        const float cell=70,dt=.05f;
        var results=new List<string>();
        Action<bool,string> check=(ok,label)=>{if(!ok)throw new Exception(label);results.Add("PASS "+label);};
        var config=new TrafficSettings{maxVehicles=40,intensity=1,stuckTimeout=10,tripTimeout=30};
        var original=TrafficRoadNetwork.Build(9,9,cell,Road);var sim=new TrafficSimulation(config,108);sim.Rebuild(original,true);
        var exited=new HashSet<int>();
        sim.AgentExited+=car=>{
            exited.Add(car.Id);
            if(!sim.Network.Portals.Any(p=>Vector2.Distance(car.Position,p.ExitPosition)<12))throw new Exception("Carro removido dentro do mapa");
        };
        Action tick=()=>{
            var active=sim.Agents.Select(a=>a.Active).ToArray();exited.Clear();sim.Step(dt);
            foreach(var car in sim.Agents)
            {
                if(active[car.Id]&&!car.Active&&!exited.Contains(car.Id))throw new Exception("Carro desapareceu sem alcançar uma saída");
                if(car.Active&&(car.Alpha<.999f||car.State==TrafficDrivingState.Recovering))throw new Exception("Carro ficou transparente em uma fila");
            }
        };
        for(int i=0;i<240;i++)tick();
        for(int cycle=0;cycle<20;cycle++)
        {
            var before=sim.Agents.Where(a=>a.Active).ToDictionary(a=>a.Id,a=>a.Position);
            var closed=new HashSet<Vector2Int>();
            foreach(var node in original.Nodes)
            {
                if(Road(node.Row,node.Column)!=GridCell.CellType.Road||sim.IsRoadInUse(node.Row,node.Column))continue;
                closed.Add(new Vector2Int(node.Row,node.Column));if(closed.Count==2)break;
            }
            var changed=TrafficRoadNetwork.Build(9,9,cell,(r,c)=>closed.Contains(new Vector2Int(r,c))?GridCell.CellType.Blocked:Road(r,c));
            sim.Rebuild(changed,false);
            foreach(var entry in before){var car=sim.Agents[entry.Key];check(car.Active&&Vector2.Distance(car.Position,entry.Value)<.001f&&car.Alpha==1,"Troca de bloqueios preserva o carro "+entry.Key+" ciclo "+cycle);}
            for(int i=0;i<150;i++)tick();
        }
        check(sim.Exited>20,"Carros continuam saindo pelas bordas após vinte mudanças de bloqueios");
        // Force an external closure into a live route, then reopen it. The car must wait visibly.
        sim.Rebuild(original,false);
        TrafficSimulation.Agent affected=null;Vector2Int blocked=default;
        foreach(var car in sim.Agents.Where(a=>a.Active))
        {
            foreach(var sample in car.Samples.Skip(car.SampleIndex))if(sample.Distance>car.Progress+cell*2&&Road(sample.Row,sample.Column)==GridCell.CellType.Road)
            {affected=car;blocked=new Vector2Int(sample.Row,sample.Column);break;}
            if(affected!=null)break;
        }
        check(affected!=null,"Cenário encontra uma rota ativa para verificar bloqueio externo");
        Vector2 previous=affected.Position;
        var forced=TrafficRoadNetwork.Build(9,9,cell,(r,c)=>r==blocked.x&&c==blocked.y?GridCell.CellType.Blocked:Road(r,c));
        sim.Rebuild(forced,false);
        check(affected.Active&&Vector2.Distance(previous,affected.Position)<.001f,"Bloqueio externo não apaga nem teleporta o carro");
        sim.Demand=0;for(int i=0;i<1000;i++)tick();
        check(affected.Active&&affected.Alpha==1,"Carro aguarda o bloqueio além dos antigos limites de tempo");
        sim.Rebuild(original,false);for(int i=0;i<6000&&sim.ActiveCount>0;i++)tick();
        check(sim.ActiveCount==0&&sim.ReservedIntersections==0,"Reabrir as vias permite escoar o trânsito sem apagar carros");
        check(sim.Recovered==0,"Nenhuma recuperação apaga carros de uma fila");
        var limited=new TrafficSimulation(config,116){VehicleLimit=8};limited.Rebuild(original,true);
        int peak=0;
        for(int i=0;i<6000;i++){limited.Step(dt);peak=Mathf.Max(peak,limited.ActiveCount);}
        check(peak<=8&&limited.Exited>20,"Planejamento prolongado mantém frota limitada e saídas reais");
        int retained=limited.ActiveCount;limited.VehicleLimit=3;
        check(limited.ActiveCount==retained,"Reduzir limite não remove carros existentes");
        for(int i=0;i<4000;i++)limited.Step(dt);
        check(limited.ActiveCount<=3&&limited.Recovered==0,"Frota menor se ajusta pelas saídas sem desaparecimentos");
        check(UrbanTrafficManager.GetVehicleLimit(1,90,48)==8
            &&UrbanTrafficManager.GetVehicleLimit(2,40,48)==14
            &&UrbanTrafficManager.GetVehicleLimit(5,90,16)==16,
            "Limites respeitam introdução, tamanho do mapa e capacidade configurada");
        return results;
    }
}
