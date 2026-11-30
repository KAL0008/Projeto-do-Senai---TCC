using System.Linq;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

public static class NatureAtlasImport
{
    const string Path="Assets/Art/City/Natureza/NaturezaUrbana.png";
    static readonly string[] Names={"Praca","Estacionamento","PatioLogistico","PassagemComercial","Bicicletario","FonteUrbana","Quadra","PatioDeTransporte"};
    public static void Apply()
    {
        AssetDatabase.ImportAsset(Path);
        var importer=(TextureImporter)AssetImporter.GetAtPath(Path);
        importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Multiple;
        importer.alphaIsTransparency=true;importer.mipmapEnabled=false;
        importer.npotScale=TextureImporterNPOTScale.None;importer.filterMode=FilterMode.Bilinear;
        importer.textureCompression=TextureImporterCompression.Uncompressed;importer.maxTextureSize=4096;
        importer.SaveAndReimport();
        var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(Path);
        var factories=new SpriteDataProviderFactories();factories.Init();
        var provider=factories.GetSpriteEditorDataProviderFromObject(importer);provider.InitSpriteEditorDataProvider();
        var previous=provider.GetSpriteRects();var rects=new SpriteRect[8];
        for(int i=0;i<8;i++)
        {
            int x=i%4,y=1-i/4;string name="Urbano_"+i.ToString("00")+"_"+Names[i];
            var old=previous.FirstOrDefault(r=>r.name==name)??previous.FirstOrDefault(r=>r.name.StartsWith("Natureza_"+i.ToString("00")+"_"));
            rects[i]=new SpriteRect{name=name,rect=new Rect(x*texture.width/4,y*texture.height/2,texture.width/4,texture.height/2),
                alignment=SpriteAlignment.Center,pivot=Vector2.one*.5f,spriteID=old!=null?old.spriteID:GUID.Generate()};
        }
        provider.SetSpriteRects(rects);provider.GetDataProvider<ISpriteNameFileIdDataProvider>()
            .SetNameFileIdPairs(rects.Select(r=>new SpriteNameFileIdPair(r.name,r.spriteID)));
        provider.Apply();importer.SaveAndReimport();
        var theme=AssetDatabase.LoadAssetAtPath<UrbanVisualTheme>("Assets/Resources/Icons/UrbanVisualTheme.asset");
        theme.cityNature=AssetDatabase.LoadAllAssetsAtPath(Path).OfType<Sprite>().OrderBy(s=>s.name).ToArray();
        if(theme.cityNature.Length!=8)throw new System.InvalidOperationException("O atlas deve conter oito espaços urbanos.");
        theme.cityUrbanPlazas=true;
        EditorUtility.SetDirty(theme);AssetDatabase.SaveAssets();
    }
}
