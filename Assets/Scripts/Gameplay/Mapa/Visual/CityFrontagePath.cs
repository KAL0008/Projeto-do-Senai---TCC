using UnityEngine;
using UnityEngine.UI;

// Acesso visual sob o jardim: termina dentro da faixa pavimentada, sem invadir a rua.
[RequireComponent(typeof(CanvasRenderer))]
public sealed class CityFrontagePath : MaskableGraphic
{
    Sprite pavement;int turns;float entranceOffset;
    public override Texture mainTexture=>pavement!=null?pavement.texture:Texture2D.whiteTexture;
    public void Configure(Sprite sprite,int orientation,float offset=0)
    {CityPavementUv.Apply(this);raycastTarget=false;if(pavement==sprite&&turns==orientation&&Mathf.Approximately(entranceOffset,offset))return;pavement=sprite;turns=orientation;entranceOffset=offset;SetAllDirty();}
    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();if(pavement==null)return;
        var r=rectTransform.rect;float size=Mathf.Min(r.width,r.height);var uv=UnityEngine.Sprites.DataUtility.GetOuterUV(pavement);
        var rotation=Quaternion.Euler(0,0,90*turns);
        for(int i=0;i<5;i++)
        {
            float t0=i/5f,t1=(i+1)/5f;
            float w0=Mathf.Lerp(.054f,.074f,t0*t0*t0),w1=Mathf.Lerp(.054f,.074f,t1*t1*t1);
            float y0=Mathf.Lerp(-.12f,-.515f,t0),y1=Mathf.Lerp(-.12f,-.515f,t1);int n=vh.currentVertCount;
            Add(new Vector2(-w0,y0),new Vector2(uv.x,uv.w));Add(new Vector2(w0,y0),new Vector2(uv.z,uv.w));
            Add(new Vector2(w1,y1),new Vector2(uv.z,uv.y));Add(new Vector2(-w1,y1),new Vector2(uv.x,uv.y));
            vh.AddTriangle(n,n+1,n+2);vh.AddTriangle(n,n+2,n+3);
        }
        void Add(Vector2 p,Vector2 tex){p.x+=entranceOffset;vh.AddVert(r.center+(Vector2)(rotation*(p*size)),Color.white,tex);}
    }
}
