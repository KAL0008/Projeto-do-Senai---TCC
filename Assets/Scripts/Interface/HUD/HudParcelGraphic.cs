using UnityEngine;
using UnityEngine.UI;

// Ícone do HUD em geometria simples, sem a margem vazia do atlas do mapa.
[RequireComponent(typeof(CanvasRenderer))]
public sealed class HudParcelGraphic : MaskableGraphic
{
    Sprite Artwork=>CenterIcon.GetColoredArtwork(CenterIcon.Kind.Parcel);
    public override Texture mainTexture=>Artwork!=null?Artwork.texture:Texture2D.whiteTexture;
    protected override void OnPopulateMesh(VertexHelper vh)
    {
        var artwork=Artwork;
        if(artwork!=null)
        {
            vh.Clear();var bounds=rectTransform.rect;float aspect=artwork.rect.width/artwork.rect.height;
            float height=Mathf.Min(bounds.height,bounds.width/aspect),width=height*aspect;
            Vector2 min=bounds.center-new Vector2(width,height)*.5f,max=bounds.center+new Vector2(width,height)*.5f;
            var uv=UnityEngine.Sprites.DataUtility.GetOuterUV(artwork);
            vh.AddVert(new Vector2(min.x,min.y),color,new Vector2(uv.x,uv.y));
            vh.AddVert(new Vector2(min.x,max.y),color,new Vector2(uv.x,uv.w));
            vh.AddVert(new Vector2(max.x,max.y),color,new Vector2(uv.z,uv.w));
            vh.AddVert(new Vector2(max.x,min.y),color,new Vector2(uv.z,uv.y));
            vh.AddTriangle(0,1,2);vh.AddTriangle(2,3,0);return;
        }
        vh.Clear();var r=rectTransform.rect;float s=Mathf.Min(r.width,r.height)*.88f;Vector2 c=r.center;
        Vector2 top=c+new Vector2(0,.46f)*s,left=c+new Vector2(-.43f,.23f)*s,right=c+new Vector2(.43f,.23f)*s;
        Vector2 middle=c,baseLeft=c+new Vector2(-.43f,-.26f)*s,baseRight=c+new Vector2(.43f,-.26f)*s,bottom=c+new Vector2(0,-.49f)*s;
        bool illustrated=UrbanVisualTheme.Current!=null&&UrbanVisualTheme.Current.colorfulInterfaceIcons;
        Face(vh,top,right,middle,left,illustrated?new Color32(255,202,111,255):new Color32(255,242,193,255));
        Face(vh,left,middle,bottom,baseLeft,illustrated?new Color32(223,151,65,255):new Color32(229,211,160,255));
        Face(vh,middle,right,baseRight,bottom,illustrated?new Color32(191,111,47,255):new Color32(208,187,137,255));
        Color ink=Color.black;float stroke=s*.055f;
        Edge(top,left);Edge(top,right);Edge(left,baseLeft);Edge(baseLeft,bottom);Edge(bottom,baseRight);Edge(baseRight,right);Edge(left,middle);Edge(middle,right);Edge(middle,bottom);
        Vector2 seam=Vector2.Lerp(top,right,.5f),seamEnd=Vector2.Lerp(left,middle,.5f);Edge(seam,seamEnd);
        if(illustrated)Face(vh,Vector2.Lerp(top,right,.44f),Vector2.Lerp(top,right,.60f),Vector2.Lerp(left,middle,.60f),Vector2.Lerp(left,middle,.44f),UrbanLinkPalette.Lime);
        void Edge(Vector2 a,Vector2 b){var n=new Vector2(-(b-a).y,(b-a).x).normalized*stroke*.5f;Face(vh,a-n,b-n,b+n,a+n,ink);}
    }
    static void Face(VertexHelper vh,Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color color)
    {int n=vh.currentVertCount;vh.AddVert(a,color,Vector2.zero);vh.AddVert(b,color,Vector2.zero);vh.AddVert(c,color,Vector2.zero);vh.AddVert(d,color,Vector2.zero);vh.AddTriangle(n,n+1,n+2);vh.AddTriangle(n,n+2,n+3);}
}
