using UnityEngine;
using UnityEngine.UI;

// Passagem comum que liga a praça à calçada por uma abertura entre as edificações.
[RequireComponent(typeof(CanvasRenderer))]
public sealed class CityCourtyardWalk : MaskableGraphic
{
    Sprite pavement;float left,right;bool north,south;
    public override Texture mainTexture=>pavement!=null?pavement.texture:Texture2D.whiteTexture;
    public void Configure(Sprite sprite,float start,float end,bool up,bool down)
    {CityPavementUv.Apply(this);raycastTarget=false;if(pavement==sprite&&left==start&&right==end&&north==up&&south==down)return;pavement=sprite;left=start;right=end;north=up;south=down;SetAllDirty();}
    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();if(pavement==null)return;
        var rect=rectTransform.rect;float size=Mathf.Min(rect.width,rect.height);var uv=UnityEngine.Sprites.DataUtility.GetOuterUV(pavement);
        Quad(left,-.065f,right,.065f);
        if(north)Quad(-.065f,.065f,.065f,.5f);
        if(south)Quad(-.065f,-.5f,.065f,-.065f);
        void Quad(float x0,float y0,float x1,float y1)
        {
            int i=mesh.currentVertCount;
            mesh.AddVert(rect.center+new Vector2(x0,y0)*size,Color.white,new Vector2(uv.x,uv.y));
            mesh.AddVert(rect.center+new Vector2(x1,y0)*size,Color.white,new Vector2(uv.z,uv.y));
            mesh.AddVert(rect.center+new Vector2(x1,y1)*size,Color.white,new Vector2(uv.z,uv.w));
            mesh.AddVert(rect.center+new Vector2(x0,y1)*size,Color.white,new Vector2(uv.x,uv.w));
            mesh.AddTriangle(i,i+1,i+2);mesh.AddTriangle(i,i+2,i+3);
        }
    }
}
