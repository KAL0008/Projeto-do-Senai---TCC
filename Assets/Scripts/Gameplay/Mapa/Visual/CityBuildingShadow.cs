using UnityEngine;
using UnityEngine.UI;

// Sombra discreta de contato, sem um recorte opaco de terreno ao redor da casa.
[RequireComponent(typeof(CanvasRenderer))]
public sealed class CityBuildingShadow : MaskableGraphic
{
    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();var rect=rectTransform.rect;
        Vector2 center=rect.center+new Vector2(rect.width*.018f,-rect.height*.29f);
        const int segments=32,rings=8;
        for(int ring=0;ring<rings;ring++)
        {
            float inner=ring/(float)rings,outer=(ring+1f)/rings;
            Color innerColor=new Color(.10f,.13f,.08f,.22f*(1-inner)*(1-inner));
            Color outerColor=new Color(.10f,.13f,.08f,.22f*(1-outer)*(1-outer));
            for(int part=0;part<segments;part++)
            {
                float a=part*Mathf.PI*2/segments,b=(part+1)*Mathf.PI*2/segments;
                Vector2 p=new Vector2(Mathf.Cos(a)*rect.width*.54f,Mathf.Sin(a)*rect.height*.20f);
                Vector2 q=new Vector2(Mathf.Cos(b)*rect.width*.54f,Mathf.Sin(b)*rect.height*.20f);
                int index=mesh.currentVertCount;
                mesh.AddVert(center+p*inner,innerColor,Vector2.zero);mesh.AddVert(center+q*inner,innerColor,Vector2.zero);
                mesh.AddVert(center+q*outer,outerColor,Vector2.zero);mesh.AddVert(center+p*outer,outerColor,Vector2.zero);
                mesh.AddTriangle(index,index+1,index+2);mesh.AddTriangle(index,index+2,index+3);
            }
        }
    }
}
