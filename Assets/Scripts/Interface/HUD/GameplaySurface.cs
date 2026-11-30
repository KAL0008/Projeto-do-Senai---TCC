using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
// Cantos com raio fixo para qualquer proporção de painel.
[RequireComponent(typeof(CanvasRenderer))]
public sealed class GameplaySurface : MaskableGraphic
{
    Color accent;bool circle;
    protected override void OnEnable(){base.OnEnable();UrbanSurfaceCoordinates.Enable(canvas);material=UrbanLinkPalette.GameplaySurfaceMaterial;}
    public void SetAccent(Color value,bool round){if(accent==value&&circle==round)return;accent=value;circle=round;SetVerticesDirty();}
    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();var r=rectTransform.rect;if(r.width<=0||r.height<=0)return;
        float radius=circle?Mathf.Min(r.width,r.height)*.5f:Mathf.Min(16,Mathf.Min(r.width,r.height)*.22f);
        Fill(vh,r,radius,new Color32(19,16,31,255),new Color32(38,29,57,255));
        var strokeRect=new Rect(r.x+1,r.y+1,r.width-2,r.height-2);
        Ring(vh,strokeRect,Mathf.Max(0,radius-1),.85f,new Color(accent.r,accent.g,accent.b,circle?.30f:.38f));
        if(!circle&&r.width>150)
        {
            var bar=new Rect(r.x+22,r.yMax-4,Mathf.Min(58,r.width*.2f),2);
            Fill(vh,bar,1,accent,accent);
        }
        UrbanSurfaceCoordinates.Apply(vh,r);
    }
    static List<Vector2> Outline(Rect r,float radius)
    {
        var p=new List<Vector2>(36);
        for(int c=0;c<4;c++)
        {
            float angle=c*90;var center=new Vector2(c==0||c==3?r.xMax-radius:r.x+radius,c<2?r.yMax-radius:r.y+radius);
            for(int i=0;i<=16;i++){float a=(angle+i*90f/16)*Mathf.Deg2Rad;p.Add(center+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*radius);}
        }
        return p;
    }
    static void Fill(VertexHelper vh,Rect r,float radius,Color bottom,Color top)
    {
        var outer=Outline(r,radius);var innerRect=new Rect(r.x+.8f,r.y+.8f,r.width-1.6f,r.height-1.6f);
        var points=Outline(innerRect,Mathf.Max(0,radius-.8f));int start=vh.currentVertCount;
        vh.AddVert(r.center,Color.Lerp(bottom,top,.5f),Vector2.zero);
        foreach(var p in points)vh.AddVert(p,Color.Lerp(bottom,top,Mathf.InverseLerp(r.yMin,r.yMax,p.y)),Vector2.zero);
        for(int i=0;i<points.Count;i++)vh.AddTriangle(start,start+1+i,start+1+(i+1)%points.Count);
        int edge=vh.currentVertCount;
        for(int i=0;i<points.Count;i++)
        {
            Color c=Color.Lerp(bottom,top,Mathf.InverseLerp(r.yMin,r.yMax,points[i].y));vh.AddVert(points[i],c,Vector2.zero);c.a=0;vh.AddVert(outer[i],c,Vector2.zero);
        }
        for(int i=0;i<points.Count;i++){int a=edge+i*2,b=edge+(i+1)%points.Count*2;vh.AddTriangle(a,a+1,b);vh.AddTriangle(a+1,b+1,b);}
    }
    static void Ring(VertexHelper vh,Rect r,float radius,float thickness,Color color)
    {
        var outer=Outline(r,radius);var inner=Outline(new Rect(r.x+thickness,r.y+thickness,r.width-2*thickness,r.height-2*thickness),Mathf.Max(0,radius-thickness));int start=vh.currentVertCount;
        for(int i=0;i<outer.Count;i++){vh.AddVert(outer[i],color,Vector2.zero);vh.AddVert(inner[i],color,Vector2.zero);}
        for(int i=0;i<outer.Count;i++){int a=start+i*2,b=start+((i+1)%outer.Count)*2;vh.AddTriangle(a,b,a+1);vh.AddTriangle(a+1,b,b+1);}
    }
}



