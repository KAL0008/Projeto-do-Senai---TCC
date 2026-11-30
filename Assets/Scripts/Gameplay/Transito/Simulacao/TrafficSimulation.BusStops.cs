using System.Collections.Generic;
using UnityEngine;

public sealed partial class TrafficSimulation
{
    public readonly struct BusStop
    {
        public readonly int Id,Node;
        public readonly Vector2 Position,Direction;
        public BusStop(int id,int node,Vector2 position,Vector2 direction){Id=id;Node=node;Position=position;Direction=direction.normalized;}
    }
    public const float BusDwellSeconds=2.4f;
    public const int BusPassengerCapacity=12;
    public Vector2 BusDoor(Agent bus)
    {
        Vector2 size = TrafficFleetCatalog.Size(7);
        return bus.Position + network.CellSize * (
            bus.Heading * (settings.busDoorForward * size.y / .36f)
            + TrafficRoadNetwork.RightLane(bus.Heading, 1).normalized * (settings.busDoorSide * size.x / .20f));
    }
    public void HoldBusForBoarding(Agent bus)
    {if(bus!=null&&bus.Active&&bus.BusDwellRemaining>0&&bus.BusPassengers<BusPassengerCapacity)bus.BusDwellRemaining=Mathf.Max(bus.BusDwellRemaining,.3f);}
    public bool BoardPassenger(Agent bus)
    {if(bus==null||!bus.Active||bus.BusDwellRemaining<=0||bus.BusPassengers>=BusPassengerCapacity)return false;bus.BusPassengers++;return true;}
    readonly List<BusStop> busStops=new List<BusStop>(3);
    public int BusStopCount=>busStops.Count;
    public int BusServicesStarted { get; private set; }
    public int BusServicesCompleted { get; private set; }
    public void SetBusStops(IReadOnlyList<BusStop> stops)
    {
        busStops.Clear();
        if(network!=null&&stops!=null)foreach(var stop in stops)
            if(stop.Node>=0&&stop.Node<network.Nodes.Count&&!network.Nodes[stop.Node].IsIntersection)busStops.Add(stop);
        foreach(var car in agents)if(car.Active&&!car.BusServed&&car.BusDwellRemaining<=0)ConfigureBusStop(car);
    }
    void PrepareBusTrip(Agent car)
    {
        if(busStops.Count>0&&Spawned%10==0)
        {
            bool busActive=false;foreach(var other in agents)if(other!=car&&other.Active&&other.Model==7){busActive=true;break;}
            if(!busActive)car.Model=7;
        }
        car.BusDwellRemaining=0;car.BusPassengers=0;car.BusServed=false;ConfigureBusStop(car);
        if(car.Model!=7||car.BusStopId>=0||busStops.Count==0)return;
        // Reaproveita rotas já calculadas; escolhe um destino que passe pelo ponto.
        // A escolha ocorre na entrada da cidade, antes de o veículo ser exibido.
        int originalExit=car.Exit;
        for(int i=1;i<network.Portals.Count;i++)
        {
            int exit=(originalExit+i)%network.Portals.Count;var route=routes[car.Entry,exit];if(route==null)continue;
            BuildPath(car,route,car.Entry,exit);ConfigureBusStop(car);
            if(car.BusStopId<0)continue;
            car.Exit=exit;car.Position=car.PreviousPosition=car.Samples[0].Position;return;
        }
        BuildPath(car,routes[car.Entry,originalExit],car.Entry,originalExit);ConfigureBusStop(car);
    }
    void ConfigureBusStop(Agent car)
    {
        car.BusStopId=-1;car.BusStopProgress=float.PositiveInfinity;
        if(car.Model!=7||car.FollowingPath==null||network==null)return;
        float cell=network.CellSize,total=car.Samples[car.Samples.Count-1].Distance;
        foreach(var stop in busStops)
        {
            if(!car.FollowingPath.LeaderDistance(stop.Position,stop.Direction,car.Progress,float.MaxValue,cell*.12f,out float ahead,car.SampleIndex+1))continue;
            float progress=car.Progress+ahead;
            if(ahead<cell*.75f||progress>total-cell*1.2f||progress>=car.BusStopProgress)continue;
            bool clear=true;
            foreach(var crossing in car.Crossings)
                if(progress>crossing.Start-cell*.65f&&progress<crossing.End+cell*.35f){clear=false;break;}
            if(clear){car.BusStopId=stop.Id;car.BusStopProgress=progress;}
        }
    }
    void BeginBusDwellIfArrived(Agent car)
    {
        if(car.Model!=7||car.BusServed||car.BusStopId<0||car.BusStopProgress-car.Progress>network.CellSize*.001f)return;
        car.BusServed=true;car.BusDwellRemaining=BusDwellSeconds;car.Speed=0;
        car.State=TrafficDrivingState.Waiting;BusServicesStarted++;
    }
}
