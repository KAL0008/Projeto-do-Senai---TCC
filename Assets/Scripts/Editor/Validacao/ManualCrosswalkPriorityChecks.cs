using System;
using System.Collections.Generic;
using UnityEngine;
public static class ManualCrosswalkPriorityChecks
{
    public static List<string> RunChecks()
    {
        var lines=new List<string>();void Check(bool value,string text){if(!value)throw new Exception(text);lines.Add("PASS "+text);}
        const float cell=70;
        var network=TrafficRoadNetwork.Build(7,7,cell,(r,c)=>r==3||c==3?GridCell.CellType.Road:GridCell.CellType.Empty);network.TryGetNode(3,3,out var node);
        var sim=new TrafficSimulation(new TrafficSettings{intensity=0},811);sim.Rebuild(network,true);sim.SignalsEnabled=true;
        Vector2 lane=TrafficRoadNetwork.RightLane(Vector2.right,cell),a=new Vector2(-.5f,-.5f)*cell,b=new Vector2(-.5f,.5f)*cell;
        Check(sim.CanDriveStep(lane+Vector2.left*cell*.9f,Vector2.right*cell*.16f,true),"Manual reserva a travessia antes da aproximação");
        var inside=lane+Vector2.left*cell*.52f;sim.SetDeliveryPose(inside,Vector2.right,true,.115f);
        for(int i=0;i<80;i++){sim.TryReservePedestrianCrossing(node.Id,1,Vector2.up,3,a,b);sim.Step(.05f);}
        Check(sim.PedestrianHoldsTraffic(node.Id),"Pedestres aguardando pedem prioridade");
        Check(sim.CanDriveStep(inside,Vector2.right*cell*.03f,true),"Pedido pendente de pedestres permite ao veículo já comprometido liberar a faixa");
        sim.SetDeliveryPose(lane+Vector2.right*cell*2,Vector2.right,true,.115f);
        Check(sim.TryReservePedestrianCrossing(node.Id,1,Vector2.up,3,a,b),"Faixa é liberada aos pedestres depois que o veículo sai");
        Check(!sim.CanDriveStep(lane+Vector2.left*cell*.8f,Vector2.right*cell*.2f,true),"Travessia ativa continua protegida contra novos veículos");
        Check(sim.CanDriveStep(lane+Vector2.left*cell*.51f,Vector2.left*cell*.1f,true),"Veículo que encostou na faixa consegue recuar para liberar passagem");
        var waiting=new TrafficSimulation(new TrafficSettings{intensity=0},812);waiting.Rebuild(network,true);waiting.SignalsEnabled=false;
        waiting.SetDeliveryPose(lane+Vector2.left*cell*.8f,Vector2.right,true,.115f);
        Check(waiting.TryReservePedestrianCrossing(node.Id,2,Vector2.up,3,a,b),"Bicicleta parada antes da faixa não impede a reserva dos pedestres");

        var tracked=new TrafficSimulation(new TrafficSettings{intensity=0},813);
        tracked.Rebuild(network,true);
        tracked.SignalsEnabled=false;
        var approach=lane+Vector2.left*cell*.7f;
        var entry=Vector2.right*cell*.19f;
        Check(tracked.TryReservePedestrianCrossing(node.Id,3,Vector2.up,4,a,b,trackOccupancy:true),"Pedestre inicia o trajeto na calçada");
        tracked.MaintainPedestrianCrossing(node.Id,3,a);
        Check(tracked.CanDriveStep(approach,entry,true),"Pedestre ainda na calçada não faz o jogador frear");
        tracked.MaintainPedestrianCrossing(node.Id,3,(a+b)*.5f);
        Check(!tracked.CanDriveStep(approach,entry,true),"Peão na faixa impede o avanço");
        tracked.BeginPedestrianOccupancyFrame();
        tracked.MaintainPedestrianCrossing(node.Id,3,b);
        Check(tracked.CanDriveStep(approach,entry,true),"Após a travessia o carro segue sem esperar a reserva expirar");

        var lights = new TrafficSimulation(new TrafficSettings{intensity=0},814);
        lights.Rebuild(network,true);
        Vector2 southWest=new Vector2(-.5f,-.5f)*cell, southEast=new Vector2(.5f,-.5f)*cell;
        lights.SignalsEnabled=false;
        Check(lights.TryReservePedestrianCrossing(node.Id,4,Vector2.right,4,southWest,southEast,trackOccupancy:true),"Travessia de teste reservada");
        lights.SignalsEnabled=true;
        lights.MaintainPedestrianCrossing(node.Id,4,southWest);
        Check(lights.MovementAllowed(node.Id,Vector2.up,Vector2.up),"Reserva na calçada não fecha a entrada verde");
        lights.MaintainPedestrianCrossing(node.Id,4,(southWest+southEast)*.5f);
        Check(lights.SignalAt(node.Id,Vector2.up)==TrafficSignalAspect.Green &&
            !lights.MovementAllowed(node.Id,Vector2.up,Vector2.up),"Travessia ocupada exige passagem sem alterar o ciclo das luzes");
        lights.BeginPedestrianOccupancyFrame();
        Check(lights.MovementAllowed(node.Id,Vector2.up,Vector2.up),"Ao liberar a faixa, o movimento verde volta imediatamente");

        float clearance=TrafficSignalCycle.GreenSeconds+TrafficSignalCycle.AmberSeconds+.05f;
        Check(TrafficSignalCycle.Aspect(clearance,Vector2.up)==TrafficSignalAspect.Red &&
            TrafficSignalCycle.Aspect(clearance,Vector2.right)==TrafficSignalAspect.Red &&
            TrafficSignalCycle.Aspect(TrafficSignalCycle.HalfCycle+.05f,Vector2.right)==TrafficSignalAspect.Green,
            "Vermelho nas quatro direções só durante a transição do ciclo");
        return lines;
    }
}
