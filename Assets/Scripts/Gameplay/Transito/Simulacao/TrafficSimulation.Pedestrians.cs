using System.Collections.Generic;
using UnityEngine;

public sealed partial class TrafficSimulation
{
    sealed class PedestrianGate { public float Requested,Touched,Until;public int Crossing=-1;public Vector2 A,B;public bool Geometry,TrackOccupancy,Occupied; }
    readonly Dictionary<int,PedestrianGate> pedestrianGates=new Dictionary<int,PedestrianGate>();
    void RemapPedestrianGates(TrafficRoadNetwork next)
    {
        var saved=new List<KeyValuePair<int,PedestrianGate>>(pedestrianGates);pedestrianGates.Clear();
        if(network==null)return;foreach(var pair in saved)if(pair.Key>=0&&pair.Key<network.Nodes.Count){var old=network.Nodes[pair.Key];if(next.TryGetNode(old.Row,old.Column,out var node))pedestrianGates[node.Id]=pair.Value;}
    }
    public bool PedestrianHoldsTraffic(int node)
    {
        return pedestrianGates.TryGetValue(node,out var gate)&&(gate.Until>elapsed||elapsed-gate.Touched<.4f&&elapsed-gate.Requested>=3);
    }
    public bool TryReservePedestrianCrossing(int node,int crossing,Vector2 direction,float seconds,Vector2? from=null,Vector2? to=null,bool trackOccupancy=false)
    {
        if(network==null||node<0||node>=network.Nodes.Count||!network.Nodes[node].IsIntersection)return false;
        if(!pedestrianGates.TryGetValue(node,out var gate)){gate=new PedestrianGate{Requested=elapsed};pedestrianGates.Add(node,gate);}
        if(elapsed-gate.Touched>.4f&&gate.Until<=elapsed)gate.Requested=elapsed;
        gate.Touched=elapsed;
        if(gate.Until>elapsed)return gate.Crossing==crossing&&gate.Until-elapsed>seconds;
        gate.Geometry=from.HasValue&&to.HasValue;gate.A=from.GetValueOrDefault();gate.B=to.GetValueOrDefault();
        // Interdita novas entradas antes de liberar a faixa. Quem já está dentro termina a manobra.
        Vector2 vehicleDirection=new Vector2(-direction.y,direction.x);
        if(SignalsEnabled&&TrafficSignalCycle.Aspect(elapsed,vehicleDirection)!=TrafficSignalAspect.Red&&elapsed-gate.Requested<3)return false;
        if(owners!=null&&owners[node]==DeliveryId)return false;
        Vector2 center=network.Nodes[node].Position;float margin=network.CellSize*.69f;
        if (gate.Geometry)
        {
            foreach (var car in agents)
            {
                if (!car.Active) continue;
                Vector2 size = TrafficFleetCatalog.Size(car.Model) * network.CellSize;
                if (VehicleOverlapsCrosswalk(gate, car.Position, car.Heading, size)
                    || VehicleOverlapsCrosswalk(gate, car.PreviousPosition, car.PreviousHeading, size))
                    return false;
            }
        }
        foreach(var car in agents)if(car.Active&&Mathf.Abs(car.Position.x-center.x)<margin&&Mathf.Abs(car.Position.y-center.y)<margin)
        {
            bool classified=false;foreach(var movement in car.Crossings)if(movement.Node==node&&car.Progress<=movement.End+network.CellSize*.2f){classified=true;if(GeometryConflicts(node,gate,movement.Approach,movement.Direction))return false;break;}
            if(!classified)return false;
        }
        if(deliveryPresent)
        {
            if(gate.Geometry)
            {
                if(VehicleOverlapsCrosswalk(gate,deliveryPosition,deliveryHeading,DeliverySize))return false;
            }
            else if(Mathf.Abs(deliveryPosition.x-center.x)<network.CellSize*(.54f+deliveryHalfLength)&&Mathf.Abs(deliveryPosition.y-center.y)<network.CellSize*(.54f+deliveryHalfLength))return false;
        }
        gate.Crossing=crossing;gate.TrackOccupancy=trackOccupancy;
        gate.Until=elapsed+Mathf.Clamp(seconds+.7f,1,9);return true;
    }
    public void BeginPedestrianOccupancyFrame()
    {
        foreach (var gate in pedestrianGates.Values) gate.Occupied = false;
    }
    public void MaintainPedestrianCrossing(int node,int crossing,Vector2 position)
    {
        if (!pedestrianGates.TryGetValue(node,out var gate)||gate.Crossing!=crossing) return;
        gate.Until=Mathf.Max(gate.Until,elapsed+.7f);
        gate.Occupied |= gate.Geometry && FootInRoadway(gate,position);
    }
    bool FootInRoadway(PedestrianGate gate, Vector2 position)
    {
        Vector2 along = (gate.B-gate.A).normalized;
        float sidewalk = network.CellSize * (.5f-PedestrianNetwork.AsphaltEdge-PedestrianNetwork.FootRadius);
        return Vector2.Dot(position-gate.A,along)>=sidewalk && Vector2.Dot(gate.B-position,along)>=sidewalk;
    }
    public bool CanEnterPedestrianRoadway(int node, int crossing, Vector2 from, Vector2 to)
    {
        if (!pedestrianGates.TryGetValue(node,out var gate) || gate.Crossing!=crossing || !gate.Geometry ||
            FootInRoadway(gate,from) || !FootInRoadway(gate,to)) return true;
        if (deliveryPresent && VehicleOverlapsCrosswalk(gate,deliveryPosition,deliveryHeading,DeliverySize)) return false;
        foreach (var car in agents)
            if (car.Active && VehicleOverlapsCrosswalk(gate,car.Position,car.Heading,
                TrafficFleetCatalog.Size(car.Model)*network.CellSize)) return false;
        return true;
    }
    bool CrossingOccupied(PedestrianGate gate) => gate.Until>elapsed && (!gate.TrackOccupancy || gate.Occupied);
    Vector2 DeliverySize => new Vector2(deliveryWidth, deliveryHalfLength * 2f) * network.CellSize;

    static float SegmentDistance(Vector2 point,Vector2 a,Vector2 b)
    {var delta=b-a;return Vector2.Distance(point,a+delta*Mathf.Clamp01(Vector2.Dot(point-a,delta)/Mathf.Max(.000001f,delta.sqrMagnitude)));}

    bool VehicleOverlapsCrosswalk(PedestrianGate gate, Vector2 position, Vector2 heading, Vector2 size)
    {
        Vector2 band = gate.B - gate.A;
        float length = band.magnitude;
        if (length < .0001f) return false;
        Vector2 tangent = band / length;
        Vector2 normal = new Vector2(-tangent.y, tangent.x);
        Vector2 lateral = new Vector2(-heading.y, heading.x);
        Vector2 offset = position - (gate.A + gate.B) * .5f;
        float clearance = network.CellSize * .025f;
        float Extent(Vector2 axis) => (Mathf.Abs(Vector2.Dot(axis, heading)) * size.y
            + Mathf.Abs(Vector2.Dot(axis, lateral)) * size.x) * .5f + clearance;
        return Mathf.Abs(Vector2.Dot(offset, normal)) < Extent(normal)
            && Mathf.Abs(Vector2.Dot(offset, tangent)) < length * .5f + Extent(tangent);
    }

    float LimitStepAtActiveCrosswalk(Agent car, float step)
    {
        if (step <= 0) return step;
        Vector2 size = TrafficFleetCatalog.Size(car.Model) * network.CellSize;
        foreach (var gate in pedestrianGates.Values)
        {
            if (!gate.Geometry || !CrossingOccupied(gate)) continue;
            if (SegmentDistance(car.Position, gate.A, gate.B) > step + size.magnitude) continue;

            int index = car.SampleIndex;
            int checks = Mathf.Max(1, Mathf.CeilToInt(step / (network.CellSize * .025f)));
            for (int i = 1; i <= checks; i++)
            {
                float progress = car.Progress + step * i / checks;
                while (index + 1 < car.Samples.Count - 1 && car.Samples[index + 1].Distance < progress)
                    index++;
                var a = car.Samples[index];
                var b = car.Samples[index + 1];
                Vector2 position = Vector2.Lerp(a.Position, b.Position, Mathf.InverseLerp(a.Distance, b.Distance, progress));
                if (!VehicleOverlapsCrosswalk(gate, position, (b.Position - a.Position).normalized, size)) continue;
                step *= (i - 1f) / checks;
                break;
            }
        }
        return step;
    }
    bool GeometryConflicts(int node,PedestrianGate gate,Vector2 incoming,Vector2 outgoing)
    {
        if(!gate.Geometry||incoming.sqrMagnitude<.5f||outgoing.sqrMagnitude<.5f)return true;
        float cell=network.CellSize;Vector2 center=network.Nodes[node].Position;
        Vector2 start=center-incoming*cell*.5f+TrafficRoadNetwork.RightLane(incoming,cell),end=center+outgoing*cell*.5f+TrafficRoadNetwork.RightLane(outgoing,cell);
        bool turn=Vector2.Dot(incoming,outgoing)<.9f;
        float cross=Cross(incoming,outgoing);if(turn&&Mathf.Abs(cross)<.01f)return true;
        Vector2 control=start+incoming*(turn?Cross(end-start,outgoing)/cross:0);
        // Includes the largest vehicle half-width, pedestrian feet and stopping clearance.
        for(int i=0;i<=32;i++)
        {
            float t=i/32f;Vector2 point=turn?(1-t)*(1-t)*start+2*(1-t)*t*control+t*t*end:Vector2.Lerp(start,end,t);
            if(SegmentDistance(point,gate.A,gate.B)<cell*.20f||SegmentDistance(start-incoming*cell*.25f*t,gate.A,gate.B)<cell*.20f||SegmentDistance(end+outgoing*cell*.25f*t,gate.A,gate.B)<cell*.20f)return true;
        }
        return false;
    }
    public bool PedestrianBlocksMovement(int node,Vector2 incoming,Vector2 outgoing)
    {
        if(!pedestrianGates.TryGetValue(node,out var gate))return false;
        bool waitingForGap=gate.Until<=elapsed&&elapsed-gate.Touched<.4f&&elapsed-gate.Requested>=3;
        return (CrossingOccupied(gate)||waitingForGap)&&GeometryConflicts(node,gate,incoming,outgoing);
    }
    bool PedestrianBlocksStep(Vector2 position,Vector2 step)
    {
        Vector2 heading = step.normalized;
        foreach(var gate in pedestrianGates.Values)
        {
            if(!gate.Geometry || !CrossingOccupied(gate)) continue;
            Vector2 normal=new Vector2(-(gate.B-gate.A).y,(gate.B-gate.A).x).normalized;
            float side=Vector2.Dot(position-gate.A,normal),nextSide=Vector2.Dot(position+step-gate.A,normal);
            if(side*nextSide>0&&Mathf.Abs(nextSide)>Mathf.Abs(side)+.00001f
                &&VehicleOverlapsCrosswalk(gate,position,heading,DeliverySize))continue;
            int samples=Mathf.Max(1,Mathf.CeilToInt(step.magnitude/(network.CellSize*.025f)));
            for(int i=1;i<=samples;i++)
                if(VehicleOverlapsCrosswalk(gate,position+step*((float)i/samples),heading,DeliverySize))return true;
        }
        return false;
    }

    float LimitDeliveryAtPedestrianCrosswalk(float progress,float step)
    {
        if (step<=0f || pedestrianGates.Count==0) return step;
        int samples=Mathf.Max(1,Mathf.CeilToInt(step/(network.CellSize*.025f)));
        deliveryPath.Sample(progress,out var from,out _);
        for(int i=1;i<=samples;i++)
        {
            float distance=step*i/samples;
            deliveryPath.Sample(progress+distance,out var to,out _);
            if ((to-from).sqrMagnitude>.000001f && PedestrianBlocksStep(from,to-from)) return step*(i-1f)/samples;
            from=to;
        }
        return step;
    }
#if UNITY_EDITOR
    public void DrawPedestrianGizmos(Transform map)
    {
        foreach(var pair in pedestrianGates)if(pair.Value.Geometry&&PedestrianHoldsTraffic(pair.Key))
        {
            var gate=pair.Value;Gizmos.color=Color.red;Gizmos.DrawLine(map.TransformPoint(gate.A),map.TransformPoint(gate.B));
            Vector2 middle=(gate.A+gate.B)*.5f;Gizmos.DrawWireSphere(map.TransformPoint(middle),network.CellSize*.20f*Mathf.Abs(map.lossyScale.x));
        }
    }
#endif
}
