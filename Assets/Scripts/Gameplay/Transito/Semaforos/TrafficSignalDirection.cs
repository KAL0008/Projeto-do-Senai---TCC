using UnityEngine;
using UnityEngine.UI;

// A painted road arrow identifies the controlled approach without a floating dot.
[RequireComponent(typeof(CanvasRenderer))]
public sealed class TrafficSignalDirection : MaskableGraphic
{
    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();float w=rectTransform.rect.width,h=rectTransform.rect.height;
        var points=new[]{new Vector2(-w*.16f,-h*.48f),new Vector2(w*.16f,-h*.48f),new Vector2(w*.16f,h*.03f),new Vector2(w*.45f,-h*.10f),new Vector2(0,h*.48f),new Vector2(-w*.45f,-h*.10f),new Vector2(-w*.16f,h*.03f)};
        for(int i=0;i<points.Length;i++)mesh.AddVert(points[i],new Color32(244,244,233,210),Vector2.zero);
        mesh.AddTriangle(0,1,2);mesh.AddTriangle(0,2,6);mesh.AddTriangle(6,2,4);mesh.AddTriangle(2,3,4);mesh.AddTriangle(4,5,6);
    }
}
