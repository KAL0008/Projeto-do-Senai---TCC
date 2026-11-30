using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

public static class CityServiceArtImport
{
    const string Path="Assets/Art/City/VidaDaCidade/ComercioEPontos.png";
    public static void Apply()
    {
        AssetDatabase.ImportAsset(Path);var importer=(TextureImporter)AssetImporter.GetAtPath(Path);
        importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Multiple;
        importer.alphaIsTransparency=true;importer.mipmapEnabled=false;importer.npotScale=TextureImporterNPOTScale.None;
        importer.filterMode=FilterMode.Bilinear;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.maxTextureSize=4096;
        importer.SaveAndReimport();var factories=new SpriteDataProviderFactories();factories.Init();
        var provider=factories.GetSpriteEditorDataProviderFromObject(importer);provider.InitSpriteEditorDataProvider();var previous=provider.GetSpriteRects();
        var texture=new Texture2D(2,2,TextureFormat.RGBA32,false);ImageConversion.LoadImage(texture,File.ReadAllBytes(Path));var pixels=texture.GetPixels32();
        string[] names={"PontoDeOnibus","Abrigo","Encomendas","PlacaDaLoja"};var rects=new SpriteRect[4];
        for(int i=0;i<4;i++)
        {
            int left=i%2*texture.width/2,right=(i%2+1)*texture.width/2,bottom=(1-i/2)*texture.height/2,top=(2-i/2)*texture.height/2;
            int minX=right,maxX=left,minY=top,maxY=bottom;
            for(int y=bottom;y<top;y++)for(int x=left;x<right;x++)if(pixels[y*texture.width+x].a>40){minX=Mathf.Min(minX,x);maxX=Mathf.Max(maxX,x);minY=Mathf.Min(minY,y);maxY=Mathf.Max(maxY,y);}
            var old=previous.FirstOrDefault(r=>r.name==names[i]);
            rects[i]=new SpriteRect{name=names[i],rect=new Rect(minX,minY,maxX-minX+1,maxY-minY+1),alignment=SpriteAlignment.Center,pivot=Vector2.one*.5f,spriteID=old!=null?old.spriteID:GUID.Generate()};
        }
        Object.DestroyImmediate(texture);provider.SetSpriteRects(rects);provider.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(rects.Select(r=>new SpriteNameFileIdPair(r.name,r.spriteID)));
        provider.Apply();importer.SaveAndReimport();var sprites=AssetDatabase.LoadAllAssetsAtPath(Path).OfType<Sprite>().ToArray();
        var theme=AssetDatabase.LoadAssetAtPath<UrbanVisualTheme>("Assets/Resources/Icons/UrbanVisualTheme.asset");
        theme.busStopSign=sprites.Single(s=>s.name==names[0]);theme.busShelter=sprites.Single(s=>s.name==names[1]);
        theme.shopParcels=sprites.Single(s=>s.name==names[2]);theme.shopSign=sprites.Single(s=>s.name==names[3]);EditorUtility.SetDirty(theme);AssetDatabase.SaveAssets();
    }
}
