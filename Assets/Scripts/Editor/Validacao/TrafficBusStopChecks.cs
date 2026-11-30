using System;
using System.Collections.Generic;
using UnityEngine;

public static class TrafficBusStopChecks
{
    public static List<string> RunChecks()
    {
        var results=new List<string>();Action<bool,string> check=(ok,label)=>{if(!ok)throw new Exception(label);results.Add("PASS "+label);};
        const float cell=70,dt=.05f;
        var network=TrafficRoadNetwork.Build(13,17,cell,(r,c)=>r==3||r==9||c==3||c==13
            ?r==0||r==12||c==0||c==16?GridCell.CellType.TrafficAccess:GridCell.CellType.Road:GridCell.CellType.Empty);
        var sim=new TrafficSimulation(new TrafficSettings{maxVehicles=32},5042){SignalsEnabled=true};sim.Rebuild(network,true);
        network.TryGetNode(3,7,out var east);network.TryGetNode(9,9,out var west);
        sim.SetBusStops(new[]{new TrafficSimulation.BusStop(0,east.Id,east.Position+TrafficRoadNetwork.RightLane(Vector2.right,cell),Vector2.right),new TrafficSimulation.BusStop(1,west.Id,west.Position+TrafficRoadNetwork.RightLane(Vector2.left,cell),Vector2.left)});
        bool stationary=true,separated=true,onlyBuses=true;int dwellTicks=0;var positions=new Vector2[32];
        for(int tick=0;tick<3600;tick++)
        {
            for(int i=0;i<sim.Agents.Count;i++)positions[i]=sim.Agents[i].Position;
            sim.Step(dt);
            for(int i=0;i<sim.Agents.Count;i++)
            {
                var a=sim.Agents[i];if(!a.Active)continue;
                if(a.BusDwellRemaining>0)
                {
                    dwellTicks++;onlyBuses&=a.Model==7;
                    if(a.BusDwellRemaining<TrafficSimulation.BusDwellSeconds-.06f)
                        stationary&=a.Speed==0&&Vector2.Distance(a.Position,positions[i])<.001f&&a.Alpha==1;
                }
                for(int j=i+1;j<sim.Agents.Count;j++)if(sim.Agents[j].Active&&Vector2.Distance(a.Position,sim.Agents[j].Position)<cell*.12f)separated=false;
            }
        }
        check(sim.BusServicesStarted>0&&sim.BusServicesCompleted>0&&dwellTicks>0,"Micro-ônibus chega, para e retoma o percurso");
        check(stationary&&onlyBuses,"Paradas breves mantêm apenas ônibus imóveis e visíveis");
        check(separated,"Filas das paradas mantêm separação entre veículos");
        check(sim.Exited>20,"Operação com pontos de ônibus continua escoando pelo mapa");
        sim.SetBusStops(null);check(sim.BusStopCount==0,"Pontos podem ser removidos ao trocar de cena");
        return results;
    }
}
