using System.Linq;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

public static class CityLifeImport
{
    const string Path="Assets/Art/City/VidaDaCidade/PedestresEOndulacoes.png";
    public static void Apply()
    {
        AssetDatabase.ImportAsset(Path);var importer=(TextureImporter)AssetImporter.GetAtPath(Path);
        importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Multiple;
        importer.alphaIsTransparency=true;importer.mipmapEnabled=false;importer.npotScale=TextureImporterNPOTScale.None;
        importer.filterMode=FilterMode.Bilinear;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.maxTextureSize=4096;
        importer.SaveAndReimport();var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(Path);
        var factories=new SpriteDataProviderFactories();factories.Init();var provider=factories.GetSpriteEditorDataProviderFromObject(importer);provider.InitSpriteEditorDataProvider();
        var previous=provider.GetSpriteRects();var rects=new SpriteRect[20];
        for(int i=0;i<20;i++)
        {
            int row=i/4,col=i%4;string name=row<4?"Pedestre_"+row+"_"+col:"Ondulacao_"+col;
            var old=previous.FirstOrDefault(r=>r.name==name);
            int x=col*texture.width/4,right=(col+1)*texture.width/4,y=(4-row)*texture.height/5,top=(5-row)*texture.height/5;
            rects[i]=new SpriteRect{name=name,rect=new Rect(x,y,right-x,top-y),alignment=SpriteAlignment.Center,
                pivot=Vector2.one*.5f,spriteID=old!=null?old.spriteID:GUID.Generate()};
        }
        provider.SetSpriteRects(rects);provider.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(rects.Select(r=>new SpriteNameFileIdPair(r.name,r.spriteID)));
        provider.Apply();importer.SaveAndReimport();var sprites=AssetDatabase.LoadAllAssetsAtPath(Path).OfType<Sprite>().ToArray();
        var theme=AssetDatabase.LoadAssetAtPath<UrbanVisualTheme>("Assets/Resources/Icons/UrbanVisualTheme.asset");
        theme.pedestrianFrames=sprites.Where(s=>s.name.StartsWith("Pedestre_")).OrderBy(s=>s.name).ToArray();
        theme.waterRippleFrames=sprites.Where(s=>s.name.StartsWith("Ondulacao_")).OrderBy(s=>s.name).ToArray();
        if(theme.pedestrianFrames.Length!=16||theme.waterRippleFrames.Length!=4)throw new System.InvalidOperationException("Quadros da cidade incompletos.");
        EditorUtility.SetDirty(theme);AssetDatabase.SaveAssets();
    }
}
