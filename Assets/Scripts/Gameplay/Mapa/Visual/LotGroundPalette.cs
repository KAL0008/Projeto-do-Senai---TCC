using UnityEngine;
public static class LotGroundPalette {
 public static Color GrassColor=>UrbanVisualTheme.Current!=null?UrbanVisualTheme.Current.lotGrassColor:new Color32(88,116,70,255);
 public static void PrepareCanvas(Canvas canvas){}
 public static Material MaterialFor(Sprite sprite)=>null;
}
