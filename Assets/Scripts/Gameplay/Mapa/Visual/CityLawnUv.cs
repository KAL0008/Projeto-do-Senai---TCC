using UnityEngine;
using UnityEngine.UI;

// Coordenadas contínuas do gramado entre lotes; evita quadrados repetidos em cada casa.
[DisallowMultipleComponent]
public sealed class CityLawnUv : BaseMeshEffect
{
    int row,column;
    public void Configure(int r,int c){if(row==r&&column==c)return;row=r;column=c;graphic.SetVerticesDirty();}
    public override void ModifyMesh(VertexHelper vh)
    {
        if(!IsActive()||!(graphic is Image image)||image.sprite!=UrbanVisualTheme.Current.cityGrass)return;
        Rect r=((RectTransform)transform).rect;if(r.width<=0||r.height<=0)return;
        var vertex=new UIVertex();
        for(int i=0;i<vh.currentVertCount;i++)
        {
            vh.PopulateUIVertex(ref vertex,i);
            vertex.uv0=new Vector2((column+(vertex.position.x-r.xMin)/r.width)*.65f,(row+(vertex.position.y-r.yMin)/r.height)*.65f);
            vh.SetUIVertex(vertex,i);
        }
    }
}

