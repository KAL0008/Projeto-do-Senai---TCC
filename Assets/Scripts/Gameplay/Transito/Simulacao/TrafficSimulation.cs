using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public sealed class TrafficSettings
{
    [Header("Frota e fluxo")]
    [Range(4,128)] public int maxVehicles = 48;
    public Vector2 spawnInterval = new Vector2(.30f,.65f);
    [Range(0,3)] public float intensity = 1f;
    [Header("Movimento — células por segundo")]
    public Vector2 speed = new Vector2(.85f,1.35f);
    [Min(.1f)] public float acceleration = 1.8f;
    [Min(.1f)] public float deceleration = 4.5f;
    [Range(.08f,.4f)] public float safetyGap = .15f;
    [Range(.3f,1)] public float turnSpeed = .6f;
    [Header("Capacidade e níveis")]
    [Min(1)] public float streetCapacity = 4;
    public Vector4 thresholds = new Vector4(.22f,.40f,.62f,.82f);
    [Range(.01f,.15f)] public float hysteresis = .055f;
    [Min(.2f)] public float levelHold = 1.2f;
    [Header("Atualização e recuperação")]
    [Range(.02f,.1f)] public float simulationStep = .05f;
    [Range(.2f,2)] public float metricsInterval = .5f;
    [Min(10)] public float stuckTimeout = 35;
    [Min(30)] public float tripTimeout = 150;
    public TrafficRegion[] regions = Array.Empty<TrafficRegion>();
    [Header("Embarque — posição da porta em células")]
    [Range(-.15f,.15f)] public float busDoorForward=.10f;
    [Range(.14f,.20f)] public float busDoorSide=.15f;
    public void Validate()
    {
        maxVehicles=Mathf.Clamp(maxVehicles,4,128);spawnInterval.x=Mathf.Max(.1f,spawnInterval.x);spawnInterval.y=Mathf.Max(spawnInterval.x,spawnInterval.y);
        speed.x=Mathf.Max(.3f,speed.x);speed.y=Mathf.Max(speed.x,speed.y);acceleration=Mathf.Max(.1f,acceleration);deceleration=Mathf.Max(.1f,deceleration);
        streetCapacity=Mathf.Max(1,streetCapacity);simulationStep=Mathf.Clamp(simulationStep,.02f,.1f);metricsInterval=Mathf.Max(.2f,metricsInterval);levelHold=Mathf.Max(.2f,levelHold);
        intensity=Mathf.Clamp(intensity,0,3);safetyGap=Mathf.Clamp(safetyGap,.08f,.4f);turnSpeed=Mathf.Clamp(turnSpeed,.3f,1);stuckTimeout=Mathf.Max(10,stuckTimeout);tripTimeout=Mathf.Max(30,tripTimeout);
        busDoorForward=Mathf.Clamp(busDoorForward,-.15f,.15f);busDoorSide=Mathf.Clamp(busDoorSide,.14f,.20f);
        thresholds.x=Mathf.Clamp(thresholds.x,.05f,.7f);thresholds.y=Mathf.Clamp(thresholds.y,thresholds.x+.05f,.8f);thresholds.z=Mathf.Clamp(thresholds.z,thresholds.y+.05f,.9f);thresholds.w=Mathf.Clamp(thresholds.w,thresholds.z+.05f,1);
    }
}
[Serializable]
public sealed class TrafficRegion
{
    public string name="Região";
    public RectInt cells = new RectInt(0,0,5,5);
    [Range(.25f,2)] public float capacity = 1;
    [Range(0,3)] public float entryDemand = 1;
}
public enum TrafficDrivingState { Driving, SlowingDown, Waiting, Turning, Exiting, Recovering }

// Simulação determinística e sem componentes físicos; o Canvas é apenas a representação.
public sealed partial class TrafficSimulation
{
    public struct Sample { public Vector2 Position; public float Distance; public int Node,Row,Column; public bool Turning; }
    public struct Crossing { public int Node,Row,Column; public float Start,End; public Vector2 Exit,Direction,Approach; }
    public sealed class Agent
    {
        public readonly int Id;
        public bool Active;
        public Vector2 Position,Heading,PreviousPosition,PreviousHeading;
        public float Speed,FreeSpeed,Progress,PreviousProgress,Age,Stopped,Alpha,RequestTime;
        public int Entry,Exit,SampleIndex,NextCrossing,Model;
        public TrafficDrivingState State;
        public int BusStopId { get; internal set; } = -1;
        public float BusDwellRemaining { get; internal set; }
        public bool BusServed { get; internal set; }
        public int BusPassengers { get; internal set; }
        public int TripSerial {get;internal set;}
        internal float BusStopProgress = float.PositiveInfinity;
        internal TrafficDeliveryPath FollowingPath;
        internal bool RouteBlocked;
        internal float BlockedAt=float.PositiveInfinity;
        public readonly List<Sample> Samples = new List<Sample>(128);
        public readonly List<Crossing> Crossings = new List<Crossing>(16);
        public Agent(int id){Id=id;}
    }
    public static void RenderPose(Agent car, float blend, out Vector2 position, out Vector2 heading)
    {
        float distance = Mathf.Lerp(car.PreviousProgress, car.Progress, blend);
        int lo=0, hi=car.Samples.Count-1;
        while (hi-lo>1) { int mid=(lo+hi)/2; if(car.Samples[mid].Distance<distance)lo=mid;else hi=mid; }
        var a=car.Samples[lo];var b=car.Samples[hi];
        float t=Mathf.InverseLerp(a.Distance,b.Distance,distance);
        position=Vector2.Lerp(a.Position,b.Position,t);
        Vector2 segment=(b.Position-a.Position).normalized;
        Vector2 startHeading=lo>0 ? ((a.Position-car.Samples[lo-1].Position).normalized+segment).normalized : segment;
        Vector2 endHeading=hi<car.Samples.Count-1 ? (segment+(car.Samples[hi+1].Position-b.Position).normalized).normalized : segment;
        heading=Vector2.Lerp(startHeading,endHeading,t).normalized;
    }
    public struct CellState { public int Count,Level; public float MeanSpeed,Density,Score,Hold; }
    readonly TrafficSettings settings;
    readonly System.Random random;
    readonly Agent[] agents;
    TrafficRoadNetwork network;
    List<int>[,] routes;
    int[] owners,counts;
    float[] speeds,freeSpeeds;
    CellState[] states;
    float elapsed,spawnTimer,metricsTimer;
    int cursor;
    public IReadOnlyList<Agent> Agents=>agents;
    public TrafficRoadNetwork Network=>network;
    public IReadOnlyList<CellState> States=>states;
    public int ActiveCount {get;private set;}
    public int Spawned {get;private set;}
    public int Exited {get;private set;}
    public int Recovered {get;private set;}
    public int RouteSearches {get;private set;}
    public bool LevelsChanged {get;private set;}
    public float Demand {get;set;}=1;
    // Admission limit only: existing cars always finish their visible journeys.
    public int VehicleLimit {get;set;}=int.MaxValue;
    public bool TutorialFlow {get;set;}
    public float SignalTime=>elapsed;
    public bool SignalsEnabled {get;set;}
    // One head controls all movements from its approach; there are no protected turn arrows.
    // Pedestrian priority gates individual paths independently of the lamps.
    public TrafficSignalAspect SignalAt(int node,Vector2 approach)=>SignalsEnabled?TrafficSignalCycle.Aspect(elapsed,approach):TrafficSignalAspect.Green;
    public bool MovementAllowed(int node,Vector2 approach,Vector2 outgoing)=>SignalAt(node,approach)==TrafficSignalAspect.Green&&!PedestrianBlocksMovement(node,approach,outgoing);
    bool SignalAllows(Crossing crossing)=>MovementAllowed(crossing.Node,crossing.Approach,crossing.Direction);
    public event Action<Agent> AgentExited;
    public TrafficSimulation(TrafficSettings configuration,int seed=314159)
    {
        settings=configuration;settings.Validate();random=new System.Random(seed);
        agents=new Agent[settings.maxVehicles];for(int i=0;i<agents.Length;i++)agents[i]=new Agent(i);
    }
    public void Rebuild(TrafficRoadNetwork next,bool reset)
    {
        if(reset)busStops.Clear();
        manualCrossings.Clear();if(reset)pedestrianGates.Clear();else RemapPedestrianGates(next);
        wrongWayNode=-1;wrongWayDistance=0;wrongWayCharged=false;
        EndDeliveryPath();
        TrafficRoadNetwork old=network;network=next;int n=next.Nodes.Count;
        var oldOwners=owners;
        var oldStates=states;states=new CellState[n];owners=new int[n];counts=new int[n];speeds=new float[n];freeSpeeds=new float[n];
        for(int i=0;i<n;i++)
        {
            owners[i]=-1;var node=next.Nodes[i];
            if(!reset&&old!=null&&oldStates!=null&&old.TryGetNode(node.Row,node.Column,out var previous))
            {
                states[i]=oldStates[previous.Id];
                if(oldOwners!=null)owners[i]=oldOwners[previous.Id];
            }
        }
        int p=next.Portals.Count;routes=new List<int>[p,p];
        for(int a=0;a<p;a++)for(int b=0;b<p;b++)if(a!=b)
        {var route=new List<int>();RouteSearches++;if(next.TryFindPortalRoute(a,b,route))routes[a,b]=route;}
        foreach(Agent car in agents)
        {
            if(!car.Active)continue;
            if(reset||old==null){Release(car,false);continue;}
            car.RouteBlocked=false;car.BlockedAt=float.PositiveInfinity;car.Alpha=1;
            for(int i=car.SampleIndex;i<car.Samples.Count;i++)
            {
                var point=car.Samples[i];
                if(next.TryGetNode(point.Row,point.Column,out var node))point.Node=node.Id;
                else
                {
                    point.Node=-1;car.RouteBlocked=true;
                    car.BlockedAt=Mathf.Min(car.BlockedAt,Mathf.Max(car.Progress,point.Distance-next.CellSize*(TrafficFleetCatalog.HalfLength(car.Model)+settings.safetyGap)));
                }
                car.Samples[i]=point;
            }
            for(int i=car.NextCrossing;i<car.Crossings.Count;i++)
            {
                var crossing=car.Crossings[i];
                crossing.Node=next.TryGetNode(crossing.Row,crossing.Column,out var node)?node.Id:-1;
                car.Crossings[i]=crossing;
                if(crossing.Node<0)continue;
                if(car.RouteBlocked&&car.BlockedAt<crossing.Start&&owners[crossing.Node]==car.Id)owners[crossing.Node]=-1;
                if(owners[crossing.Node]<0&&car.Progress>=crossing.Start&&car.Progress<=crossing.End+next.CellSize*(TrafficFleetCatalog.HalfLength(car.Model)+.02f))
                    owners[crossing.Node]=car.Id;
            }
        }
        spawnTimer=.5f;metricsTimer=0;LevelsChanged=true;
    }
    public void Step(float dt)
    {
        if(network==null)return;elapsed+=dt;LevelsChanged=false;
        if(Demand*settings.intensity<=0)spawnTimer=Mathf.Min(spawnTimer,.25f);
        spawnTimer-=dt;
        if(spawnTimer<=0)
        {
            if(Demand*settings.intensity>0&&ActiveCount<Mathf.Clamp(VehicleLimit,0,agents.Length))Spawn();
            float gap=Mathf.Lerp(settings.spawnInterval.x,settings.spawnInterval.y,(float)random.NextDouble());
            spawnTimer=gap/Mathf.Max(.05f,Demand*settings.intensity);
        }
        cursor=(cursor+1)%agents.Length;
        for(int i=0;i<agents.Length;i++)
        {
            Agent car=agents[(i+cursor)%agents.Length];if(!car.Active)continue;
            car.PreviousProgress=car.Progress;car.PreviousPosition=car.Position;car.PreviousHeading=car.Heading;Drive(car,dt);
        }
        metricsTimer+=dt;if(metricsTimer>=settings.metricsInterval){Measure(metricsTimer);metricsTimer=0;}
    }
    void Spawn()
    {
        if(network.UsablePortalCount<2)return;
        int entry=-1;float best=float.PositiveInfinity;
        for(int a=0;a<network.Portals.Count;a++)
        {
            var portal=network.Portals[a];if(!portal.IsUsable)continue;
            var node=network.Nodes[portal.NodeId];float weight=1;
            if(settings.regions!=null)foreach(var zone in settings.regions)if(zone!=null&&zone.cells.Contains(new Vector2Int(node.Column,node.Row)))weight*=zone.entryDemand;
            if(weight<=0)continue;
            bool free=!deliveryPresent||Vector2.Distance(deliveryPosition,portal.EntryPosition)>=network.CellSize*.85f;int load=0;
            foreach(Agent other in agents)if(other.Active)
            {if(other.Entry==a)load++;if(Vector2.Distance(other.Position,portal.EntryPosition)<network.CellSize*.85f)free=false;}
            if(!free)continue;float score=(load+(float)random.NextDouble()*2)/weight;
            if(score<best){best=score;entry=a;}
        }
        if(entry<0)return;int exit=random.Next(network.Portals.Count);
        for(int i=0;i<network.Portals.Count;i++){int candidate=(exit+i)%network.Portals.Count;if(routes[entry,candidate]!=null){exit=candidate;break;}}
        if(routes[entry,exit]==null)return;
        Agent car=null;foreach(Agent item in agents)if(!item.Active){car=item;break;}if(car==null)return;
        BuildPath(car,routes[entry,exit],entry,exit);
        car.RouteBlocked=false;car.BlockedAt=float.PositiveInfinity;
        car.Entry=entry;car.Exit=exit;car.Progress=car.Speed=car.Age=car.Stopped=0;car.SampleIndex=car.NextCrossing=0;car.RequestTime=-1;
        car.FreeSpeed=Mathf.Lerp(settings.speed.x,settings.speed.y,(float)random.NextDouble())*network.CellSize;
        car.TripSerial++;car.PreviousProgress=0;car.Model=TrafficFleetCatalog.SelectModel(random.NextDouble());car.State=TrafficDrivingState.Driving;car.Position=car.PreviousPosition=car.Samples[0].Position;car.Heading=car.PreviousHeading=-network.Portals[entry].Outward;car.Active=true;car.Alpha=1;ActiveCount++;Spawned++;
        PrepareBusTrip(car);
    }
    void BuildPath(Agent car,List<int> route,int entry,int exit)
    {
        car.Samples.Clear();car.Crossings.Clear();float cell=network.CellSize;
        Add(car,network.Portals[entry].EntryPosition,route[0],false);
        for(int i=0;i<route.Count;i++)
        {
            var node=network.Nodes[route[i]];
            Vector2 incoming=i==0?-network.Portals[entry].Outward:(node.Position-network.Nodes[route[i-1]].Position).normalized;
            Vector2 outgoing=i==route.Count-1?network.Portals[exit].Outward:(network.Nodes[route[i+1]].Position-node.Position).normalized;
            Vector2 start=node.Position-incoming*cell*.5f+TrafficRoadNetwork.RightLane(incoming,cell);
            Vector2 end=node.Position+outgoing*cell*.5f+TrafficRoadNetwork.RightLane(outgoing,cell);
            Add(car,start,node.Id,false);float begin=car.Samples[car.Samples.Count-1].Distance;
            bool turning=Vector2.Dot(incoming,outgoing)<.9f;
            if(turning)
            {
                float cross=Cross(incoming,outgoing);float t=Mathf.Abs(cross)>.01f?Cross(end-start,outgoing)/cross:cell*.5f;
                Vector2 control=start+incoming*t;
                for(int j=1;j<=24;j++){float u=j/24f;Add(car,(1-u)*(1-u)*start+2*(1-u)*u*control+u*u*end,node.Id,true);}
            }
            else Add(car,end,node.Id,false);
            if(node.IsIntersection)car.Crossings.Add(new Crossing{Node=node.Id,Row=node.Row,Column=node.Column,Start=begin,End=car.Samples[car.Samples.Count-1].Distance,Exit=end,Direction=outgoing,Approach=incoming});
        }
        Add(car,network.Portals[exit].ExitPosition,route[route.Count-1],false);
        var positions=new List<Vector2>(car.Samples.Count);foreach(var point in car.Samples)positions.Add(point.Position);
        car.FollowingPath=new TrafficDeliveryPath(positions,null);
    }
    static float Cross(Vector2 a,Vector2 b)=>a.x*b.y-a.y*b.x;
    void Add(Agent car,Vector2 position,int node,bool turning)
    {
        float distance=0;if(car.Samples.Count>0){var last=car.Samples[car.Samples.Count-1];distance=last.Distance+Vector2.Distance(last.Position,position);if(distance-last.Distance<.001f)return;}
        car.Samples.Add(new Sample{Position=position,Distance=distance,Node=node,Row=network.Nodes[node].Row,Column=network.Nodes[node].Column,Turning=turning});
    }
    public bool IsRoadInUse(int row,int column)
    {
        if(network!=null)foreach(var junction in network.Nodes)if(junction.IsIntersection&&Mathf.Abs(junction.Row-row)<=1&&Mathf.Abs(junction.Column-column)<=1&&PedestrianHoldsTraffic(junction.Id))return true;
        foreach(var car in agents)if(car.Active)
            for(int i=car.SampleIndex;i<car.Samples.Count;i++)
                if(car.Samples[i].Row==row&&car.Samples[i].Column==column)return true;
        return false;
    }
    TrafficDeliveryPath deliveryPath;
    Vector2 deliveryPosition,deliveryHeading,deliveryRequestApproach;
    bool deliveryPresent;
    float deliveryHalfLength=.22f,deliveryWidth=.20f,deliverySpeed,deliveryRequestTime=-1,deliveryPathProgress;
    float mergeWait;
    bool mergeReservation;
    int deliveryRequestNode=-1,deliveryCrossingIndex;
    int DeliveryId=>agents.Length;

    public void SetDeliveryPose(Vector2 position,Vector2 heading,bool present,float halfLength=.22f,float width=.20f)
    {
        deliveryHalfLength=Mathf.Clamp(halfLength,.08f,.35f);
        deliveryWidth=Mathf.Clamp(width,.06f,.30f);
        bool stationary=present&&deliveryPresent&&network!=null&&(position-deliveryPosition).sqrMagnitude<network.CellSize*network.CellSize*.000001f;
        deliveryPosition=position;deliveryHeading=heading;deliveryPresent=present;
        // A manually driven vehicle parked before the stop line must not keep
        // the whole junction reserved. Once its nose enters, it retains priority.
        if(stationary&&deliveryPath==null&&owners!=null&&heading.sqrMagnitude>.5f)
            for(int i=0;i<owners.Length;i++)if(owners[i]==DeliveryId){var delta=position-network.Nodes[i].Position;if(Mathf.Abs(Vector2.Dot(delta,heading.normalized))>=network.CellSize*(.5f+deliveryHalfLength))owners[i]=-1;}
        ReleaseDeliveryReservations();
    }
    readonly HashSet<int> manualCrossings = new HashSet<int>();
    int wrongWayNode=-1;
    float wrongWayDistance;
    bool wrongWayCharged;
    public bool RecordManualWrongWay(Vector2 from,Vector2 to)
    {
        if(network==null||(to-from).sqrMagnitude<.000001f)return false;
        Vector2 middle=(from+to)*.5f,step=to-from;
        TrafficRoadNetwork.Node closest=null;float best=float.PositiveInfinity;
        foreach(var node in network.Nodes){float distance=(node.Position-middle).sqrMagnitude;if(distance<best){best=distance;closest=node;}}
        if(closest==null)return false;
        if(wrongWayNode!=closest.Id){wrongWayNode=closest.Id;wrongWayDistance=0;wrongWayCharged=false;}
        // Only straight street sections. Junctions, bends and sideways access
        // manoeuvres do not have a stable lane direction to penalise.
        if(closest.Neighbours.Count!=2){wrongWayDistance=0;return false;}
        Vector2 axis=(network.Nodes[closest.Neighbours[0]].Position-closest.Position).normalized;
        Vector2 other=(network.Nodes[closest.Neighbours[1]].Position-closest.Position).normalized;
        Vector2 heading=step.normalized,offset=middle-closest.Position;
        float cell=network.CellSize;
        if(Vector2.Dot(axis,other)>-.99f||Mathf.Abs(Vector2.Dot(heading,axis))<.9f
            ||Mathf.Abs(offset.x)>cell*.5f||Mathf.Abs(offset.y)>cell*.5f){wrongWayDistance=0;return false;}
        Vector2 laneRight=new Vector2(heading.y,-heading.x);
        if(Vector2.Dot(offset,laneRight)>=-cell*.08f){wrongWayDistance=0;return false;}
        wrongWayDistance+=step.magnitude;
        if(wrongWayCharged||wrongWayDistance<cell*.30f)return false;
        wrongWayCharged=true;return true;
    }
    public bool CanDriveStep(Vector2 position,Vector2 step,bool ignoreSignal=false)
    {
        if(network==null||step.sqrMagnitude<.000001f)return true;
        if(ObstacleBlocksStep(position,step))return false;
        if(PedestrianBlocksStep(position,step))return false;
        if(!SignalsEnabled)return true;
        Vector2 heading=Mathf.Abs(step.x)>Mathf.Abs(step.y)?new Vector2(Mathf.Sign(step.x),0):new Vector2(0,Mathf.Sign(step.y));
        float cell=network.CellSize;
        foreach(var node in network.Nodes)
        {
            if(!node.IsIntersection)continue;
            Vector2 delta=node.Position-position;
            float ahead=Vector2.Dot(delta,heading),next=Vector2.Dot(delta-step,heading);
            if(ahead<cell*.5f||next>cell*.76f||ahead>cell*1.1f||Mathf.Abs(Cross(delta,heading))>cell*.49f)continue;
            if(owners[node.Id]==DeliveryId)continue;
            if(!ignoreSignal&&(!MovementAllowed(node.Id,heading,heading)||owners[node.Id]>=0))return false;
            if(owners[node.Id]<0)owners[node.Id]=DeliveryId;
        }
        return true;
    }
    // Called only after actual movement: a blocked attempt must never incur a fine.
    public int RecordManualCrossing(Vector2 from,Vector2 to)
    {
        if(!SignalsEnabled||network==null||(to-from).sqrMagnitude<.000001f)return 0;
        Vector2 step=to-from;
        Vector2 heading=Mathf.Abs(step.x)>Mathf.Abs(step.y)?new Vector2(Mathf.Sign(step.x),0):new Vector2(0,Mathf.Sign(step.y));
        float cell=network.CellSize;int violations=0;
        foreach(var node in network.Nodes)
        {
            if(!node.IsIntersection)continue;
            if(Vector2.Distance(from,node.Position)>cell*1.25f)manualCrossings.Remove(node.Id);
            Vector2 delta=node.Position-from;
            float ahead=Vector2.Dot(delta,heading),next=Vector2.Dot(delta-step,heading);
            if(ahead<=cell*.76f||next>cell*.76f||Mathf.Abs(Cross(delta,heading))>cell*.49f)continue;
            if(manualCrossings.Add(node.Id)&&TrafficSignalCycle.Aspect(elapsed,heading)==TrafficSignalAspect.Red)violations++;
        }
        return violations;
    }
    public void BeginDeliveryPath(TrafficDeliveryPath path)
    {
        EndDeliveryPath();deliveryPath=path;deliverySpeed=0;deliveryPathProgress=0;deliveryCrossingIndex=0;
    }
    public void EndDeliveryPath()
    {
        EndDeliveryTurn();
        mergeWait=0;mergeReservation=false;
        deliveryPath=null;ReleaseDeliveryReservations();
        deliveryRequestNode=-1;deliveryCrossingIndex=0;deliveryRequestTime=-1;deliverySpeed=0;
    }
    void ReleaseDeliveryReservations()
    {
        if(owners==null||network==null)return;
        for(int i=0;i<owners.Length;i++)if(owners[i]==DeliveryId)
        {
            bool approaching=false;
            if(deliveryPath!=null&&deliveryPresent)foreach(var crossing in deliveryPath.Crossings)
                if(crossing.Node==i&&deliveryPathProgress<=crossing.End+network.CellSize*deliveryHalfLength){approaching=true;break;}
            if(approaching)continue;
            Vector2 delta=deliveryPosition-network.Nodes[i].Position;
            float half=network.CellSize*(.58f+deliveryHalfLength);
            if(!deliveryPresent||Mathf.Abs(delta.x)>half||Mathf.Abs(delta.y)>half)owners[i]=-1;
        }
    }
    static bool SeparateStraightLanes(Crossing a,Crossing b)
        => Vector2.Dot(a.Approach,a.Direction)>.98f && Vector2.Dot(b.Approach,b.Direction)>.98f
            && Vector2.Dot(a.Approach,b.Approach)<-.98f;
    bool DeliveryJunctionAvailable(Crossing crossing)
    {
        int owner=owners[crossing.Node];
        if(owner<0 || owner==DeliveryId)return true;
        if(owner>=agents.Length)return false;
        var car=agents[owner];
        return car.Active && car.NextCrossing<car.Crossings.Count
            && SeparateStraightLanes(crossing,car.Crossings[car.NextCrossing]);
    }
    bool ConflictsWithDeliveryInside(Crossing crossing)
    {
        if(deliveryPath==null || !deliveryPresent || deliveryCrossingIndex>=deliveryPath.Crossings.Count)return false;
        var active=deliveryPath.Crossings[deliveryCrossingIndex];
        return active.Node==crossing.Node && deliveryPathProgress>=active.Start-network.CellSize*deliveryHalfLength
            && deliveryPathProgress<=active.End+network.CellSize*deliveryHalfLength
            && !SeparateStraightLanes(active,crossing);
    }
    bool MergeConflicts(Agent car)
    {
        float cell=network.CellSize;
        float begin=Mathf.Max(0,deliveryPath.MergeDistance-cell*.35f);
        float end=Mathf.Min(deliveryPath.Length,deliveryPath.MergeDistance+cell*.55f);
        for(float at=begin;at<=end+cell*.05f;at+=cell*.10f)
        {
            deliveryPath.Sample(Mathf.Min(at,end),out var point,out _);
            var delta=point-car.Position;
            float along=Vector2.Dot(delta,car.Heading);
            if(along>-cell*(TrafficFleetCatalog.HalfLength(car.Model)+deliveryHalfLength+.08f)
                && along<car.Speed*.65f+cell*.30f
                && Mathf.Abs(Cross(delta,car.Heading))<cell*(deliveryWidth+TrafficFleetCatalog.Size(car.Model).x)*.5f+cell*.05f)return true;
        }
        return false;
    }
    bool DeliveryExitClear(Crossing crossing)
    {
        float cell=network.CellSize;
        foreach(var car in agents)if(car.Active&&car.State!=TrafficDrivingState.Recovering)
        {
            if(Vector2.Dot(car.Heading,crossing.Direction)<.7f)continue;
            Vector2 delta=car.Position-crossing.Exit;
            float ahead=Vector2.Dot(delta,crossing.Direction);
            if(ahead>-cell*.2f&&ahead<cell*(deliveryHalfLength+TrafficFleetCatalog.HalfLength(car.Model)+settings.safetyGap)
                &&Mathf.Abs(Cross(delta,crossing.Direction))<cell*.19f)return false;
        }
        return true;
    }
    public float AdvanceDelivery(float progress,float speedLimit,float dt,float halfLength,out bool waiting)
    {
        waiting=false;if(deliveryPath==null||network==null||dt<=0)return 0;
        deliveryPathProgress=progress;
        float cell=network.CellSize,allowed=float.PositiveInfinity;
        allowed=ObstacleAllowance(deliveryPath,progress,halfLength);
        deliveryHalfLength=halfLength;
        float lookAhead = cell*.65f + speedLimit*speedLimit/(2f*settings.deceleration*cell);
        foreach(var car in agents)if(car.Active&&car.State!=TrafficDrivingState.Recovering
            &&deliveryPath.LeaderDistance(car.Position,car.Heading,progress,lookAhead,
                cell*((deliveryWidth+TrafficFleetCatalog.Size(car.Model).x)*.5f+.025f),out float ahead,extendEnd:true,minimumAlignment:.7f))
            allowed=Mathf.Min(allowed,ahead-cell*(halfLength+TrafficFleetCatalog.HalfLength(car.Model)+settings.safetyGap));
        // Give way at a driveway before entering either street lane.
        float mergeLine=deliveryPath.MergeDistance-cell*(halfLength+.05f)-progress;
        if(mergeLine>-cell*.05f&&mergeLine<cell*.65f)
        {
            bool yielding=false;
            foreach(var car in agents)if(car.Active&&car.State!=TrafficDrivingState.Recovering)
            {
                if(MergeConflicts(car))
                { allowed=Mathf.Min(allowed,Mathf.Max(0,mergeLine));yielding=true; }
            }
            mergeWait=yielding?mergeWait+dt:mergeWait;
            // After giving way, request a gap instead of waiting forever for a
            // continuous stream. Cars already at the driveway continue through.
            if(mergeWait>2f)mergeReservation=true;
        }
        if(progress>deliveryPath.MergeDistance+cell*.9f)mergeReservation=false;
        deliveryRequestNode=-1;
        while(deliveryCrossingIndex<deliveryPath.Crossings.Count)
        {
            var crossing=deliveryPath.Crossings[deliveryCrossingIndex];
            if(progress>crossing.End+cell*halfLength)
            {if(owners[crossing.Node]==DeliveryId)owners[crossing.Node]=-1;deliveryCrossingIndex++;continue;}
            float line=crossing.Start-cell*(halfLength+.025f)-progress;
            bool green = !SignalsEnabled || TrafficSignalCycle.Aspect(elapsed,crossing.Approach)==TrafficSignalAspect.Green;
            if(owners[crossing.Node]==DeliveryId&&line>cell*.01f&&!green)owners[crossing.Node]=-1;
            if(line<cell*.65f&&owners[crossing.Node]!=DeliveryId)
            {
                if(deliveryRequestTime<0)deliveryRequestTime=elapsed;
                deliveryRequestNode=crossing.Node;deliveryRequestApproach=crossing.Approach;
                bool committed=progress>=crossing.Start-cell*halfLength;
                bool can=(green||committed)
                    &&DeliveryJunctionAvailable(crossing)&&DeliveryExitClear(crossing);
                if(can&&!committed)foreach(var car in agents)
                {
                    if(!car.Active||car.State==TrafficDrivingState.Recovering||car.RequestTime<0||car.NextCrossing>=car.Crossings.Count)continue;
                    var request=car.Crossings[car.NextCrossing];
                    // A car behind the delivery cannot take priority on the same approach.
                    bool behind=Vector2.Dot(crossing.Approach,request.Approach)>.7f&&
                        Vector2.Dot(car.Position-deliveryPosition,crossing.Approach)<-cell*.05f;
                    if(request.Node==crossing.Node&&!SeparateStraightLanes(crossing,request)&&!behind&&request.Start-cell*(TrafficFleetCatalog.HalfLength(car.Model)+.05f)-car.Progress<cell*.14f&&SignalAllows(request)&&ExitClear(car,request)&&car.RequestTime<=deliveryRequestTime){can=false;break;}
                }
                if(can&&allowed>Mathf.Max(0,line)){if(owners[crossing.Node]<0)owners[crossing.Node]=DeliveryId;}
                else allowed=Mathf.Min(allowed,Mathf.Max(0,line));
            }
            break;
        }
        if(deliveryRequestNode<0)deliveryRequestTime=-1;
        float desired=speedLimit;
        if(!float.IsPositiveInfinity(allowed))desired=Mathf.Min(desired,Mathf.Sqrt(2*settings.deceleration*cell*Mathf.Max(0,allowed)));
        deliverySpeed=Mathf.MoveTowards(deliverySpeed,desired,(desired>deliverySpeed?settings.acceleration:settings.deceleration)*cell*dt);
        float step=deliverySpeed*dt;
        if(!float.IsPositiveInfinity(allowed))step=Mathf.Min(step,Mathf.Max(0,allowed));
        float permittedStep = LimitDeliveryAtVehicles(progress,LimitDeliveryAtPedestrianCrosswalk(progress,step));
        waiting=desired<cell*.04f || permittedStep < step;
        step=permittedStep;
        if(step<.00001f)deliverySpeed=0;
        return step;
    }
    float LimitDeliveryAtVehicles(float progress, float step)
    {
        if (step<=0f) return step;
        float cell=network.CellSize;
        Vector2 body=DeliverySize;
        deliveryPath.Sample(progress,out var origin,out var heading);
        if (heading.sqrMagnitude<.5f) return step;
        int samples=Mathf.Max(1,Mathf.CeilToInt(step/(cell*.035f)));
        float range=cell*.75f+step;
        foreach(var car in agents)
        {
            if(!car.Active||car.State==TrafficDrivingState.Recovering||(car.Position-origin).sqrMagnitude>range*range)continue;
            float previous=VehicleOverlapDepth(car,origin,heading,body,cell);
            Vector2 previousPoint=origin;
            for(int i=1;i<=samples;i++)
            {
                deliveryPath.Sample(progress+step*i/samples,out var point,out var tangent);
                float overlap=VehicleOverlapDepth(car,point,tangent,body,cell);
                if(BlocksContact(previous,overlap,previousPoint-car.Position,point-car.Position,cell))
                {
                    step*= (i-1f)/samples;
                    break;
                }
                previous=overlap;
                previousPoint=point;
            }
        }
        return step;
    }
    internal static float VehicleOverlapDepth(Agent car, Vector2 position, Vector2 heading, Vector2 body, float cell)
        => VehicleOverlapDepth(position,heading,body,car.Position,car.Heading,TrafficFleetCatalog.Size(car.Model)*cell);

    internal static bool BlocksContact(float before,float after,Vector2 oldOffset,Vector2 newOffset,float cell)
    {
        float tolerance=cell*.0001f;
        if(after<=tolerance)return false;
        return before<=tolerance||after>before+tolerance||
            after>=before-tolerance&&newOffset.sqrMagnitude<=oldOffset.sqrMagnitude;
    }

    static float VehicleOverlapDepth(Vector2 position,Vector2 heading,Vector2 body,
        Vector2 otherPosition,Vector2 otherHeading,Vector2 size)
    {
        Vector2 relative=position-otherPosition;
        Vector2 right=new Vector2(heading.y,-heading.x), carRight=new Vector2(otherHeading.y,-otherHeading.x);
        float Depth(Vector2 axis)
        {
            float own=Mathf.Abs(Vector2.Dot(heading,axis))*body.y+Mathf.Abs(Vector2.Dot(right,axis))*body.x;
            float other=Mathf.Abs(Vector2.Dot(otherHeading,axis))*size.y+Mathf.Abs(Vector2.Dot(carRight,axis))*size.x;
            return (own+other)*.5f-Mathf.Abs(Vector2.Dot(relative,axis));
        }
        return Mathf.Min(Mathf.Min(Depth(heading),Depth(right)),Mathf.Min(Depth(otherHeading),Depth(carRight)));
    }

    float LimitAgentAtDelivery(Agent car,float step,float dt)
    {
        if(!deliveryPresent||step<=0f||car.FollowingPath==null)return step;
        float cell=network.CellSize,range=cell+step;
        if((car.Position-deliveryPosition).sqrMagnitude>range*range)return step;
        Vector2 body=TrafficFleetCatalog.Size(car.Model)*cell;
        Vector2 oldOffset=car.Position-deliveryPosition;
        float before=VehicleOverlapDepth(car.Position,car.Heading,body,deliveryPosition,deliveryHeading,DeliverySize);
        int samples=Mathf.Max(1,Mathf.CeilToInt(step/(cell*.035f)));
        for(int i=1;i<=samples;i++)
        {
            car.FollowingPath.Sample(car.Progress+step*i/samples,out var point,out var tangent);
            var heading=Vector2.Lerp(car.Heading,tangent,Mathf.Min(1,dt*15)).normalized;
            float after=VehicleOverlapDepth(point,heading,body,deliveryPosition,deliveryHeading,DeliverySize);
            if(BlocksContact(before,after,oldOffset,point-deliveryPosition,cell))return step*(i-1f)/samples;
            before=after;
            oldOffset=point-deliveryPosition;
        }
        return step;
    }
    public float DeliveryTurnSignal => deliveryPath == null
        ? 0f : TurnSignal(deliveryPath.Crossings, deliveryCrossingIndex, deliveryPathProgress);

    public float TurnSignal(Agent car) => TurnSignal(car.Crossings, car.NextCrossing, car.Progress);

    float TurnSignal(IReadOnlyList<Crossing> crossings, int index, float progress)
    {
        if (index >= crossings.Count) return 0f;
        var crossing = crossings[index];
        if (crossing.Start - progress > network.CellSize * 1.15f || progress > crossing.End)
            return 0f;
        float bend = Cross(crossing.Approach, crossing.Direction);
        return Mathf.Abs(bend) > .25f ? -Mathf.Sign(bend) : 0f;
    }

    public float EstimateDeliveryQueueDelay(TrafficDeliveryPath path,float speed)
    {
        if(network==null||path==null||speed<=0)return 0;
        float delay=0,cell=network.CellSize;
        foreach(var car in agents)if(car.Active&&car.State!=TrafficDrivingState.Recovering
            &&path.LeaderDistance(car.Position,car.Heading,0,path.Length,cell*.19f,out float distance))
        {
            float shared=Mathf.Min(cell*2,Mathf.Max(0,path.Length-distance));
            delay=Mathf.Max(delay,shared/Mathf.Max(cell*.35f,car.Speed)-shared/speed);
        }
        delay=Mathf.Max(0,delay);
        // The preview and the planning deadline must include red lights even on an empty street.
        if(SignalsEnabled)foreach(var crossing in path.Crossings)
            delay+=TrafficSignalCycle.WaitForGreen(elapsed+Mathf.Max(0,crossing.Start-cell*(deliveryHalfLength+.05f))/speed+delay,crossing.Approach);
        return delay;
    }
    bool deliveryTurning,deliveryTurnRequested;
    Vector2 deliveryTurnCenter;
    public bool TryReserveDeliveryTurn(Vector2 center,Vector2 incoming,float duration)
    {
        if(network==null)return true;
        deliveryTurnCenter=center;deliveryTurnRequested=true;
        float cell=network.CellSize;
        // Request the gap from outside the junction. Holding its reservation
        // while waiting for a queued car creates a circular wait.
        if(deliveryPresent)foreach(var node in network.Nodes)
        {
            if(!node.IsIntersection||(node.Position-center).sqrMagnitude>cell*cell*.30f)continue;
            var delta=deliveryPosition-node.Position;float half=cell*(.56f+deliveryHalfLength);
            if(Mathf.Abs(delta.x)<=half&&Mathf.Abs(delta.y)<=half)continue;
            if(owners[node.Id]==DeliveryId)owners[node.Id]=-1;
            if(deliveryRequestNode==node.Id){deliveryRequestNode=-1;deliveryRequestTime=-1;}
        }
        foreach(var car in agents)
        {
            if(!car.Active||car.State==TrafficDrivingState.Recovering)continue;
            if(CarOutsideTurnJunction(car,cell,out int junction))
            {
                if(owners[junction]==car.Id)owners[junction]=-1;
                continue;
            }
            var delta=car.Position-center;
            // Cars queued behind the delivery remain behind the reserved turn area.
            if(Vector2.Dot(delta,incoming)<-cell*.45f&&Vector2.Dot(car.Heading,incoming)>.7f)continue;
            var movement=car.Heading*car.Speed*Mathf.Min(duration+.3f,.85f);
            float t=movement.sqrMagnitude>.001f?Mathf.Clamp01(Vector2.Dot(center-car.Position,movement)/movement.sqrMagnitude):0;
            float clearance=cell*(.50f+TrafficFleetCatalog.HalfLength(car.Model));
            if(Vector2.Distance(car.Position+movement*t,center)<clearance)return false;
        }
        deliveryTurnCenter=center;deliveryTurning=true;return true;
    }
    public float DeliveryTurnClearance(Vector2 center,float halfLength)
    {
        float cell=network!=null?network.CellSize:70;
        if(network!=null)foreach(var node in network.Nodes)
            if(node.IsIntersection&&(node.Position-center).sqrMagnitude<cell*cell*.02f)return cell*(.60f+halfLength);
        return cell*.18f;
    }
    bool TurnBlocksCrossing(Crossing crossing)
    {
        if(!(deliveryTurning||deliveryTurnRequested)||crossing.Node<0)return false;
        float cell=network.CellSize;
        if((network.Nodes[crossing.Node].Position-deliveryTurnCenter).sqrMagnitude<cell*cell*.30f)return true;
        // A short exit cannot store a queue without blocking its junction.
        // Hold new arrivals before that junction; already committed cars clear it.
        var delta=deliveryTurnCenter-crossing.Exit;float ahead=Vector2.Dot(delta,crossing.Direction);
        return ahead>=-cell*.05f&&ahead<cell*.9f&&Mathf.Abs(Cross(delta,crossing.Direction))<cell*.5f;
    }
    bool CarOutsideTurnJunction(Agent car,float cell,out int junction)
    {
        junction=-1;if(car.NextCrossing>=car.Crossings.Count)return false;
        var crossing=car.Crossings[car.NextCrossing];
        if(!TurnBlocksCrossing(crossing)||car.Progress+cell*TrafficFleetCatalog.HalfLength(car.Model)>crossing.Start-cell*.02f)return false;
        junction=crossing.Node;return true;
    }
    public void EndDeliveryTurn(){deliveryTurning=false;deliveryTurnRequested=false;}
    void Drive(Agent car,float dt)
    {
        float cell=network.CellSize;car.Age+=dt;
        float halfLength=TrafficFleetCatalog.HalfLength(car.Model);
        if(car.BusDwellRemaining>0)
        {
            car.BusDwellRemaining=Mathf.Max(0,car.BusDwellRemaining-dt);car.Speed=0;car.Stopped=0;
            car.State=TrafficDrivingState.Waiting;
            if(car.BusDwellRemaining<=0)BusServicesCompleted++;
            return;
        }
        float allowed=car.RouteBlocked?Mathf.Max(0,car.BlockedAt-car.Progress):float.PositiveInfinity;
        float incidentAllowance=ObstacleAllowance(car.FollowingPath,car.Progress,halfLength,car.SampleIndex+1);
        allowed=Mathf.Min(allowed,incidentAllowance);
        if(car.Model==7&&!car.BusServed&&car.BusStopId>=0)
            allowed=Mathf.Min(allowed,Mathf.Max(0,car.BusStopProgress-car.Progress));
        if(mergeReservation&&deliveryPath!=null
            &&car.FollowingPath.LeaderDistance(deliveryPath.MergePosition,car.Heading,car.Progress,cell*3,cell*.60f,out float mergeAhead,car.SampleIndex+1)
            &&mergeAhead>cell*.68f)
        {
            float stop=car.Progress+mergeAhead-cell*.85f;
            // A driveway gap must not hold a car with its rear still inside
            // an intersection. Finish clearing that junction before yielding.
            if(car.NextCrossing<car.Crossings.Count)
            {
                var occupied=car.Crossings[car.NextCrossing];
                if(occupied.Node>=0&&owners[occupied.Node]==car.Id&&car.Progress>=occupied.Start)
                    stop=Mathf.Max(stop,occupied.End+cell*(halfLength+.03f));
            }
            allowed=Mathf.Min(allowed,Mathf.Max(0,stop-car.Progress));
        }
        if((deliveryTurning||deliveryTurnRequested) && car.FollowingPath.LeaderDistance(deliveryTurnCenter,car.Heading,car.Progress,cell*3,cell*.65f,out float turnAhead,car.SampleIndex+1)
            &&(deliveryTurning||turnAhead>cell*.8f))
        {
            // Request a safe gap; cars already in the manoeuvre area finish passing.
            float stop=car.Progress+turnAhead-cell*.8f;
            if(car.NextCrossing<car.Crossings.Count){var crossing=car.Crossings[car.NextCrossing];if(crossing.Node>=0&&owners[crossing.Node]==car.Id&&car.Progress>=crossing.Start)stop=Mathf.Max(stop,crossing.End+cell*(halfLength+.03f));}
            allowed=Mathf.Min(allowed,Mathf.Max(0,stop-car.Progress));
        }
        // Liderança local: inclui distância para frenagem e mantém a separação lateral.
        foreach(Agent other in agents)
        {
            if(!other.Active||other==car||other.State==TrafficDrivingState.Recovering)continue;
            if(car.FollowingPath.LeaderDistance(other.Position,other.Heading,car.Progress,cell*2,cell*.19f,out float ahead,car.SampleIndex+1))
                allowed=Mathf.Min(allowed,ahead-cell*(halfLength+TrafficFleetCatalog.HalfLength(other.Model)+settings.safetyGap));
        }
        if(deliveryPresent&&Vector2.Dot(deliveryHeading,car.Heading)>.25f)
        {
            if(car.FollowingPath.LeaderDistance(deliveryPosition,deliveryHeading,car.Progress,cell*2,cell*.19f,out float ahead,car.SampleIndex+1))
                allowed=Mathf.Min(allowed,ahead-cell*(halfLength+deliveryHalfLength+settings.safetyGap));
        }
        while(car.NextCrossing<car.Crossings.Count)
        {
            var crossing=car.Crossings[car.NextCrossing];
            if(crossing.Node<0)break;
            // Hold the junction until the rear clears the exit.
            if(car.Progress>crossing.End+cell*(halfLength+.02f)){if(owners[crossing.Node]==car.Id)owners[crossing.Node]=-1;car.NextCrossing++;car.RequestTime=-1;continue;}
            float toLine=crossing.Start-cell*(halfLength+.05f)-car.Progress;
            if(owners[crossing.Node]==car.Id&&toLine>cell*.01f&&!SignalAllows(crossing))owners[crossing.Node]=-1;
            if(toLine<cell*.65f&&owners[crossing.Node]!=car.Id)
            {
                if(car.RequestTime<0)car.RequestTime=elapsed;
                bool can=SignalAllows(crossing)&&owners[crossing.Node]<0&&!TurnBlocksCrossing(crossing)&&!ConflictsWithDeliveryInside(crossing)&&ExitClear(car,crossing);
                if(can&&deliveryPath!=null&&deliveryRequestNode==crossing.Node&&deliveryRequestTime>=0
                    &&deliveryRequestTime<car.RequestTime
                    &&(Vector2.Dot(crossing.Approach,deliveryRequestApproach)<.7f||Vector2.Dot(deliveryPosition-car.Position,crossing.Approach)>=-cell*.05f)
                    &&deliveryCrossingIndex<deliveryPath.Crossings.Count)
                {
                    var deliveryCrossing=deliveryPath.Crossings[deliveryCrossingIndex];
                    if(SignalAllows(deliveryCrossing)&&DeliveryExitClear(deliveryCrossing))can=false;
                }
                if(can)foreach(Agent other in agents)
                {
                    if(!other.Active||other==car||other.State==TrafficDrivingState.Recovering||other.NextCrossing>=other.Crossings.Count||other.RequestTime<0)continue;
                    var request=other.Crossings[other.NextCrossing];
                    if(TurnBlocksCrossing(request)||!ApproachClear(other,request))continue;
                    if(request.Node==crossing.Node&&SignalAllows(request)
                        &&(Vector2.Dot(crossing.Approach,request.Approach)<.7f||Vector2.Dot(other.Position-car.Position,crossing.Approach)>=-cell*.05f)
                        &&ExitClear(other,request)&&(other.RequestTime<car.RequestTime-.001f||Mathf.Abs(other.RequestTime-car.RequestTime)<.001f&&other.Id<car.Id)){can=false;break;}
                }
                if(can&&allowed>Mathf.Max(0,toLine))owners[crossing.Node]=car.Id;
                else allowed=Mathf.Min(allowed,Mathf.Max(0,toLine));
            }
            break;
        }
        int next=Mathf.Min(car.SampleIndex+1,car.Samples.Count-1);
        float desired=car.FreeSpeed*(car.Samples[next].Turning?settings.turnSpeed:1);
        if(!float.IsPositiveInfinity(allowed))desired=Mathf.Min(desired,Mathf.Sqrt(2*settings.deceleration*cell*Mathf.Max(0,allowed)));
        car.State=desired<.04f*cell?TrafficDrivingState.Waiting:car.Samples[next].Turning?TrafficDrivingState.Turning:desired<car.FreeSpeed*.75f?TrafficDrivingState.SlowingDown:TrafficDrivingState.Driving;
        car.Speed=Mathf.MoveTowards(car.Speed,desired,(desired>car.Speed?settings.acceleration:settings.deceleration)*cell*dt);
        float step=car.Speed*dt;if(!float.IsPositiveInfinity(allowed))step=Mathf.Min(step,Mathf.Max(0,allowed));
        step=LimitAgentAtDelivery(car,LimitStepAtActiveCrosswalk(car,step),dt);
        // A short simulation tick must not erase the acceleration accumulated this frame.
        if(step<cell*.000001f){car.Stopped+=dt;car.Speed=0;}else car.Stopped=0;
        car.Progress+=step;
        float total=car.Samples[car.Samples.Count-1].Distance;
        if(car.Progress>=total){car.State=TrafficDrivingState.Exiting;AgentExited?.Invoke(car);Release(car,true);return;}
        while(car.SampleIndex+1<car.Samples.Count-1&&car.Samples[car.SampleIndex+1].Distance<car.Progress)car.SampleIndex++;
        var a=car.Samples[car.SampleIndex];var b=car.Samples[car.SampleIndex+1];
        car.Position=Vector2.Lerp(a.Position,b.Position,Mathf.InverseLerp(a.Distance,b.Distance,car.Progress));
        Vector2 heading=(b.Position-a.Position).normalized;
        car.Heading=Vector2.Lerp(car.Heading,heading,Mathf.Min(1,dt*15)).normalized;
        BeginBusDwellIfArrived(car);
        if(car.Progress>total-cell)car.State=TrafficDrivingState.Exiting;
        // A queue is not a reason to remove a visible car. Reconsider its request,
        // keeping the occupied junction reserved until the actual vehicle clears it.
        if(incidentAllowance<cell*.01f){car.Stopped=0;car.Age=0;}
        if(car.Stopped>settings.stuckTimeout||car.Age>settings.tripTimeout)
        {
            car.Stopped=0;car.Age=0;
            if(car.NextCrossing>=car.Crossings.Count||car.Crossings[car.NextCrossing].Node<0
                ||owners[car.Crossings[car.NextCrossing].Node]!=car.Id)car.RequestTime=-1;
        }
    }
    bool ExitClear(Agent car,Crossing crossing)
    {
        float cell=network.CellSize;
        foreach(Agent other in agents)if(other.Active&&other!=car&&other.State!=TrafficDrivingState.Recovering)
        {
            Vector2 delta=other.Position-crossing.Exit;float ahead=Vector2.Dot(delta,crossing.Direction);
            // Reserve room for the whole vehicle to leave the crossing before
            // joining a queue: rear clearance plus the normal following gap.
            if(ahead>-cell*.2f&&ahead<cell*(TrafficFleetCatalog.Size(car.Model).y+TrafficFleetCatalog.HalfLength(other.Model)+.02f+settings.safetyGap)&&Mathf.Abs(Cross(delta,crossing.Direction))<cell*.2f)return false;
        }
        if(deliveryPresent)
        {
            Vector2 delta=deliveryPosition-crossing.Exit;float ahead=Vector2.Dot(delta,crossing.Direction);
            if(ahead>-cell*.2f&&ahead<cell*(TrafficFleetCatalog.Size(car.Model).y+deliveryHalfLength+.02f+settings.safetyGap)
                &&Mathf.Abs(Cross(delta,crossing.Direction))<cell*.19f)return false;
        }
        return true;
    }
    bool ApproachClear(Agent car,Crossing crossing)
    {
        float cell=network.CellSize,half=TrafficFleetCatalog.HalfLength(car.Model);
        float line=Mathf.Max(0,crossing.Start-cell*(half+.05f)-car.Progress);
        foreach(var leader in agents)
        {
            if(!leader.Active||leader==car||leader.State==TrafficDrivingState.Recovering)continue;
            if(car.FollowingPath.LeaderDistance(leader.Position,leader.Heading,car.Progress,cell*2,cell*.19f,out float ahead,car.SampleIndex+1)
                &&ahead-cell*(half+TrafficFleetCatalog.HalfLength(leader.Model)+settings.safetyGap)<=line)return false;
        }
        if(deliveryPresent&&Vector2.Dot(deliveryHeading,car.Heading)>.25f
            &&car.FollowingPath.LeaderDistance(deliveryPosition,deliveryHeading,car.Progress,cell*2,cell*.19f,out float deliveryAhead,car.SampleIndex+1)
            &&deliveryAhead-cell*(half+deliveryHalfLength+settings.safetyGap)<=line)return false;
        return true;
    }
    void Release(Agent car,bool exited)
    {
        if(!car.Active)return;for(int i=0;i<owners.Length;i++)if(owners[i]==car.Id)owners[i]=-1;
        car.Active=false;car.Speed=0;ActiveCount--;if(exited)Exited++;
    }
    void Measure(float dt)
    {
        Array.Clear(counts,0,counts.Length);Array.Clear(speeds,0,speeds.Length);Array.Clear(freeSpeeds,0,freeSpeeds.Length);
        foreach(Agent car in agents)if(car.Active&&car.State!=TrafficDrivingState.Recovering)
        {
            // O ponto da rota carrega o nó; não há buscas globais por objetos.
            int id=car.Samples[Mathf.Min(car.SampleIndex+1,car.Samples.Count-1)].Node;
            if(id<0||id>=counts.Length)continue;counts[id]++;speeds[id]+=car.Speed;freeSpeeds[id]+=car.FreeSpeed;
        }
        for(int i=0;i<states.Length;i++)
        {
            var state=states[i];float capacity=settings.streetCapacity;var node=network.Nodes[i];
            if(settings.regions!=null)foreach(var zone in settings.regions)if(zone!=null&&zone.cells.Contains(new Vector2Int(node.Column,node.Row)))capacity*=zone.capacity;
            state.Count=counts[i];state.MeanSpeed=counts[i]>0?speeds[i]/counts[i]:settings.speed.y*network.CellSize;state.Density=counts[i]/Mathf.Max(1,capacity);
            float slowdown=counts[i]>0?1-speeds[i]/Mathf.Max(1,freeSpeeds[i]):0;
            // Ocupação sem perda de velocidade indica fluxo, não congestionamento intenso.
            float score=Mathf.Clamp01(.28f*Mathf.Clamp01(state.Density)+.72f*slowdown*Mathf.Clamp01(state.Density*1.5f));
            state.Score=Mathf.Lerp(state.Score,score,1-Mathf.Exp(-dt/1.5f));state.Hold+=dt;
            int target=0;for(int level=0;level<4;level++){float threshold=settings.thresholds[level];if(state.Score>=threshold+(state.Level>level?-settings.hysteresis:settings.hysteresis))target=level+1;}
            if(TutorialFlow)target=0;
            if(target!=state.Level&&state.Hold>=settings.levelHold){state.Level+=Math.Sign(target-state.Level);state.Hold=0;LevelsChanged=true;}
            states[i]=state;
        }
    }
    public float SpeedMultiplier(int row,int column)
    {
        if(network==null||!network.TryGetNode(row,column,out var node))return 1;
        switch(states[node.Id].Level){case 1:return .88f;case 2:return .70f;case 3:return .48f;case 4:return .26f;default:return 1;}
    }
    public int Level(int row,int column)=>network!=null&&network.TryGetNode(row,column,out var node)?states[node.Id].Level:0;
    public int ReservedIntersections {get{int count=0;if(owners!=null)foreach(int owner in owners)if(owner>=0)count++;return count;}}
}





