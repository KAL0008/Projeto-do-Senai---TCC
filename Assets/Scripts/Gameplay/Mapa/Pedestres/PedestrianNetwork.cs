using System;
using System.Collections.Generic;
using UnityEngine;

// Coordenadas locais do mapa. Colisão analítica dos pés, independente da física dos veículos.
public sealed class PedestrianNetwork
{
    public const float AsphaltEdge=.405f,SidewalkCenter=.50f,SidewalkWidth=.19f;
    public const float FootRadius=.032f,SafetyMargin=.012f;
    public sealed class Node { public int Id,Component=-1;public Vector2 Position;public readonly List<Edge> Edges=new List<Edge>(); }
    public sealed class Edge { public int A,B,Intersection=-1,Crossing=-1,Row,Column;public bool Blocked;public float Length;public int Other(int n)=>n==A?B:A; }
    public readonly List<Node> Nodes=new List<Node>();
    public readonly List<Edge> Edges=new List<Edge>();
    public readonly List<Rect> Obstacles=new List<Rect>();
    public readonly List<(Vector2 a,Vector2 b)> Bands=new List<(Vector2,Vector2)>();
    public float CellSize {get;private set;}
    readonly Dictionary<Vector2Int,int> ids=new Dictionary<Vector2Int,int>();
    public int CrossingCount {get;private set;}
    public static PedestrianNetwork Build(int rows,int columns,float size,Func<int,int,bool> land,Func<int,int,bool> road,TrafficRoadNetwork traffic,IEnumerable<Rect> obstacles=null)
    {
        if(rows<1||columns<1||size<=0||land==null||road==null)throw new ArgumentException("Geometria de pedestres inválida.");
        var graph=new PedestrianNetwork{CellSize=size};if(obstacles!=null)graph.Obstacles.AddRange(obstacles);
        // Register fixed signal posts before evaluating sidewalk edges.
        if (traffic != null) foreach (var junction in traffic.Nodes)
        {
            if (!junction.IsIntersection) continue;
            foreach(int neighbour in junction.Neighbours)
            {
                Vector2 approach=(junction.Position-traffic.Nodes[neighbour].Position).normalized;
                Vector2 foot=SignalFoot(junction.Position,approach,size);
                // Block the pedestal at ground level. The wider signal head is overhead.
                graph.Obstacles.Add(new Rect(foot-Vector2.one*size*.013f,Vector2.one*size*.026f));
            }
        }
        Vector2 Center(int r,int c)=>new Vector2(c-(columns-1)*.5f,r-(rows-1)*.5f)*size;
        for(int r=0;r<rows;r++)for(int c=0;c<columns;c++)
        {
            if(!land(r,c))continue;Vector2 center=Center(r,c);
            for(int side=0;side<4;side++)
            {
                int dr=side==0?1:side==2?-1:0,dc=side==1?1:side==3?-1:0;
                if(!road(r+dr,c+dc))continue;
                Vector2 normal=new Vector2(dc,dr),tangent=new Vector2(-normal.y,normal.x);
                Vector2 middle=center+normal*size*SidewalkCenter;
                Vector2 ClampEnd(Vector2 p)=>new Vector2(Mathf.Clamp(p.x,(-columns*.5f+.05f)*size,(columns*.5f-.05f)*size),Mathf.Clamp(p.y,(-rows*.5f+.05f)*size,(rows*.5f-.05f)*size));
                int a=graph.Add(ClampEnd(middle-tangent*size*.5f)),b=graph.Add(ClampEnd(middle+tangent*size*.5f));
                graph.Bands.Add((graph.Nodes[a].Position,graph.Nodes[b].Position));
                // Três corredores dentro da mesma faixa segura: um obstáculo não força entrada no jardim.
                foreach(float offset in new[]{0f,-.045f,.045f})
                {int m=graph.Add(middle+normal*size*offset);graph.Connect(a,m);graph.Connect(m,b);}
            }
        }
        if(traffic!=null)foreach(var junction in traffic.Nodes)
        {
            if(!junction.IsIntersection)continue;
            for(int side=0;side<4;side++)
            {
                Vector2 arm=Direction(side),tangent=new Vector2(-arm.y,arm.x);
                int r=junction.Row+(int)arm.y,c=junction.Column+(int)arm.x;
                if(!road(r,c)||!traffic.TryGetNode(r,c,out _))continue;
                Vector2 middle=junction.Position+arm*size*.5f;
                if(graph.TryNode(middle-tangent*size*.5f,out int a)&&graph.TryNode(middle+tangent*size*.5f,out int b))
                {int previous=graph.Edges.Count;var edge=graph.Connect(a,b,junction.Id,graph.CrossingCount);if(edge!=null&&graph.Edges.Count>previous){edge.Row=junction.Row;edge.Column=junction.Column;graph.CrossingCount++;}}
            }
        }
        graph.Components();return graph;
    }
    public static Vector2 Direction(int side)=>side==0?Vector2.up:side==1?Vector2.right:side==2?Vector2.down:Vector2.left;
    public static Vector2 SignalFoot(Vector2 center, Vector2 approach, float size)
    {
        // Stay on the curb side of the frontage, with the base clear of the
        // shared walking node in the middle of the corner.
        float towardCurb = SidewalkCenter - SidewalkWidth * .32f;
        float beforeJunction = SidewalkCenter + SidewalkWidth * .39f;
        Vector2 right = new Vector2(approach.y, -approach.x);
        return center + (right * towardCurb - approach * beforeJunction) * size;
    }
    Vector2Int Key(Vector2 p)=>new Vector2Int(Mathf.RoundToInt(p.x/CellSize*10000),Mathf.RoundToInt(p.y/CellSize*10000));
    int Add(Vector2 p){var key=Key(p);if(ids.TryGetValue(key,out int id))return id;id=Nodes.Count;ids.Add(key,id);Nodes.Add(new Node{Id=id,Position=p});return id;}
    bool TryNode(Vector2 p,out int id)=>ids.TryGetValue(Key(p),out id);
    public bool SafePoint(Vector2 p)
    {float radius=CellSize*(FootRadius+SafetyMargin);foreach(var rect in Obstacles){var padded=rect;padded.xMin-=radius;padded.yMin-=radius;padded.xMax+=radius;padded.yMax+=radius;if(padded.Contains(p))return false;}return true;}
    public bool SafeSegment(Vector2 a,Vector2 b)
    {int steps=Mathf.Max(1,Mathf.CeilToInt(Vector2.Distance(a,b)/(CellSize*.02f)));for(int i=0;i<=steps;i++)if(!SafePoint(Vector2.Lerp(a,b,(float)i/steps)))return false;return true;}
    public bool Walkable(Vector2 point)
    {
        if(!SafePoint(point))return false;float half=CellSize*(SidewalkWidth*.5f-FootRadius-SafetyMargin);
        foreach(var band in Bands){Vector2 d=band.b-band.a;float t=Mathf.Clamp01(Vector2.Dot(point-band.a,d)/d.sqrMagnitude);if((point-Vector2.Lerp(band.a,band.b,t)).sqrMagnitude<=half*half)return true;}return false;
    }
    public bool WalkableSegment(Vector2 a,Vector2 b)
    {int steps=Mathf.Max(1,Mathf.CeilToInt(Vector2.Distance(a,b)/(CellSize*.025f)));for(int i=0;i<=steps;i++)if(!Walkable(Vector2.Lerp(a,b,(float)i/steps)))return false;return true;}
    Edge Connect(int a,int b,int intersection=-1,int crossing=-1)
    {
        if(a==b)return null;foreach(var existing in Nodes[a].Edges)if(existing.Other(a)==b)return existing;
        var edge=new Edge{A=a,B=b,Intersection=intersection,Crossing=crossing,Length=Vector2.Distance(Nodes[a].Position,Nodes[b].Position),Blocked=!SafeSegment(Nodes[a].Position,Nodes[b].Position)};
        Nodes[a].Edges.Add(edge);Nodes[b].Edges.Add(edge);Edges.Add(edge);return edge;
    }
    public Edge Link(int a,int b){if(a<0||a>=Nodes.Count)return null;foreach(var e in Nodes[a].Edges)if(e.Other(a)==b)return e;return null;}
    public int Nearest(Vector2 point,float maximum=float.PositiveInfinity)
    {int result=-1;float best=maximum*maximum;foreach(var node in Nodes)if(node.Edges.Count>0&&SafePoint(node.Position)){float d=(node.Position-point).sqrMagnitude;if(d<best){best=d;result=node.Id;}}return result;}
    void Components()
    {
        foreach(var node in Nodes)node.Component=-1;int component=0;var queue=new Queue<int>();
        foreach(var root in Nodes){if(root.Component>=0||!SafePoint(root.Position))continue;root.Component=component;queue.Enqueue(root.Id);while(queue.Count>0){int id=queue.Dequeue();foreach(var edge in Nodes[id].Edges){var other=Nodes[edge.Other(id)];if(edge.Blocked||other.Component>=0||!SafePoint(other.Position))continue;other.Component=component;queue.Enqueue(other.Id);}}component++;}
    }
    public bool FindPath(int start,int end,List<int> result,bool allowCrossing=true)
    {
        result.Clear();if(start<0||end<0||start>=Nodes.Count||end>=Nodes.Count||Nodes[start].Component<0||Nodes[start].Component!=Nodes[end].Component||!SafePoint(Nodes[start].Position)||!SafePoint(Nodes[end].Position))return false;
        var distance=new float[Nodes.Count];var previous=new int[Nodes.Count];var closed=new bool[Nodes.Count];
        for(int i=0;i<Nodes.Count;i++){distance[i]=float.PositiveInfinity;previous[i]=-1;}distance[start]=0;
        var open=new List<int>{start};
        for(int iteration=0;iteration<Nodes.Count&&open.Count>0;iteration++)
        {
            int current=-1,index=-1;float best=float.PositiveInfinity;
            for(int j=0;j<open.Count;j++){int i=open[j];if(closed[i])continue;float score=distance[i]+Vector2.Distance(Nodes[i].Position,Nodes[end].Position);if(score<best){current=i;index=j;best=score;}}
            if(index>=0)open.RemoveAt(index);
            if(current<0)return false;if(current==end){for(int p=end;p>=0;p=previous[p])result.Add(p);result.Reverse();return true;}closed[current]=true;
            foreach(var edge in Nodes[current].Edges){if(edge.Blocked||!allowCrossing&&edge.Intersection>=0)continue;int next=edge.Other(current);float value=distance[current]+edge.Length*(edge.Intersection>=0?1.2f:1);if(value<distance[next]){distance[next]=value;previous[next]=current;if(!closed[next]&&!open.Contains(next))open.Add(next);}}
        }
        return false;
    }
}
