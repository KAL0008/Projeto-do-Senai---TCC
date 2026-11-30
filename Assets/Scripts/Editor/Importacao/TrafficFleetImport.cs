using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

public static class TrafficFleetImport
{
    const string Path = "Assets/Art/City/TrafficFleet/VeiculosUrbanos.png";
    public static void Apply()
    {
        AssetDatabase.ImportAsset(Path);
        var importer=(TextureImporter)AssetImporter.GetAtPath(Path);
        importer.textureType=TextureImporterType.Sprite;
        importer.spriteImportMode=SpriteImportMode.Multiple;
        importer.alphaIsTransparency=true;
        importer.mipmapEnabled=false;
        importer.npotScale=TextureImporterNPOTScale.None;
        importer.filterMode=FilterMode.Bilinear;
        importer.textureCompression=TextureImporterCompression.Uncompressed;
        importer.maxTextureSize=4096;
        importer.SaveAndReimport();
        var factories=new SpriteDataProviderFactories();factories.Init();
        var provider=factories.GetSpriteEditorDataProviderFromObject(importer);
        provider.InitSpriteEditorDataProvider();
        var previous=provider.GetSpriteRects();
        var texture=new Texture2D(2,2,TextureFormat.RGBA32,false);
        ImageConversion.LoadImage(texture,File.ReadAllBytes(Path));
        var pixels=texture.GetPixels32();
        var rects=new SpriteRect[TrafficFleetCatalog.Count];
        for(int i=0;i<rects.Length;i++)
        {
            int col=i%4,row=i/4;
            int left=col*texture.width/4,right=(col+1)*texture.width/4;
            int bottom=(2-row)*texture.height/3,top=(3-row)*texture.height/3;
            int minX=right,minY=top,maxX=left,maxY=bottom;
            for(int y=bottom;y<top;y++)for(int x=left;x<right;x++)
                if(pixels[y*texture.width+x].a>32)
                {minX=Mathf.Min(minX,x);minY=Mathf.Min(minY,y);maxX=Mathf.Max(maxX,x);maxY=Mathf.Max(maxY,y);}
            if(maxX<=minX||maxY<=minY)throw new System.InvalidOperationException("Veículo ausente no atlas: "+i);
            minX=Mathf.Max(left,minX-2);minY=Mathf.Max(bottom,minY-2);
            maxX=Mathf.Min(right-1,maxX+2);maxY=Mathf.Min(top-1,maxY+2);
            string name=TrafficFleetCatalog.SpriteName(i);
            var existing=previous.FirstOrDefault(p=>p.name==name);
            rects[i]=new SpriteRect{name=name,rect=new Rect(minX,minY,maxX-minX+1,maxY-minY+1),
                alignment=SpriteAlignment.Center,pivot=Vector2.one*.5f,
                spriteID=existing!=null?existing.spriteID:GUID.Generate()};
        }
        Object.DestroyImmediate(texture);
        provider.SetSpriteRects(rects);
        provider.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(
            rects.Select(r=>new SpriteNameFileIdPair(r.name,r.spriteID)));
        provider.Apply();importer.SaveAndReimport();
        var theme=AssetDatabase.LoadAssetAtPath<UrbanVisualTheme>("Assets/Resources/Icons/UrbanVisualTheme.asset");
        if(theme==null)throw new System.InvalidOperationException("Tema visual não encontrado.");
        TryAssign(theme);EditorUtility.SetDirty(theme);AssetDatabase.SaveAssets();
    }

    public static bool TryAssign(UrbanVisualTheme theme)
    {
        var sprites=AssetDatabase.LoadAllAssetsAtPath(Path).OfType<Sprite>().ToArray();
        if(sprites.Length!=TrafficFleetCatalog.Count)return false;
        var ordered=new Sprite[TrafficFleetCatalog.Count];
        for(int i=0;i<ordered.Length;i++)
        {
            ordered[i]=sprites.FirstOrDefault(s=>s.name==TrafficFleetCatalog.SpriteName(i));
            if(ordered[i]==null)return false;
        }
        theme.trafficCars=ordered;return true;
    }
}
