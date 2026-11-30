using UnityEngine;
using UnityEngine.UI;

// The existing rounded sprite still supplies the silhouette and pointer area.
[DisallowMultipleComponent]
public sealed class UrbanButtonBackground : BaseMeshEffect
{
    bool artworkPalette;
    public void UseArtworkPalette()
    {
        artworkPalette=true;
        if(graphic!=null)graphic.material=UrbanLinkPalette.SurfaceMaterial;
    }
    protected override void OnEnable()
    {
        base.OnEnable();
        UrbanSurfaceCoordinates.Enable(graphic!=null?graphic.canvas:null);
        if(graphic!=null)graphic.material=artworkPalette?UrbanLinkPalette.SurfaceMaterial:UrbanLinkPalette.GameplaySurfaceMaterial;
    }
    public override void ModifyMesh(VertexHelper mesh)
    {
        if(IsActive())UrbanSurfaceCoordinates.Apply(mesh,((RectTransform)transform).rect);
    }
}
