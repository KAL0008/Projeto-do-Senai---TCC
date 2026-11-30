using System.Linq;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;
public static class RoadPaintImport {
public static void Apply(){
const string path="Assets/Art/City/CityOverhaul/Ruas.png";
var importer=(TextureImporter)AssetImporter.GetAtPath(path);
var factories=new SpriteDataProviderFactories();factories.Init();var provider=factories.GetSpriteEditorDataProviderFromObject(importer);provider.InitSpriteEditorDataProvider();
var rects=provider.GetSpriteRects().ToList();if(!rects.Any(r=>r.name=="TracoCentral"))rects.Add(new SpriteRect{name="TracoCentral",rect=new Rect(224,945,8,57),alignment=SpriteAlignment.Center,pivot=Vector2.one*.5f,spriteID=GUID.Generate()});
provider.SetSpriteRects(rects.ToArray());var names=provider.GetDataProvider<ISpriteNameFileIdDataProvider>();names.SetNameFileIdPairs(rects.Select(r=>new SpriteNameFileIdPair(r.name,r.spriteID)));provider.Apply();importer.SaveAndReimport();
var theme=AssetDatabase.LoadAssetAtPath<UrbanVisualTheme>("Assets/Resources/Icons/UrbanVisualTheme.asset");theme.cityLaneDash=AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().First(s=>s.name=="TracoCentral");EditorUtility.SetDirty(theme);AssetDatabase.SaveAssets();
}
}
