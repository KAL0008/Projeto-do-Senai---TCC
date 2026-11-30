using System.Collections.Generic;
using UnityEngine;

public partial class GridManager
{
    RectTransform laneRoute;
    SpriteParts laneRouteSprites;
    List<GridCell> automaticGuidePath;
    List<RouteMotion> automaticGuideMotions;
    int automaticGuideIndex;
    float automaticGuideDistance;
    readonly List<GridCell> guidePath = new List<GridCell>();
    GridCell guideCell, guideStop;
    List<GridCell> guideAutomaticSource;
    OperationPlanRecord guideRecord;
    int guideIndex;
    float guideDistance;
    List<RouteMotion> manualGuideMotions;
    bool guidePainted, guideActiveOnly;

    void RefreshConfirmedRouteGuide()
    {
        var plan = LogisticsPlan;
        if (DrawingRoute || RecoveryActive || plan == null || !plan.HasConfirmedPlan)
        {
            if (guidePainted && !DrawingRoute && laneRoute != null) laneRoute.gameObject.SetActive(false);
            guidePainted = false;
            return;
        }

        var current = VehicleCell;
        var next = plan.NextConfirmedDelivery;
        bool activeOnly = plan.HasDeparted && (IsMoving() || routeInfoManager == null || !routeInfoManager.IsPlannerOpen);
        var records = plan.ActiveOperation.plans;
        var record = records[records.Count - 1];
        int index = automaticGuidePath == null ? 0 : automaticGuideIndex;
        bool sameGuide = guidePainted && guideRecord == record && guideCell == current && guideStop == next &&
            guideAutomaticSource == automaticGuidePath && guideIndex == index && guideActiveOnly == activeOnly;
        if (automaticGuidePath == null && !sameGuide)
            manualGuideMotions = plan.TryCopyGuidePath(guidePath) && guidePath.Count > 0
                ? BuildRouteMotions(current, guidePath) : null;

        float distance = 0f;
        if (activeOnly)
        {
            if (automaticGuidePath != null) distance = automaticGuideDistance;
            else if (manualGuideMotions != null) distance = manualGuideMotions[0].ProjectDistance(RecoveryVehiclePosition);
        }
        if (sameGuide && Mathf.Abs(guideDistance - distance) < .001f) return;

        guidePainted = true;
        guideRecord = record;
        guideCell = current;
        guideStop = next;
        guideAutomaticSource = automaticGuidePath;
        guideIndex = index;
        guideDistance = distance;
        guideActiveOnly = activeOnly;
        if (automaticGuidePath != null)
        {
            DrawRouteGuide(automaticGuideMotions, automaticGuidePath, current, index, activeOnly, distance);
        }
        else if (manualGuideMotions != null)
        {
            DrawRouteGuide(manualGuideMotions, guidePath, current, 0, activeOnly, distance);
        }
        else if (laneRoute != null)
        {
            laneRoute.gameObject.SetActive(false);
        }
    }

    void DrawRouteGuide(List<RouteMotion> motions, IList<GridCell> path, GridCell start, int from, bool activeOnly, float startDistance = 0f)
    {
        if (motions == null || path == null || from < 0 || from >= motions.Count)
        {
            if (laneRoute != null) laneRoute.gameObject.SetActive(false);
            guidePainted = false;
            return;
        }

        if (laneRoute == null)
        {
            laneRoute = new GameObject("RotaNasFaixas", typeof(RectTransform)).GetComponent<RectTransform>();
            laneRoute.gameObject.layer = gridParent.gameObject.layer;
            laneRoute.SetParent(gridParent, false);

        }

        bool operation = LogisticsPlan != null && LogisticsPlan.OperationActive;
        GridCell next = operation ? LogisticsPlan.NextConfirmedDelivery : null;
        int firstStop = path.Count - 1;
        int returnStart = path.Count;
        if (operation)
        {
            var seen = new HashSet<GridCell>();
            int lastStop = from - 1;
            bool foundNext = false;
            for (int i = from; i < path.Count; i++)
            {
                if (!deliveryDestinations.Contains(path[i]) || !ServesOnPath(start, path, i) || !seen.Add(path[i])) continue;
                lastStop = i;
                if (!foundNext && (next == null || path[i] == next))
                {
                    firstStop = i;
                    foundNext = true;
                }
            }
            if (path.Count > 0 && path[path.Count - 1] == distributionCenterCell && seen.Count == deliveryDestinations.Count)
                returnStart = lastStop + 1;
            if (activeOnly && next != null && (start == next || !foundNext)) firstStop = from - 1;
        }

        laneRoute.gameObject.SetActive(true);
        laneRouteSprites ??= new SpriteParts(laneRoute);
        laneRouteSprites.Begin();
        float width = cellSize * .024f;
        int end = activeOnly ? Mathf.Min(firstStop + 1, motions.Count) : motions.Count;
        var outline = new Color32(29, 39, 30, 255);
        var secondary = new Color32(177, 151, 211, 205);
        for (int pass = 0; pass < 2; pass++)
        {
            float dashDistance = 0f;
            for (int i = from; i < end; i++)
            {
                bool dashed = !activeOnly && i >= returnStart;
                Color color = dashed ? UrbanLinkPalette.SoftWhite : i > firstStop ? secondary : UrbanLinkPalette.Lime;
                DrawGuideMotion(motions[i], pass == 0 ? width * 1.8f : width,
                    pass == 0 ? outline : color, dashed, ref dashDistance, i == from ? startDistance : 0f);
            }
        }

        var arrow = UrbanVisualTheme.Current?.routeArrow;
        if (arrow != null)
            for (int i = from + (from % 2); i < end && (activeOnly || i < returnStart); i += 2)
            {
                var motion = motions[i];
                if (motion.Length < cellSize * .4f || (i == from && startDistance >= motion.Length * .55f)) continue;
                motion.Sample(motion.Length * .55f, out var at, out var heading);
                Vector2 size = Vector2.one * cellSize * .19f;
                laneRouteSprites.Put(arrow, new Rect(at - size * .5f, size), i <= firstStop ? UrbanLinkPalette.Lime : secondary,
                    Mathf.Atan2(heading.y, heading.x) * Mathf.Rad2Deg - 90f);
            }
        laneRouteSprites.End();
        KeepDeliveryVisible();
    }

    void DrawGuideMotion(RouteMotion motion, float width, Color color, bool dashed, ref float dashDistance, float skip)
    {
        float dash = cellSize * .21f;
        float period = cellSize * .34f;
        for (int i = 1; i < motion.Points.Count; i++)
        {
            Vector2 a = motion.Points[i - 1], b = motion.Points[i];
            float length = Vector2.Distance(a, b);
            if (length < .001f) continue;
            Vector2 heading = (b - a) / length;
            if (skip >= length) { skip -= length; continue; }
            a += heading * skip;
            length -= skip;
            skip = 0f;
            if (!dashed)
            {
                var overlap = heading * width * .25f;
                laneRouteSprites.Line(a - overlap, b + overlap, width, color);
                continue;
            }
            for (float at = 0f; at < length;)
            {
                float phase = Mathf.Repeat(dashDistance + at, period);
                bool ink = phase < dash;
                float step = Mathf.Min(length - at, Mathf.Max(.001f, (ink ? dash : period) - phase));
                if (ink) laneRouteSprites.Line(a + heading * at, a + heading * (at + step), width, color);
                at += step;
            }
            dashDistance = Mathf.Repeat(dashDistance + length, period);
        }
    }

    Vector2 deliveryHeading;
    float deliveryRouteProgress;
    public bool IsWaitingForTraffic {get;private set;}
    public bool IsWaitingForTurn {get;private set;}

    public void GetDeliveryTrafficPose(out Vector2 position,out Vector2 heading,out bool present)
    {
        position=RecoveryVehiclePosition;heading=deliveryHeading;present=false;
        if(!HasMap||vehicle==null||!vehicle.activeInHierarchy||RecoveryActive||heading.sqrMagnitude<.5f)return;
        int column=Mathf.RoundToInt(position.x/cellSize+(columns-1)*.5f);
        int row=Mathf.RoundToInt(position.y/cellSize+(rows-1)*.5f);
        var cell=GetCell(row,column);
        present=cell!=null&&cell.ServiceEntrance==null&&cell.IsWalkable();
    }
    TrafficDeliveryPath DeliveryTrafficPath(List<RouteMotion> motions)
    {
        var points=new List<Vector2>();
        foreach(var motion in motions)points.AddRange(motion.Points);
        return new TrafficDeliveryPath(points,Traffic!=null?Traffic.PrepareDeliveryNetwork():null);
    }
    sealed class RouteMotion
    {
        public readonly List<Vector2> Points = new List<Vector2>();
        public float Length { get; private set; }
        public float TurnStart=-1;
        public Vector2 TurnHeading;
        public bool TurnReserved;
        public bool Interrupted;
        public Vector2 TurnCenter,DepartureTurnCenter,DepartureTurnHeading;
        public float DepartureTurnLength;
        public float ProjectDistance(Vector2 position)
        {
            float bestError = float.PositiveInfinity, bestDistance = 0f, distance = 0f;
            for (int i = 1; i < Points.Count; i++)
            {
                Vector2 start = Points[i - 1], segment = Points[i] - start;
                float squaredLength = segment.sqrMagnitude;
                if (squaredLength < .000001f) continue;
                float fraction = Mathf.Clamp01(Vector2.Dot(position - start, segment) / squaredLength);
                float error = (position - (start + segment * fraction)).sqrMagnitude;
                float length = Mathf.Sqrt(squaredLength);
                if (error < bestError)
                {
                    bestError = error;
                    bestDistance = distance + length * fraction;
                }
                distance += length;
            }
            return bestDistance;
        }

        public float SpeedLimit(float distance,float baseSpeed,float cell)
        {
            float speed=baseSpeed;
            if(TurnStart>=0)
            {
                float turnSpeed=Mathf.Min(baseSpeed,(Length-TurnStart)/1.05f);
                speed=Mathf.Min(speed,Mathf.Sqrt(turnSpeed*turnSpeed+6f*cell*Mathf.Max(0,TurnStart-distance)));
                if(distance>=TurnStart)speed=Mathf.Min(speed,Mathf.Sqrt(3f*cell*Mathf.Max(0,Length-distance)));
            }
            if(DepartureTurnLength>0&&distance<DepartureTurnLength)
                speed=Mathf.Min(speed,DepartureTurnLength/1.05f);
            return Mathf.Max(cell*.025f,speed);
        }
        public float TravelSeconds(float baseSpeed,float cell)
        {
            if(TurnStart<0&&DepartureTurnLength<=0)return Length/baseSpeed;
            float seconds=0,step=Length/256f;
            for(int i=0;i<256;i++)seconds+=step/SpeedLimit((i+.5f)*step,baseSpeed,cell);
            return seconds;
        }
        static void SampleTurn(float progress,Vector2 center,Vector2 incoming,float radius,out Vector2 position,out Vector2 tangent)
        {
            float angle=Mathf.PI*Mathf.Clamp01(progress);
            var offset=new Vector2(incoming.y,-incoming.x)*radius;
            position=center+offset*Mathf.Cos(angle)+incoming*radius*Mathf.Sin(angle);
            tangent=(-offset*Mathf.Sin(angle)+incoming*radius*Mathf.Cos(angle)).normalized;
        }
        public void Add(Vector2 point)
        {
            if (Points.Count > 0)
            {
                float distance=Vector2.Distance(Points[Points.Count-1],point);
                if (distance < .0001f) return;
                Length+=distance;
            }
            Points.Add(point);
        }
        public void Sample(float distance, out Vector2 position, out Vector2 tangent)
        {
            distance=Mathf.Clamp(distance,0,Length);
            if(TurnStart>=0&&distance>=TurnStart)
            { SampleTurn((distance-TurnStart)/(Length-TurnStart),TurnCenter,TurnHeading,(Points[Points.Count-1]-TurnCenter).magnitude,out position,out tangent);return; }
            if(DepartureTurnLength>0&&distance<DepartureTurnLength)
            { SampleTurn(distance/DepartureTurnLength,DepartureTurnCenter,DepartureTurnHeading,(Points[0]-DepartureTurnCenter).magnitude,out position,out tangent);return; }
            for (int i=1;i<Points.Count;i++)
            {
                Vector2 delta=Points[i]-Points[i-1]; float length=delta.magnitude;
                if (distance<=length || i==Points.Count-1)
                {
                    position=Vector2.Lerp(Points[i-1],Points[i],distance/length);
                    tangent=delta/length; return;
                }
                distance-=length;
            }
            position=Points.Count>0 ? Points[0] : Vector2.zero; tangent=Vector2.zero;
        }
    }

    static Vector2 CellPosition(GridCell cell) => ((RectTransform)cell.transform).anchoredPosition;
    static Vector2 StopPosition(GridCell cell) => cell.ServiceEntrance!=null ? cell.ServiceParkingPosition : CellPosition(cell);
    static Vector2 ServiceStreetDirection(GridCell service,Vector2 preferred)
    {
        Vector2 outward=Quaternion.Euler(0,0,service.EntranceTurns*90f)*Vector2.down;
        return preferred.sqrMagnitude>.5f&&Mathf.Abs(Vector2.Dot(preferred,outward))<.1f
            ? preferred.normalized : new Vector2(-outward.y,outward.x);
    }

    // Plan the whole route before moving. A road node beside a service belongs at
    // its gate, not at the tile centre: the latter can overshoot the gate and reverse.
    List<RouteMotion> BuildRouteMotions(GridCell start, List<GridCell> path, bool includeEndpointDeliveryTurn = true)
    {
        var motions=new List<RouteMotion>(path.Count);
        if (path.Count==0) return motions;
        var cells=new List<GridCell>(path.Count+1) { start }; cells.AddRange(path);
        var nodes=new Vector2[cells.Count];
        var deliveryTurns = new bool[cells.Count];
        var roadCorners=new Dictionary<Vector2,float>();
        for (int i=0;i<cells.Count;i++)
        {
            var cell=cells[i]; nodes[i]=StopPosition(cell);
            if (cell.ServiceEntrance!=null) continue;
            bool fromService=i>0 && cells[i-1].ServiceEntrance==cell;
            bool toService=i+1<cells.Count && cells[i+1].ServiceEntrance==cell;
            Vector2 incoming=i>0 ? (CellPosition(cell)-CellPosition(cells[i-1])).normalized : Vector2.zero;
            Vector2 outgoing=i+1<cells.Count ? (CellPosition(cells[i+1])-CellPosition(cell)).normalized : incoming;
            // While choosing a route, its open end shows the approach lane.
            // Only a following segment or the reviewed route defines a manoeuvre there.
            deliveryTurns[i] = i > 0 && (i < cells.Count - 1 || includeEndpointDeliveryTurn) &&
                RequiresDeliveryTurn(cells[i-1], cell) && ServesOnPath(start, path, i - 1);
            bool explicitTurn = i > 0 && i + 1 < cells.Count && cells[i - 1] == cells[i + 1] &&
                CanSketchTurnaround(cells[i - 1], cell);
            deliveryTurns[i] |= explicitTurn;
            if (fromService || toService)
            {
                var service=fromService ? cells[i-1] : cells[i+1];
                Vector2 street=fromService && i+1<cells.Count ? outgoing
                    : !fromService && i>0 ? incoming : deliveryHeading;
                street=ServiceStreetDirection(service,street);
                if (deliveryTurns[i]) street = -cell.DeliveryHeading;
                // Project the turn onto the driveway axis at the correct street lane.
                // Do not revisit the street centre after reaching the nearer lane.
                nodes[i]=service.ServiceRoadGate+TrafficRoadNetwork.RightLane(street,cellSize);
                continue;
            }
            if (incoming.sqrMagnitude<.5f) incoming=outgoing;
            if (deliveryTurns[i]) outgoing = incoming;
            bool turning=Vector2.Dot(incoming,outgoing)<.99f;
            nodes[i]+=TrafficRoadNetwork.RightLane(incoming,cellSize);
            if (turning)
            {
                nodes[i]+=TrafficRoadNetwork.RightLane(outgoing,cellSize);
                roadCorners[nodes[i]]=cellSize*.5f+Vector2.Dot(nodes[i]-CellPosition(cell),incoming);
            }
        }
        // A new route starts exactly where the last one left the visible vehicle.
        nodes[0]=start==gridCells[vehicleRow,vehicleColumn] && vehicle!=null
            ? RecoveryVehiclePosition : StopPosition(start);
        var departure=new List<Vector2>();
        if (start==GetCell(vehicleRow,vehicleColumn) && start.ServiceEntrance==null && cells.Count>1 && cells[1].ServiceEntrance==null)
        {
            Vector2 outgoing=(CellPosition(cells[1])-CellPosition(start)).normalized;
            if (Vector2.Dot(deliveryHeading,outgoing)<-.95f)
            {
                Vector2 offset=TrafficRoadNetwork.RightLane(deliveryHeading,cellSize);
                Vector2 center=nodes[0]-offset;
                for(int n=0;n<=32;n++)
                {
                    float angle=Mathf.PI*n/32;
                    departure.Add(center+offset*Mathf.Cos(angle)+deliveryHeading*offset.magnitude*Mathf.Sin(angle));
                }
                nodes[0]=departure[departure.Count-1];
            }
        }
        var raw=new List<Vector2> { nodes[0] };
        var owners=new List<int>();
        var turnPoints = new HashSet<int>();
        var turnStarts = new Dictionary<int, Vector2>();
        for (int edge=0;edge<path.Count;edge++)
        {
            motions.Add(new RouteMotion());
            if (edge==0&&departure.Count>0)
            {
                foreach(var point in departure)motions[0].Add(point);
                motions[0].DepartureTurnLength=motions[0].Length;
                motions[0].DepartureTurnHeading=deliveryHeading;
                motions[0].DepartureTurnCenter=departure[0]-TrafficRoadNetwork.RightLane(deliveryHeading,cellSize);
            }
            if (edge==0 && cells[1].ServiceEntrance==start) {
                Vector2 street=ServiceStreetDirection(cells[1],deliveryHeading);
                AddMotionPoint(raw,owners,cells[1].ServiceRoadGate+TrafficRoadNetwork.RightLane(street,cellSize),edge);
            }
            AddMotionPoint(raw,owners,nodes[edge+1],edge);
            if (!deliveryTurns[edge + 1]) continue;

            // Insert the manoeuvre before rounding the road. Splicing it in
            // afterwards left the next leg attached to the old approach lane.
            Vector2 approach = cells[edge + 1].DeliveryAddressLot != null ? -cells[edge + 1].DeliveryHeading
                : (CellPosition(cells[edge + 1]) - CellPosition(cells[edge])).normalized;
            Vector2 offset = TrafficRoadNetwork.RightLane(approach, cellSize);
            Vector2 center = nodes[edge + 1] - offset;
            turnStarts.Add(raw.Count - 1, center);
            turnPoints.Add(raw.Count - 1);
            for (int n = 1; n <= 32; n++)
            {
                float angle = Mathf.PI * n / 32;
                AddMotionPoint(raw, owners, center + offset * Mathf.Cos(angle) +
                    approach * offset.magnitude * Mathf.Sin(angle), edge);
                turnPoints.Add(raw.Count - 1);
            }
        }
        var radii=new float[raw.Count];
        for (int i=1;i<raw.Count-1;i++)
        {
            if (turnPoints.Contains(i)) continue;
            Vector2 incoming=raw[i]-raw[i-1], outgoing=raw[i+1]-raw[i];
            float dot=Vector2.Dot(incoming.normalized,outgoing.normalized);
            if (dot>.999f || dot<-.95f) continue;
            radii[i]=roadCorners.TryGetValue(raw[i],out var roadRadius) ? roadRadius
                : Mathf.Min(cellSize*.22f,Mathf.Min(incoming.magnitude,outgoing.magnitude)*.45f);
        }
        for(int i=0;i<raw.Count-1;i++)
        {
            float sum=radii[i]+radii[i+1], length=Vector2.Distance(raw[i],raw[i+1])*.98f;
            if(sum>length){float scale=length/sum;radii[i]*=scale;radii[i+1]*=scale;}
        }
        const int halfCurveSteps=8;
        for (int i=0;i<raw.Count-1;i++)
        {
            var motion=motions[owners[i]];
            Vector2 direction=(raw[i+1]-raw[i]).normalized;
            if (radii[i]>0)
            {
                Vector2 incoming=(raw[i]-raw[i-1]).normalized;
                for (int n=0;n<=halfCurveSteps;n++)
                {
                    RoundedCorner(raw[i],incoming,direction,radii[i],.5f+.5f*n/halfCurveSteps,out var point,out _);
                    motion.Add(point);
                }
            }
            else motion.Add(raw[i]);
            if (turnStarts.TryGetValue(i, out var center))
            {
                motion.TurnStart = motion.Length;
                motion.TurnCenter = center;
                motion.TurnHeading = new Vector2(-(raw[i] - center).y, (raw[i] - center).x).normalized;
            }
            motion.Add(raw[i+1]-direction*radii[i+1]);
            if (radii[i+1]>0)
            {
                Vector2 outgoing=(raw[i+2]-raw[i+1]).normalized;
                for (int n=1;n<=halfCurveSteps;n++)
                {
                    RoundedCorner(raw[i+1],direction,outgoing,radii[i+1],.5f*n/halfCurveSteps,out var point,out _);
                    motion.Add(point);
                }
            }
        }
        for (int i=0;i<motions.Count;i++) if (motions[i].Points.Count==0) motions[i].Add(nodes[i+1]);
        return motions;
    }
    static void AddMotionPoint(List<Vector2> points,List<int> owners,Vector2 point,int edge)
    {
        if (Vector2.Distance(points[points.Count-1],point)<.0001f) return;
        points.Add(point); owners.Add(edge);
    }
}
