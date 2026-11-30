using System.Collections.Generic;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(GridManager)),DisallowMultipleComponent]
public sealed class CityActivities : MonoBehaviour
{
    sealed class Shop { public Image Customer,Parcels,Sign; public Vector2 Street,Door,Away,Position; public int Style,State; public float Timer,Visibility,Transition;public Vector2 Heading;public bool Walking;public readonly CityPedestrianMotion Visual=new CityPedestrianMotion(); }
    sealed class Stop
    {
        public GridCell Road; public Vector2 Direction,Position,Queue; public int Id;
        public Image Sign,Shelter;public Rect? WaitingPavement; public Image[] Passengers;
        public readonly CityBusPassenger[] People=new CityBusPassenger[3];
        public readonly CityPedestrianMotion[] Visuals=new CityPedestrianMotion[3];
        public TrafficSimulation.Agent Bus;public int BusTrip;public bool Closing;public float ServiceTime;
    }
    static readonly ProfilerMarker Marker=new ProfilerMarker("UrbanLink.CityActivities");
    readonly List<Shop> shops=new List<Shop>(6);
    readonly List<Stop> stops=new List<Stop>(3);
    readonly List<TrafficSimulation.BusStop> registered=new List<TrafficSimulation.BusStop>(3);
    GridManager grid;CityAmbientLife life;CityPeopleLayer peopleLayer;RectTransform root;GridCell mapIdentity;
    bool dirty=true;int buildFrame;float clock;
    public int ShopCount=>shops.Count;
    public int BusStopCount=>stops.Count;
    public int VisiblePeople { get; private set; }
    public int CompletedShopVisits {get;private set;}
    public int BoardedPassengers {get;private set;}
    public bool showGizmos;
    public float SimulatedSeconds=>clock;
    public int ReturningPassengers {get{int count=0;foreach(var stop in stops)foreach(var person in stop.People)if(person.State==CityPassengerState.ReturningToQueue)count++;return count;}}
    [Min(.1f)] public float boardingWalkSpeed=.32f;
    [Min(.05f)] public float boardingTransitionSeconds=.25f;
    public void KeepAbovePaint(){if(root!=null)root.SetAsLastSibling();}
    void OnEnable(){grid=GetComponent<GridManager>();life=GetComponent<CityAmbientLife>();grid.RoadLayoutChanged+=MarkDirty;if(root!=null)root.gameObject.SetActive(true);MarkDirty();}
    void OnDisable(){if(grid!=null){grid.RoadLayoutChanged-=MarkDirty;grid.Traffic?.Simulation?.SetBusStops(null);}foreach(var stop in stops){foreach(var person in stop.People)person.Cancel();stop.Bus=null;}if(root!=null)root.gameObject.SetActive(false);foreach(var shop in shops)if(shop.Customer!=null)shop.Customer.gameObject.SetActive(false);foreach(var stop in stops)if(stop.Passengers!=null)foreach(var image in stop.Passengers)if(image!=null)image.gameObject.SetActive(false);}
    void ClearPeople()
    {
        void Remove(Image image){if(image==null)return;if(peopleLayer!=null)peopleLayer.Remove(image);else Destroy(image.gameObject);}
        foreach(var shop in shops)Remove(shop.Customer);
        foreach(var stop in stops)if(stop.Passengers!=null)foreach(var image in stop.Passengers)Remove(image);
    }
    void OnDestroy(){ClearPeople();}
    void MarkDirty(){dirty=true;buildFrame=Time.frameCount+3;if(root!=null&&mapIdentity!=grid.GetCell(0,0))root.gameObject.SetActive(false);}
    Image Picture(string name,Sprite sprite,Vector2 point,Vector2 size)
    {
        var obj=new GameObject(name,typeof(RectTransform),typeof(CanvasRenderer),typeof(Image));obj.layer=grid.gridParent.gameObject.layer;
        var image=obj.GetComponent<Image>();image.rectTransform.SetParent(root,false);
        image.rectTransform.anchorMin=image.rectTransform.anchorMax=Vector2.one*.5f;
        image.rectTransform.anchoredPosition=point;image.rectTransform.sizeDelta=size;
        if(name.StartsWith("ClienteDaLoja")||name.StartsWith("Passageiro_"))image.rectTransform.pivot=new Vector2(.5f,.18f);
        image.sprite=sprite;image.enabled=sprite!=null;image.preserveAspect=true;image.raycastTarget=false;
        if(name.StartsWith("ClienteDaLoja")||name.StartsWith("Passageiro_")){peopleLayer??=GetComponent<CityPeopleLayer>()??gameObject.AddComponent<CityPeopleLayer>();peopleLayer.Register(image);}
        return image;
    }
    Vector2 Position(GridCell cell)=>((RectTransform)cell.transform).anchoredPosition;
    bool Land(GridCell cell)=>cell!=null&&cell.baseCellType==GridCell.CellType.Empty&&cell.ServiceOwner==null;
    void Build()
    {
        dirty=false;
        if(root!=null&&mapIdentity==grid.GetCell(0,0)&&stops.Count>0){RegisterStops();return;}
        ClearPeople();if(root!=null)Destroy(root.gameObject);
        shops.Clear();stops.Clear();mapIdentity=grid.GetCell(0,0);
        var obj=new GameObject("AtividadesDaCidade",typeof(RectTransform));obj.layer=grid.gridParent.gameObject.layer;
        root=obj.GetComponent<RectTransform>();root.SetParent(grid.gridParent,false);root.anchorMin=root.anchorMax=root.pivot=Vector2.one*.5f;
        if(TrainingSession.Active)return;
        var theme=UrbanVisualTheme.Current;if(theme==null||!CityPedestrianVisual.Available)return;
        var candidates=new List<GridCell>();
        for(int r=0;r<grid.rows;r++)for(int c=0;c<grid.columns;c++){var cell=grid.GetCell(r,c);if(Land(cell)&&cell.HasCommercialArtwork)candidates.Add(cell);}
        candidates.Sort((a,b)=>((a.row*17+a.column*31)%101).CompareTo((b.row*17+b.column*31)%101));
        float size=grid.cellSize;
        for(int i=0;i<Mathf.Min(6,candidates.Count);i++)
        {
            var cell=candidates[i];Vector2 outward=Quaternion.Euler(0,0,cell.EntranceTurns*90)*Vector2.down;
            var tangent=new Vector2(-outward.y,outward.x);var center=Position(cell);
            var entrance=cell.GetComponent<CityShopEntrance>();
            if(entrance==null||!entrance.TryGetPoints(grid.gridParent,size,out var approach,out var door))continue;
            var shop=new Shop{Street=approach,Door=door,Style=i%CityPedestrianVisual.StyleCount,Timer=i*1.7f,Transition=entrance.transitionSeconds};
            shop.Away=shop.Street+tangent*size*.30f;
            shop.Position=shop.Away;shop.Visual.Reset(shop.Position,shop.Door-shop.Street);
            shop.Customer=Picture("ClienteDaLoja_"+i,null,shop.Street,Vector2.one*size*CityAmbientLife.PersonScale);
            CityPedestrianVisual.StyleForMap(shop.Customer);
            shop.Parcels=Picture("EncomendasDaLoja_"+i,theme.shopParcels,center+outward*size*.39f+tangent*size*.18f,Vector2.one*size*.17f);
            shop.Sign=Picture("PlacaDaLoja_"+i,theme.shopSign,center+outward*size*.43f-tangent*size*.22f,Vector2.one*size*.19f);
            shops.Add(shop);
        }
        var network=grid.Traffic?.Simulation?.Network;
        if(network!=null)
        {
            var locations=new List<(TrafficRoadNetwork.Node node,GridCell land,Vector2 dir)>();
            foreach(var node in network.Nodes)
            {
                if(node.IsIntersection||node.Neighbours.Count!=2)continue;
                bool straight=true;foreach(int id in node.Neighbours)if(network.Nodes[id].Row!=node.Row||network.Nodes[id].IsIntersection)straight=false;
                if(!straight)continue;
                var south=grid.GetCell(node.Row-1,node.Column);var north=grid.GetCell(node.Row+1,node.Column);
                if(Land(south))locations.Add((node,south,Vector2.right));
                else if(Land(north))locations.Add((node,north,Vector2.left));
            }
            locations.Sort((a,b)=>((a.land.HasResidentialAddress?1000:0)+a.node.Id%97).CompareTo((b.land.HasResidentialAddress?1000:0)+b.node.Id%97));
            foreach(var site in locations)
            {
                bool separated=true;foreach(var other in stops)if(Vector2.Distance(other.Position,site.node.Position)<size*4)separated=false;
                if(!separated)continue;
                var curb=TrafficRoadNetwork.RightLane(site.dir,1).normalized;
                var stop=new Stop{Road=grid.GetCell(site.node.Row,site.node.Column),Direction=site.dir,Position=site.node.Position+TrafficRoadNetwork.RightLane(site.dir,size),Id=stops.Count};
                stop.Queue=site.node.Position+curb*size*(site.land.HasResidentialAddress?.545f:.64f);
                stop.Sign=Picture("PontoDeOnibus_"+stop.Id,theme.busStopSign,site.node.Position+site.dir*size*.46f+curb*size*.59f,new Vector2(.12f,.28f)*size);
                if(!site.land.HasResidentialAddress)
                {
                    Vector2 bayCenter=site.node.Position+curb*size*.64f;
                    Vector2 baySize=new Vector2(.95f,.28f)*size;
                    stop.WaitingPavement=new Rect(bayCenter-baySize*.5f,baySize);
                    stop.Shelter=Picture("AbrigoDeOnibus_"+stop.Id,theme.busShelter,site.node.Position+curb*size*.72f,new Vector2(.52f,.12f)*size);
                    stop.Shelter.rectTransform.localRotation=Quaternion.Euler(0,0,curb.y<0?180:0);
                }
                stop.Passengers=new Image[3];
                for(int i=0;i<3;i++)
                {
                    stop.People[i]=new CityBusPassenger(stop.Queue+site.dir*size*(i==0?0:i==1?.30f:-.30f));
                    stop.Passengers[i]=Picture("Passageiro_"+stop.Id+"_"+i,null,stop.People[i].Position,Vector2.one*size*CityAmbientLife.PersonScale);
                    CityPedestrianVisual.StyleForMap(stop.Passengers[i]);
                }
                stops.Add(stop);if(stops.Count>=3)break;
            }
        }
        RegisterStops();life?.MarkDirty();grid.KeepDeliveryVisible();
    }
    public void CollectWaitingPavements(List<Rect> result)
    {
        foreach(var stop in stops)if(stop.WaitingPavement.HasValue)result.Add(stop.WaitingPavement.Value);
    }
    public void CollectFootObstacles(List<Rect> result)
    {
        float size=grid!=null?grid.cellSize:1;
        void Add(Image image,Vector2 dimensions){if(image==null)return;Vector2 p=image.rectTransform.anchoredPosition;result.Add(new Rect(p-dimensions*size*.5f,dimensions*size));}
        foreach(var shop in shops){Add(shop.Sign,new Vector2(.045f,.045f));Add(shop.Parcels,new Vector2(.11f,.10f));}
        foreach(var stop in stops)
        {
            Add(stop.Sign,new Vector2(.035f,.035f));Add(stop.Shelter,new Vector2(.44f,.10f));
            // People are dynamic obstacles at their logical feet, never permanent queue footprints.
        }
    }
    public bool PersonOccupies(Vector2 position,float radius)
    {
        if(!isActiveAndEnabled)return false;
        foreach(var shop in shops)if(shop.Visibility>.15f&&Vector2.Distance(position,shop.Position)<radius)return true;
        foreach(var stop in stops)for(int i=0;i<stop.Passengers.Length;i++)if(stop.People[i].Occupies&&Vector2.Distance(position,stop.People[i].Position)<radius)return true;
        return false;
    }
    public void CollectPeople(List<Vector2> positions)
    {
        if(!isActiveAndEnabled)return;
        foreach(var shop in shops)if(shop.Visibility>.15f)positions.Add(shop.Position);
        foreach(var stop in stops)for(int i=0;i<stop.Passengers.Length;i++)if(stop.People[i].Occupies)positions.Add(stop.People[i].Position);
    }
    void UpdateShop(Shop shop,float dt,float size)
    {
        Vector2 target=shop.State==1?shop.Door:shop.State==3||shop.State==6?shop.Street:shop.State==4?shop.Away:shop.Position;
        Vector2 before=shop.Position;
        if(shop.State==0||shop.State==2||shop.State==5)
        {
            shop.Timer-=dt;
            if(shop.Timer<=0){if(shop.State==0){if((life!=null&&life.PedestrianOccupies(shop.Away,size*.10f))||PersonOccupies(shop.Away,size*.10f))shop.Timer=.25f;else shop.State=6;}else if(shop.State==2)shop.State=3;else{shop.State=0;shop.Timer=1.5f;shop.Position=shop.Away;}}
        }
        else
        {
            Vector2 candidate=Vector2.MoveTowards(shop.Position,target,size*.18f*dt);
            bool blocked=life!=null&&life.PedestrianOccupies(candidate,size*.09f);
            if(!blocked)foreach(var other in shops)if(other!=shop&&other.Visibility>.15f&&Vector2.Distance(candidate,other.Position)<size*.09f){blocked=true;break;}
            if(!blocked)foreach(var stop in stops)for(int i=0;i<stop.Passengers.Length;i++)if(stop.People[i].Occupies&&Vector2.Distance(candidate,stop.People[i].Position)<size*.09f)blocked=true;
            if(!blocked)shop.Position=candidate;
            if(Vector2.Distance(shop.Position,target)<size*.003f)
            {
                shop.Position=target;
                if(shop.State==1){shop.State=2;shop.Timer=6;CompletedShopVisits++;}
                else if(shop.State==3)shop.State=4;
                else if(shop.State==4){shop.State=5;shop.Timer=4;}
                else if(shop.State==6)shop.State=1;
            }
        }
        float fadeDistance=size*.18f*Mathf.Max(.01f,shop.Transition);
        float alpha=shop.State==0||shop.State==2||shop.State==5?0:shop.State==1||shop.State==3?Mathf.InverseLerp(0,fadeDistance,Vector2.Distance(shop.Position,shop.Door)):Mathf.InverseLerp(0,size*.08f,Vector2.Distance(shop.Position,shop.Away));
        shop.Visibility=alpha;
        bool walking=(shop.Position-before).sqrMagnitude>.000001f;
        if(walking)shop.Heading=shop.Position-before;
        shop.Walking=walking;
    }
    void RegisterStops()
    {
        var sim=grid.Traffic?.Simulation;if(sim?.Network==null){dirty=true;buildFrame=Time.frameCount+2;return;}
        registered.Clear();foreach(var stop in stops)if(sim.Network.TryGetNode(stop.Road.row,stop.Road.column,out var node))registered.Add(new TrafficSimulation.BusStop(stop.Id,node.Id,stop.Position,stop.Direction));
        sim.SetBusStops(registered);
    }
    bool Visible(Vector2 point)=>life!=null&&life.IsVisible(point);
    void Person(Image image,Vector2 position,Vector2 direction,int style,bool walking,float alpha,bool waiting=false,float animationClock=0)
    {
        image.rectTransform.anchoredPosition=position;
        CityPedestrianVisual.Apply(image,style,direction,walking,waiting,animationClock);
        image.enabled=image.sprite!=null;image.color=new Color(1,1,1,alpha);
        image.gameObject.SetActive(alpha>.01f);if(alpha>.01f)VisiblePeople++;
    }
    bool PassengerBlocked(Stop stop,int index,Vector2 candidate,float size)
    {
        if(life!=null&&life.PedestrianOccupies(candidate,size*.075f))return true;
        foreach(var shop in shops)if(shop.Visibility>.15f&&Vector2.Distance(candidate,shop.Position)<size*.075f)return true;
        foreach(var other in stops)for(int i=0;i<other.People.Length;i++)
            if((other!=stop||i!=index)&&other.People[i].Occupies&&Vector2.Distance(candidate,other.People[i].Position)<size*.075f)return true;
        return false;
    }
    void UpdateStop(Stop stop,TrafficSimulation sim,float dt,float size)
    {
        if(stop.Bus!=null&&(sim==null||!stop.Bus.Active||stop.Bus.TripSerial!=stop.BusTrip||stop.Bus.BusStopId!=stop.Id||stop.Bus.BusDwellRemaining<=0))
        {foreach(var person in stop.People)person.Cancel();stop.Bus=null;stop.Closing=false;}
        bool returning=false;foreach(var person in stop.People)if(person.State==CityPassengerState.ReturningToQueue)returning=true;
        if(stop.Bus==null&&!returning&&sim!=null)foreach(var car in sim.Agents)
            if(car.Active&&car.BusStopId==stop.Id&&car.BusDwellRemaining>0)
            {stop.Bus=car;stop.BusTrip=car.TripSerial;stop.ServiceTime=0;stop.Closing=false;break;}
        if(stop.Bus!=null)
        {
            stop.ServiceTime+=dt;
            if(stop.ServiceTime>=20||stop.Bus.BusPassengers>=TrafficSimulation.BusPassengerCapacity)
            {stop.Closing=true;foreach(var person in stop.People)person.Cancel();}
            bool occupied=false;foreach(var person in stop.People)if(person.State==CityPassengerState.MovingToBus||person.State==CityPassengerState.Boarding||person.State==CityPassengerState.ReturningToQueue)occupied=true;
            if(!occupied&&!stop.Closing)
                foreach(var person in stop.People)if(person.Begin(sim.BusDoor(stop.Bus),TrafficRoadNetwork.RightLane(stop.Bus.Heading,1).normalized))break;
            if(!stop.Closing)
            {
                bool pending=false;foreach(var person in stop.People)if(person.State!=CityPassengerState.OnBoard)pending=true;
                if(pending)sim.HoldBusForBoarding(stop.Bus);
            }
        }
        for(int i=0;i<stop.People.Length;i++)
        {
            var person=stop.People[i];var priorState=person.State;
            stop.Visuals[i]??=new CityPedestrianMotion();if(!stop.Visuals[i].Initialized)stop.Visuals[i].Reset(person.Position,person.Heading);
            if(stop.Bus==null&&!PassengerBlocked(stop,i,person.Queue,size))person.Replenish(clock);
            if(priorState==CityPassengerState.OnBoard&&person.State!=CityPassengerState.OnBoard)stop.Visuals[i].Reset(person.Position,person.Heading);
            var candidate=person.NextPosition(dt,size*Mathf.Max(.1f,boardingWalkSpeed));
            bool blocked=PassengerBlocked(stop,i,candidate,size);
            person.Advance(dt,size*Mathf.Max(.1f,boardingWalkSpeed),boardingTransitionSeconds,blocked,size*.003f);
            if(person.Ready(boardingTransitionSeconds))
            {
                if(stop.Bus!=null&&!stop.Closing&&sim.BoardPassenger(stop.Bus)){person.Commit(clock+7+i);BoardedPassengers++;}
                else person.Cancel();
            }
            stop.Visuals[i].Observe(person.Position,person.Heading,dt,size,!person.Walking);
        }
    }
    public void Simulate(float dt)
    {
        if(!isActiveAndEnabled||root==null||TrainingSession.Active||mapIdentity!=grid.GetCell(0,0))return;
        clock+=dt;float size=grid.cellSize;
        foreach(var shop in shops){UpdateShop(shop,dt,size);shop.Visual.Observe(shop.Position,shop.Heading,dt,size,!shop.Walking);}
        var sim=grid.Traffic?.Simulation;foreach(var stop in stops)UpdateStop(stop,sim,dt,size);
    }
    void LateUpdate()
    {
        using(Marker.Auto())
        {
            if(!grid.HasMap)return;
            if(dirty){if(Time.frameCount<buildFrame)return;Build();}
            if(root==null||TrainingSession.Active)return;
            bool reduced=GamePreferences.ReducedEffects;VisiblePeople=0;float blend=grid.Traffic!=null?grid.Traffic.PresentationBlend:1;
            foreach(var shop in shops)
            {
                bool visible=Visible(shop.Street);shop.Parcels.gameObject.SetActive(visible);shop.Sign.gameObject.SetActive(visible);
                if(visible&&!reduced)Person(shop.Customer,shop.Visual.RenderPosition(blend),shop.Visual.Direction,shop.Style,shop.Visual.Walking,shop.Visibility,!shop.Visual.Walking,shop.Visual.AnimationClock(blend));
                else shop.Customer.gameObject.SetActive(false);
            }
            foreach(var stop in stops)
            {
                bool visible=Visible(stop.Position);stop.Sign.gameObject.SetActive(visible);if(stop.Shelter!=null)stop.Shelter.gameObject.SetActive(visible);
                for(int i=0;i<stop.Passengers.Length;i++)
                {
                    var person=stop.People[i];var image=stop.Passengers[i];
                    if(!visible||reduced){image.gameObject.SetActive(false);continue;}
                    var visual=stop.Visuals[i];if(visual==null)continue;
                    Vector2 facing=person.State==CityPassengerState.WaitingInQueue?Vector2.up:visual.Direction;
                    Person(image,visual.RenderPosition(blend),facing,(i+stop.Id)%CityPedestrianVisual.StyleCount,visual.Walking,person.Alpha,!visual.Walking,visual.AnimationClock(blend));
                }
            }
        }
    }
#if UNITY_EDITOR
    void OnDrawGizmosSelected()
    {
        if(!showGizmos||grid==null||grid.gridParent==null)return;
        foreach(var shop in shops){Gizmos.color=Color.cyan;Gizmos.DrawLine(grid.gridParent.TransformPoint(shop.Street),grid.gridParent.TransformPoint(shop.Door));}
        foreach(var stop in stops)
        {
            Gizmos.color=Color.yellow;foreach(var person in stop.People)Gizmos.DrawWireSphere(grid.gridParent.TransformPoint(person.Position),grid.cellSize*.032f*grid.gridParent.lossyScale.x);
            var sim=grid.Traffic?.Simulation;if(sim==null)continue;
            foreach(var bus in sim.Agents)if(bus.Active&&bus.BusStopId==stop.Id&&bus.BusDwellRemaining>0)Gizmos.DrawWireSphere(grid.gridParent.TransformPoint(sim.BusDoor(bus)),grid.cellSize*.035f*grid.gridParent.lossyScale.x);
        }
    }
#endif
}

