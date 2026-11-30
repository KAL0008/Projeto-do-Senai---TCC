using System;
using System.Collections.Generic;
using UnityEngine;

public static class DeliveryTrafficChecks
{
    public static List<string> RunChecks()
    {
        var log=new List<string>();
        Action<bool,string> check=(ok,label)=>{if(!ok)throw new Exception(label);log.Add("PASS "+label);};
        const float cell=70,dt=.05f;
        var network=TrafficRoadNetwork.Build(7,7,cell,(r,c)=>r==3||c==3
            ? r==0||r==6||c==0||c==6 ? GridCell.CellType.TrafficAccess : GridCell.CellType.Road : GridCell.CellType.Empty);
        var path=new TrafficDeliveryPath(new[]{new Vector2(-200,-15.75f),new Vector2(200,-15.75f)},network);
        var sim=new TrafficSimulation(new TrafficSettings{maxVehicles=4,intensity=0},19);sim.Rebuild(network,true);
        var leader=sim.Agents[0];leader.Active=true;leader.Position=new Vector2(-80,-15.75f);leader.Heading=Vector2.right;
        sim.BeginDeliveryPath(path);float progress=0;bool waited=false;
        for(int i=0;i<160;i++){progress+=sim.AdvanceDelivery(progress,140,dt,.24f,out bool waiting);waited|=waiting;}
        check(waited&&progress>10&&progress<120,"Veículo freia e espera atrás de um carro parado");
        check(120-progress>=cell*(.24f+.18f+.15f)-.01f,"Distância de segurança inclui o comprimento dos veículos");
        check(sim.EstimateDeliveryQueueDelay(path,140)>0,"Prévia inclui a fila encontrada na rota");
        leader.Position=new Vector2(500,-15.75f);
        for(int i=0;i<300&&progress<path.Length;i++)progress+=Mathf.Min(path.Length-progress,sim.AdvanceDelivery(progress,140,dt,.24f,out _));
        check(progress>=path.Length-.01f,"Veículo retoma a rota quando o carro libera a faixa");sim.EndDeliveryPath();
        leader.Position=new Vector2(-80,15.75f);leader.Heading=Vector2.left;sim.BeginDeliveryPath(path);progress=0;
        for(int i=0;i<300&&progress<path.Length;i++)progress+=Mathf.Min(path.Length-progress,sim.AdvanceDelivery(progress,140,dt,.24f,out _));
        check(progress>=path.Length-.01f,"Carro na faixa oposta não bloqueia a entrega");sim.EndDeliveryPath();
        leader.Position=new Vector2(220,-15.75f);leader.Heading=Vector2.right;sim.BeginDeliveryPath(path);progress=0;
        for(int i=0;i<180;i++)progress+=Mathf.Min(path.Length-progress,sim.AdvanceDelivery(progress,140,dt,.24f,out _));
        check(progress<path.Length-.01f,"Carro logo após o destino também mantém a distância de segurança");
        leader.Position=new Vector2(500,-15.75f);
        for(int i=0;i<180&&progress<path.Length;i++)progress+=Mathf.Min(path.Length-progress,sim.AdvanceDelivery(progress,140,dt,.24f,out _));
        check(progress>=path.Length-.01f,"Entrega conclui quando há espaço para parar no destino");sim.EndDeliveryPath();
        var junction=path.Crossings[0];
        leader.Crossings.Add(junction);
        leader.RequestTime=0;
        progress=junction.Start-cell*(.16f+.05f);
        path.Sample(progress,out var stopLine,out var approach);
        leader.Position=stopLine-approach*cell*.6f;
        leader.Heading=approach;
        sim.BeginDeliveryPath(path);
        sim.SetDeliveryPose(stopLine,approach,true);
        check(sim.AdvanceDelivery(progress,140,dt,.16f,out _)>cell*.001f,
            "Pedido antigo de um carro atrás não trava a entrega na linha do cruzamento");
        sim.EndDeliveryPath();
        leader.Crossings.Clear();
        leader.Position=Vector2.up*cell*2f;
        leader.Heading=Vector2.down;
        leader.Speed=cell;
        check(sim.TryReserveDeliveryTurn(Vector2.zero,Vector2.right,3f),
            "Carro em movimento a duas quadras de distância não bloqueia a manobra");
        sim.EndDeliveryTurn();
        leader.Position=Vector2.up*cell*.35f;
        check(!sim.TryReserveDeliveryTurn(Vector2.zero,Vector2.right,3f),
            "Carro dentro da área de manobra mantém a espera");
        sim.EndDeliveryTurn();
        var sideImpact=new TrafficSimulation(new TrafficSettings{maxVehicles=4,intensity=0},29);
        sideImpact.Rebuild(network,true);
        var sedan=sideImpact.Agents[0];
        var lane=new TrafficDeliveryPath(new[]{new Vector2(-90,-15.75f),new Vector2(150,-15.75f)},network);
        sedan.Active=true;sedan.Position=new Vector2(-90,-15.75f);sedan.Heading=Vector2.right;
        sedan.Model=1;sedan.FreeSpeed=cell;sedan.RequestTime=-1;
        sedan.Samples.Add(new TrafficSimulation.Sample{Position=sedan.Position});
        sedan.Samples.Add(new TrafficSimulation.Sample{Position=new Vector2(150,-15.75f),Distance=lane.Length});
        typeof(TrafficSimulation.Agent).GetField("FollowingPath",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic)
            .SetValue(sedan,lane);
        float vanHalfLength=.64f*.72f*.5f,vanWidth=.29f*.72f;
        sideImpact.SetDeliveryPose(new Vector2(0,-15.75f),Vector2.up,true,vanHalfLength,vanWidth);
        for(int i=0;i<100;i++)sideImpact.Step(dt);
        float front=sedan.Position.x+TrafficFleetCatalog.HalfLength(sedan.Model)*cell;
        check(front<=-vanWidth*cell*.5f+.02f&&sedan.Position.x>-30,
            "Sedã freia antes da lateral da van parada perpendicular à faixa");
        sideImpact.SetDeliveryPose(Vector2.zero,Vector2.up,false);
        for(int i=0;i<80;i++)sideImpact.Step(dt);
        check(sedan.Position.x>15,"Sedã retoma a marcha quando a van libera a faixa");
        for(int scenario=0;scenario<36;scenario++)
        {
            int seed=scenario%3+1;path=CrossingPath(scenario/9,(scenario/3)%3-1,network);
            sim=new TrafficSimulation(new TrafficSettings{maxVehicles=24,intensity=.8f},seed);sim.Rebuild(network,true);
            for(int i=0;i<150+seed*7;i++)sim.Step(dt);
            sim.BeginDeliveryPath(path);progress=0;bool overlap=false;string collision="";
            for(int i=0;i<2400&&progress<path.Length;i++)
            {
                progress+=Mathf.Min(path.Length-progress,sim.AdvanceDelivery(progress,140,dt,.24f,out _));
                path.Sample(progress,out var position,out var heading);sim.SetDeliveryPose(position,heading,true);sim.Step(dt);
                foreach(var car in sim.Agents)if(car.Active&&car.State!=TrafficDrivingState.Recovering&&Overlaps(position,heading,car,cell))
                {
                    if(!overlap)collision="; jogador="+position+" direção="+heading+" progresso="+progress+" carro="+car.Id+" posição="+car.Position+" direção="+car.Heading+" estado="+car.State+" progresso="+car.Progress+" próximo="+car.NextCrossing;
                    overlap=true;
                }
            }
            check(progress>=path.Length-.01f,"Travessia termina com fluxo real, cenário "+scenario);
            check(!overlap,"Entrega e carros não se atravessam no cruzamento, cenário "+scenario+collision);
            sim.EndDeliveryPath();sim.SetDeliveryPose(Vector2.zero,Vector2.zero,false);
            sim.Demand=0;for(int i=0;i<4000;i++)sim.Step(dt);
            check(sim.ReservedIntersections==0,"Cruzamento liberado após a entrega, cenário "+scenario);
        }
        // A driveway must eventually receive a safe gap under sustained demand.
        // Exercise both street directions and all four orientations without
        // removing cars, granting extra resources or disabling the traffic.
        for(int orientation=0;orientation<4;orientation++)
        {
            var busyNetwork=TrafficRoadNetwork.Build(11,11,cell,(r,c)=>r==5||c==5
                ? r==0||r==10||c==0||c==10 ? GridCell.CellType.TrafficAccess : GridCell.CellType.Road : GridCell.CellType.Empty);
            var busy=new TrafficSimulation(new TrafficSettings{maxVehicles=28,intensity=1.5f},42+orientation);
            busy.Rebuild(busyNetwork,true);for(int i=0;i<350;i++)busy.Step(dt);
            var points=new List<Vector2>{new Vector2(60,105),new Vector2(35,105)};
            for(int i=1;i<=24;i++){float t=i/24f;points.Add((1-t)*(1-t)*new Vector2(35,105)+2*(1-t)*t*new Vector2(-15.75f,105)+t*t*new Vector2(-15.75f,70));}
            points.Add(new Vector2(-15.75f,-245));
            for(int i=0;i<points.Count;i++)points[i]=Quaternion.Euler(0,0,orientation*90)*points[i];
            var driveway=new TrafficDeliveryPath(points,busyNetwork);busy.BeginDeliveryPath(driveway);
            float distance=0;bool collision=false;
            for(int i=0;i<1800&&distance<driveway.Length;i++)
            {
                distance+=Mathf.Min(driveway.Length-distance,busy.AdvanceDelivery(distance,147,dt,.16f,out _));
                driveway.Sample(distance,out var position,out var heading);busy.SetDeliveryPose(position,heading,true);busy.Step(dt);
                foreach(var car in busy.Agents)if(car.Active&&Overlaps(position,heading,car,cell,.16f))collision=true;
            }
            string detail="";
            if(distance<driveway.Length-.01f)
            {
                driveway.Sample(distance,out var stoppedPosition,out var stoppedHeading);
                detail="; progresso="+distance+"/"+driveway.Length+" posição="+stoppedPosition+" direção="+stoppedHeading+" acesso="+driveway.MergePosition+" distância="+driveway.MergeDistance;
                foreach(var field in new[]{"mergeReservation","mergeWait","deliveryRequestNode","deliveryRequestTime"})detail+="; "+field+"="+typeof(TrafficSimulation).GetField(field,System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).GetValue(busy);
                foreach(var car in busy.Agents)if(car.Active)detail+="\ncar "+car.Id+" "+car.Position+" "+car.Heading+" v="+car.Speed+" req="+car.RequestTime;
            }
            check(distance>=driveway.Length-.01f,"Saída do lote recebe passagem no fluxo contínuo, orientação "+orientation+detail);
            check(!collision,"Entrada na rua preserva separação dos carros, orientação "+orientation);
            busy.EndDeliveryPath();busy.SetDeliveryPose(Vector2.zero,Vector2.zero,false);busy.Demand=0;for(int i=0;i<4000;i++)busy.Step(dt);
            check(busy.ActiveCount==0&&busy.ReservedIntersections==0,"Fila escoa após saída do lote, orientação "+orientation);
        }
        return log;
    }
    static TrafficDeliveryPath CrossingPath(int orientation,int turn,TrafficRoadNetwork network)
    {
        float cell=network.CellSize;
        Vector2 incoming=Quaternion.Euler(0,0,orientation*90)*Vector2.right;
        Vector2 outgoing=Quaternion.Euler(0,0,turn*90)*incoming;
        // Start outside the spawn apron, so the fixture never inserts a vehicle inside an existing car.
        var points=new List<Vector2>{-incoming*cell*5+TrafficRoadNetwork.RightLane(incoming,cell)};
        Vector2 start=-incoming*cell*.5f+TrafficRoadNetwork.RightLane(incoming,cell);
        Vector2 end=outgoing*cell*.5f+TrafficRoadNetwork.RightLane(outgoing,cell);
        points.Add(start);
        if(turn==0)points.Add(end);
        else
        {
            Vector2 corner=TrafficRoadNetwork.RightLane(incoming,cell)+TrafficRoadNetwork.RightLane(outgoing,cell);
            for(int i=1;i<=24;i++){float t=i/24f;points.Add((1-t)*(1-t)*start+2*(1-t)*t*corner+t*t*end);}
        }
        points.Add(outgoing*cell*5+TrafficRoadNetwork.RightLane(outgoing,cell));
        return new TrafficDeliveryPath(points,network);
    }
    public static bool Overlaps(Vector2 position,Vector2 heading,TrafficSimulation.Agent car,float cell,float halfLength=.24f)
    {
        Vector2 right=new Vector2(heading.y,-heading.x),otherRight=new Vector2(car.Heading.y,-car.Heading.x),delta=car.Position-position;
        foreach(var axis in new[]{heading,right,car.Heading,otherRight})
        {
            float a=cell*(halfLength*Mathf.Abs(Vector2.Dot(heading,axis))+.10f*Mathf.Abs(Vector2.Dot(right,axis)));
            float b=cell*(.17f*Mathf.Abs(Vector2.Dot(car.Heading,axis))+.085f*Mathf.Abs(Vector2.Dot(otherRight,axis)));
            if(Mathf.Abs(Vector2.Dot(delta,axis))>=a+b)return false;
        }
        return true;
    }
}
