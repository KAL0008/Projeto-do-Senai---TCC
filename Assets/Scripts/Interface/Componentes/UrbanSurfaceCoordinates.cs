using UnityEngine;
using UnityEngine.UI;

// Coordinates use UI units, so the map details keep their scale on every panel.
public static class UrbanSurfaceCoordinates
{
    public static void Enable(Canvas canvas)
    {
        if(canvas!=null)canvas.additionalShaderChannels|=AdditionalCanvasShaderChannels.TexCoord1|AdditionalCanvasShaderChannels.TexCoord2;
    }
    public static void Apply(VertexHelper mesh,Rect rect)
    {
        if(rect.width<=0||rect.height<=0)return;
        var vertex=new UIVertex();
        for(int i=0;i<mesh.currentVertCount;i++)
        {
            mesh.PopulateUIVertex(ref vertex,i);
            vertex.uv1=new Vector4((vertex.position.x-rect.x)/rect.width,(vertex.position.y-rect.y)/rect.height,0,0);
            vertex.uv2=new Vector4(rect.width,rect.height,0,0);mesh.SetUIVertex(vertex,i);
        }
    }
}
