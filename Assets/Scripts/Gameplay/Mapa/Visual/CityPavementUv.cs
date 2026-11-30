using UnityEngine;
using UnityEngine.UI;

// A mesma origem e escala da calçada mantêm o piso contínuo entre os lotes.
[DisallowMultipleComponent]
public sealed class CityPavementUv : BaseMeshEffect
{
    GridManager owner;
    public static void Apply(Graphic target,GridManager grid=null)
    {
        target.material=CityCellIllustration.RoadMaterial(32);
        var effect=target.GetComponent<CityPavementUv>()??target.gameObject.AddComponent<CityPavementUv>();
        if(grid!=null)effect.owner=grid;
        target.SetVerticesDirty();
    }
    public override void ModifyMesh(VertexHelper mesh)
    {
        if(!IsActive())return;
        var cell=owner==null?GetComponentInParent<GridCell>():null;var grid=owner!=null?owner:cell!=null?cell.Owner:null;
        if(grid==null||grid.gridParent==null||grid.cellSize<=0)return;
        var vertex=new UIVertex();
        for(int i=0;i<mesh.currentVertCount;i++)
        {
            mesh.PopulateUIVertex(ref vertex,i);
            var point=grid.gridParent.InverseTransformPoint(transform.TransformPoint(vertex.position));
            vertex.uv0=new Vector2((point.x/grid.cellSize+(grid.columns+2)*.5f)*2.5f,
                (point.y/grid.cellSize+(grid.rows+2)*.5f)*2.5f);
            mesh.SetUIVertex(vertex,i);
        }
    }
}
