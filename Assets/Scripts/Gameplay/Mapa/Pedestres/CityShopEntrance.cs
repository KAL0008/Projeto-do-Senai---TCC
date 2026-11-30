using UnityEngine;
using UnityEngine.UI;

// Custom coordinates use the south-facing artwork. Defaults follow each illustrated entrance.
[DisallowMultipleComponent]
public sealed class CityShopEntrance : MonoBehaviour
{
    public bool customEntrance;
    public Vector2 normalizedDoor=new Vector2(.5f,.32f);
    [Min(.01f)] public float transitionSeconds=.25f;
    public bool showGizmos;
    // Rows follow south, east, north and west. Columns match lots 4, 5, 6, 7 and 10.
    static readonly Vector2[,] Doors =
    {
        { new Vector2(.487f,.378f), new Vector2(.518f,.378f), new Vector2(.498f,.312f), new Vector2(.498f,.325f), new Vector2(.474f,.282f) },
        { new Vector2(.787f,.396f), new Vector2(.791f,.366f), new Vector2(.790f,.330f), new Vector2(.751f,.312f), new Vector2(.770f,.397f) },
        { new Vector2(.511f,.677f), new Vector2(.487f,.676f), new Vector2(.498f,.693f), new Vector2(.492f,.671f), new Vector2(.504f,.789f) },
        { new Vector2(.292f,.419f), new Vector2(.227f,.430f), new Vector2(.276f,.435f), new Vector2(.277f,.458f), new Vector2(.245f,.459f) }
    };
    Image artwork;int turns;
    public void ConfigureUrban(Image image,int orientation)
    {
        artwork=image;turns=orientation;
        normalizedDoor=turns==0?new Vector2(.5f,.07f):turns==1?new Vector2(.90f,.16f):turns==2?new Vector2(.5f,.94f):new Vector2(.10f,.16f);
    }
    public void Configure(Image image,int orientation,int model)
    {
        artwork=image;turns=orientation;
        if(!customEntrance)normalizedDoor=Doors[turns,model==10?4:model-4];
    }
    public bool TryGetPoints(Transform map,float cell,out Vector2 approach,out Vector2 door)
    {
        approach=door=default;if(artwork==null||artwork.sprite==null)return false;
        var rect=artwork.rectTransform;float ratio=artwork.sprite.rect.width/artwork.sprite.rect.height;
        Vector2 dimensions=rect.rect.size;float aspect=dimensions.x/dimensions.y;
        if(ratio>aspect)dimensions.y=dimensions.x/ratio;else dimensions.x=dimensions.y*ratio;
        Vector2 artworkPoint=normalizedDoor-Vector2.one*.5f;
        if(customEntrance)artworkPoint=Quaternion.Euler(0,0,turns*90)*artworkPoint;
        door=map.InverseTransformPoint(rect.TransformPoint(rect.rect.center+Vector2.Scale(artworkPoint,dimensions)));
        Vector2 outward=Quaternion.Euler(0,0,turns*90)*Vector2.down;
        Vector2 center=map.InverseTransformPoint(transform.position),tangent=new Vector2(-outward.y,outward.x);
        approach=center+outward*cell*.5f+tangent*Vector2.Dot(door-center,tangent);
        return Vector2.Dot(approach-door,outward)>0&&Vector2.Distance(approach,door)<cell*.5f;
    }
#if UNITY_EDITOR
    void OnDrawGizmosSelected()
    {
        var cell=GetComponent<GridCell>();if(!showGizmos||cell==null||cell.Owner==null)return;
        var grid=cell.Owner;if(!TryGetPoints(grid.gridParent,grid.cellSize,out var a,out var b))return;
        Gizmos.color=Color.cyan;Gizmos.DrawLine(grid.gridParent.TransformPoint(a),grid.gridParent.TransformPoint(b));
        Gizmos.DrawWireSphere(grid.gridParent.TransformPoint(b),grid.cellSize*.035f*grid.gridParent.lossyScale.x);
    }
#endif
}
