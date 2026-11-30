using UnityEngine;using UnityEngine.UI;
[ExecuteAlways,RequireComponent(typeof(CanvasRenderer))]
public sealed class CenterSurface : Image {
 public bool casing;public float radius=14,border=1;
 public Color bottom=new Color32(25,18,43,255),top=new Color32(44,30,69,255),stroke=new Color32(105,77,148,255);
 string key;
 public Sprite illustration;
 protected override void OnEnable(){base.OnEnable();UrbanSurfaceCoordinates.Enable(canvas);}
 protected override void OnPopulateMesh(VertexHelper mesh){base.OnPopulateMesh(mesh);UrbanSurfaceCoordinates.Apply(mesh,rectTransform.rect);}
 // These colors identify existing artwork files. Their displayed colors come from the palette material.
 public static readonly Color SelectedArtworkStroke = new Color32(205, 240, 60, 255);
 void LateUpdate(){if(illustration!=null){if(material==UrbanLinkPalette.SurfaceMaterial)material=null;sprite=illustration;type=Type.Simple;preserveAspect=false;return;}var next=SpriteArt.SurfaceKey(casing,radius,border,bottom,top,stroke);if(key!=next||sprite==null){var artwork=SpriteArt.Get(next);if(artwork!=null)sprite=artwork;key=next;}if(UrbanLinkPalette.SurfaceMaterial!=null)material=UrbanLinkPalette.SurfaceMaterial;type=Type.Sliced;preserveAspect=false;}
}
