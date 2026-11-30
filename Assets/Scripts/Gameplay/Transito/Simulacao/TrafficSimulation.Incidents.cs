using System.Collections.Generic;
using UnityEngine;

public readonly struct RoadObstacle
{
    public readonly Vector2 position,heading;
    public readonly float halfLength,halfWidth;
    public RoadObstacle(Vector2 point,Vector2 direction,float length=.32f,float width=.13f)
    {position=point;heading=direction.normalized;halfLength=length;halfWidth=width;}
}

public sealed partial class TrafficSimulation
{
    readonly List<RoadObstacle> roadObstacles=new List<RoadObstacle>(2);
    public IReadOnlyList<RoadObstacle> RoadObstacles=>roadObstacles;
    public void SetRoadObstacles(IReadOnlyList<RoadObstacle> obstacles)
    {
        roadObstacles.Clear();if(obstacles!=null)for(int i=0;i<obstacles.Count;i++)roadObstacles.Add(obstacles[i]);
    }
    float ObstacleAllowance(TrafficDeliveryPath path,float progress,float halfLength,int segment=1)
    {
        if(path==null||network==null)return float.PositiveInfinity;
        float allowed=float.PositiveInfinity,cell=network.CellSize;
        foreach(var obstacle in roadObstacles)
            if(path.LeaderDistance(obstacle.position,obstacle.heading,progress,cell*3,cell*(obstacle.halfWidth+.08f),out float ahead,segment,extendEnd:true))
                allowed=Mathf.Min(allowed,Mathf.Max(0,ahead-cell*(halfLength+obstacle.halfLength+.10f)));
        return allowed;
    }
    public bool ObstacleBlocksStep(Vector2 position,Vector2 step)
    {
        if(network==null||step.sqrMagnitude<.000001f)return false;
        foreach(var obstacle in roadObstacles)
        {
            Vector2 side=new Vector2(obstacle.heading.y,-obstacle.heading.x);
            float Depth(Vector2 point)
            {
                var delta=point-obstacle.position;
                return Mathf.Min(network.CellSize*(obstacle.halfLength+.20f)-Mathf.Abs(Vector2.Dot(delta,obstacle.heading)),
                    network.CellSize*(obstacle.halfWidth+.10f)-Mathf.Abs(Vector2.Dot(delta,side)));
            }
            float before=Depth(position),after=Depth(position+step);
            if(after>0&&!(before>0&&after<before))return true;
        }
        return false;
    }
    public bool IncidentAreaClear(Vector2 point,float radius)
    {
        foreach(var car in agents)if(car.Active&&Vector2.Distance(car.Position,point)<radius)return false;
        return !deliveryPresent||Vector2.Distance(deliveryPosition,point)>radius;
    }
}
