using System.Collections.Generic;
using UnityEngine;

// The delivery and the ambient cars share map coordinates and the same right lane.
public sealed class TrafficDeliveryPath
{
    public readonly List<TrafficSimulation.Crossing> Crossings=new List<TrafficSimulation.Crossing>();
    readonly List<Vector2> points=new List<Vector2>();
    readonly List<float> distances=new List<float>();
    public float Length=>distances.Count>0 ? distances[distances.Count-1] : 0;
    public float MergeDistance {get;private set;}=float.PositiveInfinity;
    public Vector2 MergePosition {get;private set;}

    public TrafficDeliveryPath(IEnumerable<Vector2> route,TrafficRoadNetwork network)
    {
        foreach(var point in route)
        {
            if(points.Count>0 && Vector2.Distance(points[points.Count-1],point)<.0001f)continue;
            distances.Add(points.Count==0 ? 0 : Length+Vector2.Distance(points[points.Count-1],point));
            points.Add(point);
        }
        if(network==null)return;
        bool startsOnRoad=false;
        if(points.Count>0)foreach(var node in network.Nodes)
        {
            var delta=points[0]-node.Position;
            if(Mathf.Abs(delta.x)<=network.CellSize*.5f&&Mathf.Abs(delta.y)<=network.CellSize*.5f){startsOnRoad=true;break;}
        }
        foreach(var node in network.Nodes)
        {
            float first=float.PositiveInfinity,last=-1,earliest=float.PositiveInfinity;
            var visits=new List<Vector2>();
            Vector2 half=Vector2.one*network.CellSize*.5f;
            for(int i=1;i<points.Count;i++)
            {
                Vector2 delta=points[i]-points[i-1];float enter=0,exit=1;
                if(!Clip(points[i-1].x,delta.x,node.Position.x-half.x,node.Position.x+half.x,ref enter,ref exit)
                    || !Clip(points[i-1].y,delta.y,node.Position.y-half.y,node.Position.y+half.y,ref enter,ref exit)
                    || exit-enter<.0001f)continue;
                float length=distances[i]-distances[i-1];
                float begin=distances[i-1]+enter*length,end=distances[i-1]+exit*length;
                earliest=Mathf.Min(earliest,begin);
                if(last>=0&&begin>last+.001f){visits.Add(new Vector2(first,last));first=begin;last=end;}
                else{first=Mathf.Min(first,begin);last=Mathf.Max(last,end);}
            }
            if(last<0)continue;
            if(!startsOnRoad&&earliest<MergeDistance)
            {
                MergeDistance=earliest;
                Sample(Mathf.Min(Length,earliest+network.CellSize*.5f),out var mergePosition,out _);
                MergePosition=mergePosition;
            }
            if(!node.IsIntersection)continue;
            visits.Add(new Vector2(first,last));
            // A drawn route may revisit the same junction. Each visit owns only
            // its own entry/exit interval, never the whole loop between visits.
            foreach(var visit in visits){
                Sample(visit.y,out var exitPosition,out var heading);
                Sample(Mathf.Min(Length,visit.x+network.CellSize*.02f),out _,out var approach);
                Crossings.Add(new TrafficSimulation.Crossing{Node=node.Id,Start=visit.x,End=visit.y,Exit=exitPosition,Direction=heading,Approach=approach});
            }
        }
        Crossings.Sort((a,b)=>a.Start.CompareTo(b.Start));
    }
    static bool Clip(float origin,float direction,float min,float max,ref float enter,ref float exit)
    {
        if(Mathf.Abs(direction)<.00001f)return origin>=min&&origin<=max;
        float a=(min-origin)/direction,b=(max-origin)/direction;
        enter=Mathf.Max(enter,Mathf.Min(a,b));exit=Mathf.Min(exit,Mathf.Max(a,b));return enter<=exit;
    }
    public void Sample(float distance,out Vector2 position,out Vector2 heading)
    {
        for(int i=1;i<points.Count;i++)if(distance<=distances[i]||i==points.Count-1)
        {
            position=Vector2.Lerp(points[i-1],points[i],Mathf.InverseLerp(distances[i-1],distances[i],distance));
            heading=(points[i]-points[i-1]).normalized;return;
        }
        position=points.Count>0?points[0]:Vector2.zero;heading=Vector2.zero;
    }
    // Project onto the actual curved route, rather than detecting cars on an opposing lane.
    public bool LeaderDistance(Vector2 position,Vector2 heading,float progress,float range,float laneWidth,out float ahead,int startSegment=1,bool extendEnd=false,float minimumAlignment=.25f)
    {
        ahead=float.PositiveInfinity;float closestSqr=laneWidth*laneWidth;
        for(int i=Mathf.Max(1,startSegment);i<points.Count;i++)
        {
            if(distances[i-1]>progress+range)break;
            if(distances[i]<progress)continue;
            Vector2 delta=points[i]-points[i-1];float length=delta.magnitude;
            Vector2 tangent=delta/length;
            if(Vector2.Dot(tangent,heading)<minimumAlignment)continue;
            float along=Vector2.Dot(position-points[i-1],tangent);
            if(along<0||along>length&&!(extendEnd&&i==points.Count-1))continue;
            float at=distances[i-1]+along;
            if(at<=progress+.001f || at>progress+range)continue;
            Vector2 lateral=position-(points[i-1]+tangent*along);
            float sideSqr=lateral.sqrMagnitude;
            if(sideSqr>=closestSqr)continue;
            closestSqr=sideSqr;ahead=at-progress;
        }
        return !float.IsPositiveInfinity(ahead);
    }
}
