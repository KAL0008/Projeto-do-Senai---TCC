using UnityEngine;using UnityEngine.UI;
[ExecuteAlways,RequireComponent(typeof(Image))]
public class UIGradient : BaseMeshEffect {
 public Color topColor=new Color32(41,17,140,255),bottomColor=new Color32(22,13,53,255);
 protected override void OnEnable(){base.OnEnable();UrbanSurfaceCoordinates.Enable(GetComponent<Graphic>()?.canvas);}
 public override void ModifyMesh(VertexHelper mesh){if(IsActive())UrbanSurfaceCoordinates.Apply(mesh,((RectTransform)transform).rect);}
 void LateUpdate(){var image=GetComponent<Image>();var sprite=SpriteArt.Get("gradient-"+ColorUtility.ToHtmlStringRGBA(topColor)+ColorUtility.ToHtmlStringRGBA(bottomColor));if(sprite!=null){image.sprite=sprite;image.type=Image.Type.Simple;image.color=Color.white;if(UrbanLinkPalette.SurfaceMaterial!=null)image.material=UrbanLinkPalette.SurfaceMaterial;}}
}
