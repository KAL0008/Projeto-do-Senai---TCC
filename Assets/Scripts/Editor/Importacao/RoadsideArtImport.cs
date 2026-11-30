using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;
public static class RoadsideArtImport
{
    public static void Apply()
    {
        const string path="Assets/Resources/Icons/ConeUrbano.png";AssetDatabase.ImportAsset(path);
        var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Multiple;
        importer.alphaIsTransparency=true;importer.isReadable=true;importer.mipmapEnabled=false;importer.npotScale=TextureImporterNPOTScale.None;
        importer.maxTextureSize=2048;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.filterMode=FilterMode.Bilinear;importer.SaveAndReimport();
        var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(path);var pixels=texture.GetPixels32();int left=texture.width,bottom=texture.height,right=0,top=0;
        for(int y=0;y<texture.height;y++)for(int x=0;x<texture.width;x++)if(pixels[y*texture.width+x].a>24){left=Mathf.Min(left,x);bottom=Mathf.Min(bottom,y);right=Mathf.Max(right,x);top=Mathf.Max(top,y);}
        var factories=new SpriteDataProviderFactories();factories.Init();var provider=factories.GetSpriteEditorDataProviderFromObject(importer);provider.InitSpriteEditorDataProvider();
        var id=new GUID(Hash128.Compute(path+"ConeUrbano").ToString());provider.SetSpriteRects(new[]{new SpriteRect{name="ConeUrbano",rect=new Rect(left,bottom,right-left+1,top-bottom+1),pivot=Vector2.one*.5f,alignment=SpriteAlignment.Center,spriteID=id}});
        provider.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(new[]{new SpriteNameFileIdPair("ConeUrbano",id)});
        provider.Apply();importer.isReadable=false;importer.maxTextureSize=1024;importer.SaveAndReimport();
        AssetDatabase.ImportAsset("Assets/Art/City/Natureza/NaturezaUrbana.png");
        AssetDatabase.ImportAsset("Assets/Art/City/CityOverhaul/ServicosUrbanos.png");
    }
}
