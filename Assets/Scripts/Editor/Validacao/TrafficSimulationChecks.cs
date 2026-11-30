using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
public static class TrafficSimulationChecks
{

    public static void Run(){Debug.Log(string.Join("\n",RunChecks()));}
    public static List<string> RunChecks()
    {
        var result=TrafficRoadNetworkChecks.RunModelChecks();
        Action<bool,string> check=(ok,msg)=>{if(!ok)throw new Exception(msg);result.Add("PASS "+msg);};
        Func<int,int,GridCell.CellType> type=(r,c)=>r==3||c==3?(r==0||c==0||r==6||c==6?GridCell.CellType.TrafficAccess:GridCell.CellType.Road):GridCell.CellType.Empty;
        var network=TrafficRoadNetwork.Build(7,7,70,type);
        var config=new TrafficSettings{maxVehicles=40};var sim=new TrafficSimulation(config,42);sim.Rebuild(network,true);
        bool overlap=false,offRoad=false;int maxLevel=0,peak=0;int turns=0;
        sim.AgentExited+=a=>{if(Vector2.Distance(a.Position,network.Portals[a.Exit].ExitPosition)>12)throw new Exception("Saída longe da borda");};
        for(int tick=0;tick<2400;tick++)
        {
            sim.Step(.05f);peak=Math.Max(peak,sim.ActiveCount);foreach(var state in sim.States)maxLevel=Math.Max(maxLevel,state.Level);
            foreach(var a in sim.Agents)if(a.Active&&a.State!=TrafficDrivingState.Recovering)
            {
                if(a.State==TrafficDrivingState.Turning)turns++;
                int row=Mathf.RoundToInt(a.Position.y/70+3),col=Mathf.RoundToInt(a.Position.x/70+3);
                if(row>=0&&row<7&&col>=0&&col<7&&!network.TryGetNode(row,col,out _))offRoad=true;
                foreach(var b in sim.Agents)if(b.Active&&b.Id>a.Id&&b.State!=TrafficDrivingState.Recovering&&Vector2.Distance(a.Position,b.Position)<70*.12f)overlap=true;
            }
        }
        check(sim.Spawned>10&&sim.Exited>5,"Carros entram, fazem curvas e saem por acessos distintos");
        check(!offRoad&&turns>0,"Percursos e curvas permanecem nas ruas");
        check(!overlap,"Sem sobreposição próxima entre NPCs no cenário de cruzamento");
        check(peak<=config.maxVehicles,"Limite de veículos respeitado");
        check(sim.RouteSearches<=12,"Rotas compartilhadas por entrada/saída, sem busca por frame");
        check(maxLevel>=2,"Filas reais geram níveis de congestionamento");
        config.intensity=0;int exitedBefore=sim.Exited;
        for(int tick=0;tick<4000;tick++)sim.Step(.05f);
        check(sim.ActiveCount==0&&sim.Exited>exitedBefore,"Cortar a demanda permite escoar o trânsito");
        bool clear=true;foreach(var state in sim.States)if(state.Level!=0)clear=false;
        check(clear,"Níveis de trânsito retornam a livre após escoamento");
        check(sim.ReservedIntersections==0,"Reservas de cruzamentos liberadas");
        var empty=TrafficRoadNetwork.Build(3,3,70,(r,c)=>GridCell.CellType.Empty);sim.Rebuild(empty,true);for(int i=0;i<50;i++)sim.Step(.05f);
        check(sim.ActiveCount==0,"Mapa sem entradas válidas não cria veículos");
        result.Add("INFO Saídas="+sim.Exited+" pico="+peak+" nível máximo="+maxLevel+" recuperações="+sim.Recovered);
        var freeConfig=new TrafficSettings{maxVehicles=4,spawnInterval=new Vector2(20,22),streetCapacity=1};
        var freeFlow=new TrafficSimulation(freeConfig,19);freeFlow.Rebuild(network,true);int freeLevel=0;
        for(int i=0;i<1800;i++){freeFlow.Step(.05f);foreach(var state in freeFlow.States)freeLevel=Math.Max(freeLevel,state.Level);}
        check(freeLevel<2,"Presença de carros em fluxo livre não vira congestionamento moderado");
        var burstConfig=new TrafficSettings{maxVehicles=64,spawnInterval=new Vector2(.1f,.16f),intensity=3,streetCapacity=3};
        var burst=new TrafficSimulation(burstConfig,71);burst.Rebuild(network,true);int burstPeak=0;bool bodyOverlap=false;
        for(int tick=0;tick<1800;tick++)
        {
            burst.Step(.05f);burstPeak=Math.Max(burstPeak,burst.ActiveCount);
            foreach(var a in burst.Agents)if(a.Active&&a.State!=TrafficDrivingState.Recovering)
                foreach(var b in burst.Agents)if(b.Active&&b.Id>a.Id&&b.State!=TrafficDrivingState.Recovering&&Vector2.Distance(a.Position,b.Position)<70*.38f)
                    if(Overlap(a,b,70))bodyOverlap=true;
        }
        check(burstPeak<=64&&burst.Exited>0,"Pico repentino de fluxo respeita o limite e mantém saídas");
        check(!bodyOverlap,"Corpos dos veículos não se sobrepõem no teste de pico");
        burstConfig.intensity=0;for(int i=0;i<5000;i++)burst.Step(.05f);
        check(burst.ActiveCount==0&&burst.ReservedIntersections==0,"Pico de fluxo se dissipa e libera os cruzamentos");
        result.Add("INFO Pico: ativos="+burstPeak+" saídas="+burst.Exited+" recuperações="+burst.Recovered);
        var blocked=TrafficRoadNetwork.Build(7,7,70,(r,c)=>r==3&&c==1?GridCell.CellType.Blocked:type(r,c));
        burstConfig.intensity=1;burst.Rebuild(blocked,true);for(int i=0;i<900;i++)burst.Step(.05f);
        bool badEntry=false;foreach(var a in burst.Agents)if(a.Active&&blocked.Nodes[blocked.Portals[a.Entry].NodeId].Column==0)badEntry=true;
        check(!badEntry,"Entrada bloqueada não recebe novos carros");
        burst.Rebuild(network,false);for(int i=0;i<100;i++)burst.Step(.05f);
        check(burst.ActiveCount<=64,"Mudança da rede não duplica veículos nem reservas");
        result.AddRange(DeliveryTrafficChecks.RunChecks());
        result.AddRange(TrafficPersistenceChecks.RunChecks());
        return result;
    }
    static bool Overlap(TrafficSimulation.Agent a,TrafficSimulation.Agent b,float cell)
    {
        Vector2 da=a.Heading,db=b.Heading,ra=new Vector2(da.y,-da.x),rb=new Vector2(db.y,-db.x),delta=b.Position-a.Position;
        Vector2[] axes={da,ra,db,rb};
        foreach(Vector2 axis in axes)
        {
            float ea=cell*(.17f*Mathf.Abs(Vector2.Dot(da,axis))+.085f*Mathf.Abs(Vector2.Dot(ra,axis)));
            float eb=cell*(.17f*Mathf.Abs(Vector2.Dot(db,axis))+.085f*Mathf.Abs(Vector2.Dot(rb,axis)));
            if(Mathf.Abs(Vector2.Dot(delta,axis))>=ea+eb)return false;
        }
        return true;
    }
    public static void RunBatch()
    {
        try{System.IO.File.WriteAllLines("Logs/TrafficStressChecks.txt",RunChecks());Debug.Log("TRAFFIC_STRESS_PASS");EditorApplication.Exit(0);}
        catch(Exception e){Debug.LogException(e);System.IO.File.WriteAllText("Logs/TrafficStressChecks.txt",e.ToString());EditorApplication.Exit(1);}
    }}


