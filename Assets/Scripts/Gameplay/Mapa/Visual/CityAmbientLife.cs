using System.Collections.Generic;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(GridManager)),DisallowMultipleComponent]
public sealed class CityAmbientLife : MonoBehaviour
{
    public static float PersonScale => CityPedestrianVisual.HasModernCitizens ? .18f
        : CityPedestrianVisual.HasTinyNeighbours ? .19f : .24f;
    [Range(.10f,.20f)] public float personalSpace=.14f;
    static readonly ProfilerMarker Marker=new ProfilerMarker("UrbanLink.AmbientLife");
    sealed class Walker
    {
        public Image Image;public Vector2 Position,Heading=Vector2.down;public int Id,Style,Node,Index=1,RecoveryAttempts;
        public float Speed,Wait,Blocked;public bool Crossing;
        public readonly CityPedestrianMotion Visual=new CityPedestrianMotion();
        public bool Recovering;public float RecoveryAt;
        public int PassingStage;public Vector2 PassingSide,PassingEnd;public float PassingTime;
        public PedestrianNetwork.Edge Edge;public readonly List<int> Route=new List<int>();
    }
    GridManager grid;RectTransform root;PedestrianNetworkView debugView;CityPeopleLayer peopleLayer;
    readonly List<Walker> walkers=new List<Walker>();readonly List<Rect> obstacles=new List<Rect>();
    readonly List<Vector2> diagnosticFeet=new List<Vector2>(48);
    CityNatureMotion[] nature=System.Array.Empty<CityNatureMotion>();
    CityBuildingLife[] buildings=System.Array.Empty<CityBuildingLife>();
    Canvas mapCanvas;
    readonly Vector3[] corners=new Vector3[4];Rect visible;bool dirty=true;int rebuildFrame;float clock,viewportAt;
    System.Random random;GridCell identity;
    public PedestrianNetwork Network {get;private set;}
    public int PedestrianCount=>walkers.Count;
    public int VisiblePedestrians {get;private set;}
    public int VisibleNature {get;private set;}
    public int NatureInView {get;private set;}
    public int CrossingsCompleted {get;private set;}
    public int ActiveCrossings {get{int count=0;foreach(var w in walkers)if(w.Crossing)count++;return count;}}
    public int WaitingAtCrosswalk {get;private set;}
    public int InvalidFootPositions {get{int count=0;if(Network!=null)foreach(var w in walkers)if(!w.Crossing&&!Network.Walkable(w.Position))count++;return count;}}
    public float MinimumSeparation {get{diagnosticFeet.Clear();foreach(var w in walkers)diagnosticFeet.Add(w.Position);GetComponent<CityActivities>()?.CollectPeople(diagnosticFeet);float result=float.PositiveInfinity;for(int i=0;i<diagnosticFeet.Count;i++)for(int j=i+1;j<diagnosticFeet.Count;j++)result=Mathf.Min(result,Vector2.Distance(diagnosticFeet[i],diagnosticFeet[j]));return result;}}
    public bool PedestrianOccupies(Vector2 point,float radius){if(!isActiveAndEnabled)return false;foreach(var w in walkers)if(Vector2.Distance(point,w.Position)<radius)return true;return false;}
    public int RecoveringPedestrians {get{int count=0;foreach(var w in walkers)if(w.Recovering)count++;return count;}}
    public float SimulatedSeconds=>clock;
    public bool IsVisible(Vector2 p)=>visible.Contains(p);
    public void KeepAbovePaint(){if(root!=null)root.SetAsLastSibling();}
    void OnEnable(){grid=GetComponent<GridManager>();grid.RoadLayoutChanged+=MarkDirty;MarkDirty();}
    void OnDisable(){if(grid!=null)grid.RoadLayoutChanged-=MarkDirty;if(root!=null)root.gameObject.SetActive(false);foreach(var w in walkers)if(w.Image!=null)w.Image.gameObject.SetActive(false);foreach(var n in nature)if(n!=null)n.ResetVisual();}
    void ClearPeople(){foreach(var w in walkers)if(w.Image!=null){if(peopleLayer!=null)peopleLayer.Remove(w.Image);else Destroy(w.Image.gameObject);}}
    void OnDestroy(){ClearPeople();}
    public void MarkDirty(){dirty=true;rebuildFrame=Time.frameCount+4;if(root!=null&&identity!=grid.GetCell(0,0)){root.gameObject.SetActive(false);debugView?.HideForMapReset();}}
    bool Land(int r,int c)
    {
        var cell=grid.GetCell(r,c);if(cell==null||Road(r,c))return false;
        var owner=cell.ServiceOwner??(cell.IsDistributionCenter()||cell.IsWorkshop()||cell.IsFuelStation()?cell:null);
        // O passeio pode contornar o lote de serviço, mas não corta o portão de veículos.
        if(owner!=null&&owner.ServiceEntrance!=null&&Mathf.Abs(owner.ServiceEntrance.row-r)+Mathf.Abs(owner.ServiceEntrance.column-c)==1)return false;
        return cell.baseCellType==GridCell.CellType.Empty||cell.baseCellType==GridCell.CellType.ServiceGround||owner!=null;
    }
    bool Road(int r,int c){var cell=grid.GetCell(r,c);return cell!=null&&(TrafficRoadNetwork.IsNpcRoad(cell.baseCellType)||cell.IsBlocked());}
    void Rebuild()
    {
        bool sameMap=identity==grid.GetCell(0,0);
        if(sameMap)foreach(var walker in walkers)if(walker.Crossing)return;
        dirty=false;identity=grid.GetCell(0,0);
        obstacles.Clear();GetComponent<CityActivities>()?.CollectFootObstacles(obstacles);
        var traffic=grid.Traffic?.Simulation?.Network??TrafficRoadNetwork.Build(grid.rows,grid.columns,grid.cellSize,(r,c)=>grid.GetCell(r,c).baseCellType);
        Network=PedestrianNetwork.Build(grid.rows,grid.columns,grid.cellSize,Land,Road,traffic,obstacles);
        debugView=GetComponent<PedestrianNetworkView>()??gameObject.AddComponent<PedestrianNetworkView>();debugView.Configure(grid,Network,traffic);
        if(!sameMap||root==null)
        {
            ClearPeople();if(root!=null)Destroy(root.gameObject);walkers.Clear();CrossingsCompleted=0;
            peopleLayer=GetComponent<CityPeopleLayer>()??gameObject.AddComponent<CityPeopleLayer>();
            var obj=new GameObject("VidaDaCidade",typeof(RectTransform));obj.layer=grid.gridParent.gameObject.layer;root=obj.GetComponent<RectTransform>();root.SetParent(grid.gridParent,false);root.anchorMin=root.anchorMax=root.pivot=Vector2.one*.5f;
            random=new System.Random(3109+grid.FaseAtual*131);
            int count=CityPedestrianVisual.Available?Mathf.Clamp((grid.rows+grid.columns)/2,10,28):0;
            for(int i=0;i<count;i++)
            {
                int spawn=-1;
                for(int attempt=0;attempt<100&&Network.Nodes.Count>0;attempt++)
                {
                    var candidate=Network.Nodes[random.Next(Network.Nodes.Count)];if(candidate.Edges.Count==0||!Network.Walkable(candidate.Position))continue;
                    bool connected=false;foreach(var e in candidate.Edges)if(!e.Blocked&&Network.Nodes[e.Other(candidate.Id)].Component==candidate.Component){connected=true;break;}if(!connected)continue;
                    bool clear=true;foreach(var other in walkers)if(Vector2.Distance(candidate.Position,other.Position)<grid.cellSize*.3f)clear=false;
                    if(clear){spawn=candidate.Id;break;}
                }
                if(spawn<0)continue;
                var person=new GameObject("Pedestre_"+(i+1),typeof(RectTransform),typeof(CanvasRenderer),typeof(Image));person.layer=obj.layer;
                var image=person.GetComponent<Image>();image.rectTransform.SetParent(root,false);image.raycastTarget=false;image.preserveAspect=true;
                image.rectTransform.anchorMin=image.rectTransform.anchorMax=Vector2.one*.5f;image.rectTransform.pivot=new Vector2(.5f,.18f);image.rectTransform.sizeDelta=Vector2.one*grid.cellSize*PersonScale;
                peopleLayer.Register(image);
                CityPedestrianVisual.StyleForMap(image);
                var walker=new Walker{Id=i,Image=image,Position=Network.Nodes[spawn].Position,Node=spawn,Style=i%CityPedestrianVisual.StyleCount,Speed=grid.cellSize*(.23f+i%4*.012f)};walker.Visual.Reset(walker.Position,walker.Heading);walkers.Add(walker);Plan(walker);
            }
        }
        else foreach(var walker in walkers)
        {
            walker.Route.Clear();walker.Crossing=false;walker.Edge=null;walker.RecoveryAttempts=0;
            walker.Node=-1;walker.RecoveryAt=clock;Recover(walker);
        }
        nature=grid.gridParent.GetComponentsInChildren<CityNatureMotion>(true);buildings=grid.gridParent.GetComponentsInChildren<CityBuildingLife>(true);mapCanvas=grid.gridParent.GetComponentInParent<Canvas>();viewportAt=0;grid.KeepDeliveryVisible();
    }
    bool Plan(Walker w,bool crossings=true)
    {
        if(w.Node<0||w.Node>=Network.Nodes.Count||Network.Nodes.Count==0){if(clock>=w.RecoveryAt)Recover(w);return false;}
        for(int i=0;i<24;i++)
        {
            int target=random.Next(Network.Nodes.Count);if(Vector2.Distance(w.Position,Network.Nodes[target].Position)<grid.cellSize*1.5f||!Network.Walkable(Network.Nodes[target].Position))continue;
            if(Network.FindPath(w.Node,target,w.Route,crossings)){w.Index=1;w.Edge=null;w.Blocked=0;return true;}
        }
        // Um pequeno trecho periférico pode não ter um destino a 1,5 células.
        // Ainda assim, só escolhe um vizinho realmente conectado e caminhável.
        foreach(var edge in Network.Nodes[w.Node].Edges)
        {
            if(edge.Blocked||!crossings&&edge.Intersection>=0)continue;
            if(Network.FindPath(w.Node,edge.Other(w.Node),w.Route,crossings)){w.Index=1;w.Edge=null;w.Blocked=0;return true;}
        }
        w.Route.Clear();w.Wait=1;return false;
    }
    bool Occupied(Vector2 point,Walker self,float distance)
    {
        foreach(var other in walkers)if(other!=self)
        {
            if(Vector2.Distance(point,other.Position)<distance)return true;
            if(other.Crossing&&other.Index<other.Route.Count&&Vector2.Distance(point,Network.Nodes[other.Route[other.Index]].Position)<grid.cellSize*.12f)return true;
        }
        return GetComponent<CityActivities>()?.PersonOccupies(point,distance)??false;
    }
    void Recover(Walker w)
    {
        w.Route.Clear();w.Blocked=0;w.PassingStage=0;w.PassingTime=0;
        float best=grid.cellSize*Mathf.Min(2,.6f+w.RecoveryAttempts*.2f);int found=-1;
        foreach(var node in Network.Nodes)
        {
            float distance=Vector2.Distance(w.Position,node.Position);
            if(distance<best&&node.Component>=0&&Network.Walkable(node.Position)&&!Occupied(node.Position,w,grid.cellSize*.075f)&&Network.WalkableSegment(w.Position,node.Position)){best=distance;found=node.Id;}
        }
        w.Node=found;w.Index=0;w.Wait=0;
        if(found>=0){w.Route.Add(found);w.Recovering=false;w.RecoveryAttempts=0;}
        else{w.Recovering=true;w.RecoveryAttempts=Mathf.Min(8,w.RecoveryAttempts+1);w.RecoveryAt=clock+Mathf.Min(8,.5f*Mathf.Pow(2,w.RecoveryAttempts-1))+w.Id*.03f;}
    }
    bool BeginPassing(Walker w,Vector2 target)
    {
        if(w.Index==0)return false;
        Vector2 start=Network.Nodes[w.Route[w.Index-1]].Position;
        Vector2 forward=(target-start).normalized;
        if(forward.sqrMagnitude<.5f)return false;
        Walker blocker=null;float nearest=grid.cellSize*.32f;
        foreach(var other in walkers)
        {
            if(other==w||other.Crossing)continue;
            Vector2 delta=other.Position-w.Position;float ahead=Vector2.Dot(delta,forward);
            if(ahead<=0||ahead>=nearest||Mathf.Abs(Vector2.Dot(delta,new Vector2(forward.y,-forward.x)))>grid.cellSize*.10f)continue;
            // A slower person moving in the same direction is followed, not overtaken.
            if(Vector2.Dot(other.Heading,forward)>.25f&&other.Wait<=0&&!other.Recovering)continue;
            blocker=other;nearest=ahead;
        }
        if(blocker==null)return false;
        Vector2 side=new Vector2(forward.y,-forward.x);
        Vector2 line=start+forward*Vector2.Dot(w.Position-start,forward);
        // Opposite headings choose opposite sides. Complete the manoeuvre before
        // steering back to the route; tiny per-tick sidesteps caused oscillation.
        Vector2 lateral=line+side*(grid.cellSize*.048f);
        float length=Vector2.Distance(start,target);
        float along=Mathf.Min(length,Vector2.Dot(blocker.Position-start,forward)+grid.cellSize*.20f);
        Vector2 end=start+forward*along+side*(grid.cellSize*.048f);
        if(!Network.WalkableSegment(w.Position,lateral)||!Network.WalkableSegment(lateral,end)||Occupied(lateral,w,grid.cellSize*.075f))return false;
        w.PassingSide=lateral;w.PassingEnd=end;w.PassingStage=1;w.PassingTime=0;return true;
    }
    bool MovePassing(Walker w,float dt)
    {
        w.PassingTime+=dt;
        Vector2 target=w.PassingStage==1?w.PassingSide:w.PassingEnd;
        Vector2 candidate=Vector2.MoveTowards(w.Position,target,w.Speed*dt*.8f);
        if(!Network.WalkableSegment(w.Position,candidate)||Occupied(candidate,w,grid.cellSize*.075f))
        {
            w.Blocked+=dt;
            if(w.PassingTime>5){Recover(w);w.Wait=.3f;}
            return true;
        }
        Vector2 movement=candidate-w.Position;
        if(movement.sqrMagnitude>.000001f){w.Heading=movement.normalized;w.Position=candidate;}
        w.Blocked=0;
        if(Vector2.Distance(candidate,target)<grid.cellSize*.002f)
        {
            if(w.PassingStage==1)w.PassingStage=2;
            else{w.PassingStage=0;w.PassingTime=0;}
        }
        return true;
    }
    void Move(Walker w,float dt)
    {
        if(w.Wait>0){w.Wait-=dt;return;}
        if(w.Recovering){if(clock>=w.RecoveryAt)Recover(w);return;}
        if(w.PassingStage>0){MovePassing(w,dt);return;}
        if(w.Index>=w.Route.Count){Plan(w);return;}
        int next=w.Route[w.Index];if(next<0||next>=Network.Nodes.Count){Recover(w);return;}
        Vector2 target=Network.Nodes[next].Position;var edge=w.Index>0?Network.Link(w.Route[w.Index-1],next):null;
        var sim=grid.Traffic?.Simulation;
        bool crossing=edge!=null&&edge.Intersection>=0;
        int intersection=edge!=null?edge.Intersection:-1;
        if(crossing&&sim!=null)
            intersection=sim.Network.TryGetNode(edge.Row,edge.Column,out var currentJunction)?currentJunction.Id:-1;
        if(w.Index>0&&edge==null){Recover(w);w.Wait=.5f;return;}
        if(edge!=null&&edge.Blocked&&!w.Crossing){Recover(w);w.Wait=.5f;return;}
        if(crossing&&!w.Crossing)
        {
            Vector2 direction=(target-w.Position).normalized;
            bool pedestrianAhead=false;
            foreach(var other in walkers)
                if(other!=w&&other.Crossing&&other.Edge.Crossing==edge.Crossing&&(Vector2.Dot(direction,other.Heading)<0||Vector2.Distance(w.Position,other.Position)<grid.cellSize*.13f))
                {pedestrianAhead=true;break;}
            if(pedestrianAhead||sim==null||Occupied(target,w,grid.cellSize*.10f)||!sim.TryReservePedestrianCrossing(intersection,edge.Crossing,direction,edge.Length/w.Speed,w.Position,target,trackOccupancy:true))
            {w.Blocked+=dt;WaitingAtCrosswalk++;if(w.Blocked>12){Plan(w,false);w.Wait=.4f;}return;}
            w.Crossing=true;w.Edge=edge;w.Blocked=0;
        }
        float distance=Vector2.Distance(w.Position,target);float speed=w.Speed;
        if(!w.Crossing&&distance<grid.cellSize*.05f&&w.Index+1<w.Route.Count)
        {
            var following=Network.Link(next,w.Route[w.Index+1]);Vector2 followingPoint=Network.Nodes[w.Route[w.Index+1]].Position;
            if(following!=null&&!following.Blocked&&following.Intersection<0&&Network.WalkableSegment(w.Position,followingPoint))
            {w.Node=next;w.Index++;next=w.Route[w.Index];target=followingPoint;distance=Vector2.Distance(w.Position,target);}
        }
        if(!w.Crossing&&w.Index==w.Route.Count-1)speed*=Mathf.Lerp(.35f,1,Mathf.Clamp01(distance/(grid.cellSize*.12f)));
        Vector2 candidate=Vector2.MoveTowards(w.Position,target,speed*dt);
        if(!w.Crossing)
        {
            if(!crossing&&BeginPassing(w,target)){MovePassing(w,dt);return;}
            // Comfort is softer than the physical radius, so narrow paths stay usable.
            float nearest=grid.cellSize*personalSpace;
            Vector2 forward=(target-w.Position).normalized;
            foreach(var other in walkers)if(other!=w&&Vector2.Dot(other.Position-w.Position,forward)>0)nearest=Mathf.Min(nearest,Vector2.Distance(w.Position,other.Position));
            speed*=Mathf.Lerp(.5f,1,Mathf.InverseLerp(grid.cellSize*.075f,grid.cellSize*personalSpace,nearest));
            candidate=Vector2.MoveTowards(w.Position,target,speed*dt);
            bool blocked=Occupied(candidate,w,grid.cellSize*.09f);
            if(blocked)
            {
                    w.Blocked+=dt;
                    // Stable spawn order gives one person priority; only the other yields.
                    bool yield=false;foreach(var other in walkers)if(other.Id<w.Id&&Vector2.Distance(w.Position,other.Position)<grid.cellSize*.3f){yield=true;break;}
                    if(w.Blocked>(yield?1.5f:4)&&w.Index>0){Recover(w);w.Wait=yield?.4f:.15f;}
                    return;
            }
            if(!Network.Walkable(candidate)||!Network.SafeSegment(w.Position,candidate)){Recover(w);w.Wait=.5f;return;}
        }
        if(w.Crossing&&sim!=null&&!sim.CanEnterPedestrianRoadway(intersection,w.Edge.Crossing,w.Position,candidate))
            candidate=w.Position;
        var movement=candidate-w.Position;if(movement.sqrMagnitude>.000001f){w.Heading=movement.normalized;w.Position=candidate;}
        if(w.Crossing&&sim!=null)sim.MaintainPedestrianCrossing(intersection,w.Edge.Crossing,w.Position);
        if(Vector2.Distance(w.Position,target)<grid.cellSize*.006f)
        {
            w.Position=target;w.Node=next;w.Index++;w.Blocked=0;
            if(w.Crossing){w.Crossing=false;w.Edge=null;CrossingsCompleted++;}
            if(w.Index>=w.Route.Count)w.Wait=.5f+(float)random.NextDouble();
        }
    }
    void UpdateViewport()
    {
        if(grid.mapArea==null){visible=new Rect(-100000,-100000,200000,200000);return;}
        grid.mapArea.GetWorldCorners(corners);Vector2 min=grid.gridParent.InverseTransformPoint(corners[0]),max=min;
        for(int i=1;i<4;i++){Vector2 p=grid.gridParent.InverseTransformPoint(corners[i]);min=Vector2.Min(min,p);max=Vector2.Max(max,p);}
        visible=Rect.MinMaxRect(min.x-grid.cellSize*.6f,min.y-grid.cellSize*.6f,max.x+grid.cellSize*.6f,max.y+grid.cellSize*.6f);
    }
    public void Simulate(float dt)
    {
        if(!isActiveAndEnabled||root==null||Network==null||identity!=grid.GetCell(0,0))return;
        clock+=dt;foreach(var walker in walkers){if(!walker.Visual.Initialized)walker.Visual.Reset(walker.Position,walker.Heading);Move(walker,dt);walker.Visual.Observe(walker.Position,walker.Heading,dt,grid.cellSize,walker.Wait>0||walker.Blocked>0||walker.Recovering);}
    }
    void LateUpdate()
    {
        using(Marker.Auto())
        {
            if(!grid.HasMap)return;if(dirty){if(Time.frameCount<rebuildFrame)return;Rebuild();}if(root==null)return;
            bool reduced=GamePreferences.ReducedEffects||TrainingSession.Active;
            if(Time.unscaledTime>=viewportAt){UpdateViewport();viewportAt=Time.unscaledTime+.15f;}
            VisiblePedestrians=VisibleNature=NatureInView=WaitingAtCrosswalk=0;root.gameObject.SetActive(!reduced);
            foreach(var w in walkers)
            {
                bool onScreen=!reduced&&visible.Contains(w.Position);w.Image.gameObject.SetActive(onScreen);if(!onScreen)continue;
                float blend=grid.Traffic!=null?grid.Traffic.PresentationBlend:1;
                Vector2 drawn=w.Visual.Initialized?w.Visual.RenderPosition(blend):w.Position;
                VisiblePedestrians++;w.Image.rectTransform.anchoredPosition=drawn;
                CityPedestrianVisual.Apply(w.Image,w.Style,w.Visual.Direction,w.Visual.Walking,w.Blocked>0,w.Visual.AnimationClock(blend));
            }
            foreach(var item in nature){if(item==null||!item.gameObject.activeInHierarchy)continue;Vector2 local=grid.gridParent.InverseTransformPoint(item.transform.position);bool onScreen=visible.Contains(local);if(onScreen)NatureInView++;if(reduced){item.ResetVisual();continue;}if(onScreen){item.Tick(clock,false);VisibleNature++;}}
            var detailCamera=mapCanvas!=null&&mapCanvas.renderMode!=RenderMode.ScreenSpaceOverlay?mapCanvas.worldCamera:null;
            Vector2 screenStart=RectTransformUtility.WorldToScreenPoint(detailCamera,grid.gridParent.position);
            Vector2 screenEnd=RectTransformUtility.WorldToScreenPoint(detailCamera,grid.gridParent.TransformPoint(Vector3.right*grid.cellSize));
            bool details=!reduced&&Vector2.Distance(screenStart,screenEnd)>=44;
            foreach(var item in buildings)if(item!=null&&item.gameObject.activeInHierarchy)item.Tick(clock,details&&visible.Contains(grid.gridParent.InverseTransformPoint(item.transform.position)));
        }
    }
#if UNITY_EDITOR
    public void DrawRoutes(System.Func<Vector2,Vector3> world)
    {Gizmos.color=Color.magenta;foreach(var w in walkers){Vector2 p=w.Position;for(int i=w.Index;i<w.Route.Count;i++){var q=Network.Nodes[w.Route[i]].Position;Gizmos.DrawLine(world(p),world(q));p=q;}Gizmos.DrawWireSphere(world(w.Position),grid.cellSize*PedestrianNetwork.FootRadius*Mathf.Abs(grid.gridParent.lossyScale.x));}}
#endif
}

