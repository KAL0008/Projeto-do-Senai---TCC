using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

public static class NpcIntelligenceChecks
{
    public static List<string> RunChecks()
    {
        var results=new List<string>();
        void Check(bool value,string label){if(!value)throw new Exception(label);results.Add("PASS "+label);}
        const float cell=70;
        var network=TrafficRoadNetwork.Build(11,11,cell,(r,c)=>r==1||r==5||r==9||c==1||c==5||c==9?GridCell.CellType.Road:GridCell.CellType.Empty);
        network.TryGetNode(5,5,out var junction);
        var sim=new TrafficSimulation(new TrafficSettings{maxVehicles=0},31){SignalsEnabled=false};sim.Rebuild(network,true);
        Vector2 a=junction.Position+new Vector2(-.5f,.5f)*cell,b=junction.Position+new Vector2(.5f,.5f)*cell;
        Check(sim.TryReservePedestrianCrossing(junction.Id,20,Vector2.right,4,a,b),"Travessia com geometria reserva a faixa");
        Check(sim.PedestrianBlocksMovement(junction.Id,Vector2.down,Vector2.down),"Trajeto que atravessa a faixa ocupada aguarda");
        Check(!sim.PedestrianBlocksMovement(junction.Id,Vector2.right,Vector2.right),"Trajeto independente permanece liberado");
        Check(sim.PedestrianBlocksMovement(junction.Id,Vector2.right,Vector2.up),"Conversão que encontra a faixa aguarda");
        Check(!sim.CanDriveStep((a+b)*.5f-Vector2.up*cell*.3f,Vector2.up*cell*.3f,true),"Motorista manual não invade pedestre mesmo sem semáforos");
        var clearanceSim = new TrafficSimulation(new TrafficSettings { maxVehicles = 1 }, 31) { SignalsEnabled = false };
        clearanceSim.Rebuild(network, true);
        var edgeBus = clearanceSim.Agents[0];
        edgeBus.Active = true;
        edgeBus.Model = 7;
        edgeBus.Heading = edgeBus.PreviousHeading = Vector2.down;
        edgeBus.Position = edgeBus.PreviousPosition = junction.Position + Vector2.up * cell * .70f;
        Check(!clearanceSim.TryReservePedestrianCrossing(junction.Id, 20, Vector2.right, 4, a, b),
            "A frente do ônibus impede a travessia mesmo com o centro fora da área de espera");
        edgeBus.Position += Vector2.up * cell * .20f;
        Check(!clearanceSim.TryReservePedestrianCrossing(junction.Id, 20, Vector2.right, 4, a, b),
            "A travessia aguarda enquanto a posição interpolada ainda pode mostrar o ônibus na faixa");
        edgeBus.PreviousPosition = edgeBus.Position;
        Check(clearanceSim.TryReservePedestrianCrossing(junction.Id, 20, Vector2.right, 4, a, b),
            "A travessia é liberada quando a carroceria está fora da faixa");
        var bus=new TrafficSimulation.Agent(0){Active=true,Position=Vector2.zero,Heading=Vector2.right};
        Vector2 door=sim.BusDoor(bus);
        Check(Vector2.Dot(door,TrafficRoadNetwork.RightLane(bus.Heading,1).normalized)>cell*.10f,"Porta de embarque fica fora da carroceria");
        Check(!sim.BoardPassenger(bus),"Ônibus em movimento não aceita embarque");
        typeof(TrafficSimulation.Agent).GetProperty("BusDwellRemaining").SetValue(bus,1f);
        for(int i=0;i<TrafficSimulation.BusPassengerCapacity;i++)Check(sim.BoardPassenger(bus),"Embarque consome uma vaga "+i);
        Check(!sim.BoardPassenger(bus),"Capacidade impede embarque adicional");
        // Regression: physically reaching a skipped corner's successor must also advance the logical node.
        var graph=PedestrianNetwork.Build(5,5,cell,(r,c)=>r==2&&c==2,(r,c)=>r==3&&c==2||r==2&&c==3,null);
        int first=-1,corner=-1,last=-1;
        foreach(var node in graph.Nodes)foreach(var e in node.Edges)foreach(var f in node.Edges)
        {
            int x=e.Other(node.Id),y=f.Other(node.Id);
            if(x==y||e.Blocked||f.Blocked)continue;
            Vector2 d1=(node.Position-graph.Nodes[x].Position).normalized,d2=(graph.Nodes[y].Position-node.Position).normalized;
            if(Mathf.Abs(Vector2.Dot(d1,d2))<.1f){first=x;corner=node.Id;last=y;break;}
        }
        Check(first>=0,"Cenário de regressão possui curva real");
        var obj=new GameObject("NpcCurveCheck");obj.SetActive(false);
        try
        {
            var grid=obj.AddComponent<GridManager>();grid.cellSize=cell;var life=obj.AddComponent<CityAmbientLife>();
            const BindingFlags hidden=BindingFlags.NonPublic|BindingFlags.Instance;
            typeof(CityAmbientLife).GetField("grid",hidden).SetValue(life,grid);
            typeof(CityAmbientLife).GetField("random",hidden).SetValue(life,new System.Random(1));
            typeof(CityAmbientLife).GetField("<Network>k__BackingField",hidden).SetValue(life,graph);
            var type=typeof(CityAmbientLife).GetNestedType("Walker",BindingFlags.NonPublic);var walker=Activator.CreateInstance(type,true);
            void Set(string name,object value)=>type.GetField(name).SetValue(walker,value);
            Vector2 point=Vector2.MoveTowards(graph.Nodes[corner].Position,graph.Nodes[first].Position,cell*.02f);
            Set("Position",point);Set("Node",first);Set("Index",1);Set("Speed",cell*2);
            var route=(List<int>)type.GetField("Route").GetValue(walker);route.Add(first);route.Add(corner);route.Add(last);
            typeof(CityAmbientLife).GetMethod("Move",hidden).Invoke(life,new[]{walker,(object)1f});
            Check((int)type.GetField("Node").GetValue(walker)==last,"Curva suavizada termina no waypoint lógico correto");
            Check((int)type.GetField("Index").GetValue(walker)==3,"Curva não regride para waypoint já concluído");
        }
        finally{UnityEngine.Object.DestroyImmediate(obj);}
        return results;
    }
}
