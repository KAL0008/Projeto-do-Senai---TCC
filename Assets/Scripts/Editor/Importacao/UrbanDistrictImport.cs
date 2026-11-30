using System;
using System.Linq;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

public static class UrbanDistrictImport
{
    const string Path="Assets/Art/City/CityOverhaul/ServicosUrbanos.png";
    public static void Apply()
    {
        var theme=AssetDatabase.LoadAssetAtPath<UrbanVisualTheme>("Assets/Resources/Icons/UrbanVisualTheme.asset");
        AssignServices(theme);NatureAtlasImport.Apply();theme.cityUrbanPlazas=true;
        EditorUtility.SetDirty(theme);AssetDatabase.SaveAssets();
    }
    public static void AssignServices(UrbanVisualTheme theme)
    {
        AssetDatabase.ImportAsset(Path);
        var importer=(TextureImporter)AssetImporter.GetAtPath(Path);
        if(importer==null)throw new InvalidOperationException("Atlas dos serviços urbanos ausente.");
        if(importer.userData!="UrbanServices1")
        {
            importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Multiple;
            importer.alphaIsTransparency=true;importer.isReadable=true;importer.mipmapEnabled=false;
            importer.maxTextureSize=2048;importer.npotScale=TextureImporterNPOTScale.None;
            importer.textureCompression=TextureImporterCompression.Uncompressed;importer.filterMode=FilterMode.Bilinear;importer.SaveAndReimport();
            var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(Path);var pixels=texture.GetPixels32();
            var factories=new SpriteDataProviderFactories();factories.Init();
            var provider=factories.GetSpriteEditorDataProviderFromObject(importer);provider.InitSpriteEditorDataProvider();
            var rects=new SpriteRect[12];
            for(int turn=0;turn<4;turn++)for(int model=0;model<3;model++)
            {
                int sx=model*texture.width/3,ex=(model+1)*texture.width/3,sy=(3-turn)*texture.height/4,ey=(4-turn)*texture.height/4;
                int xmin=ex,ymin=ey,xmax=sx,ymax=sy;
                for(int y=sy;y<ey;y++)for(int x=sx;x<ex;x++)if(pixels[y*texture.width+x].a>35)
                {xmin=Math.Min(xmin,x);xmax=Math.Max(xmax,x);ymin=Math.Min(ymin,y);ymax=Math.Max(ymax,y);}
                if(xmax<xmin||ymax<ymin)throw new InvalidOperationException("Serviço vazio no atlas.");
                xmin=Math.Max(sx,xmin-3);ymin=Math.Max(sy,ymin-3);xmax=Math.Min(ex-1,xmax+3);ymax=Math.Min(ey-1,ymax+3);
                string name="ServicoUrbano_"+turn+"_"+model;
                rects[turn*3+model]=new SpriteRect{name=name,rect=new Rect(xmin,ymin,xmax-xmin+1,ymax-ymin+1),pivot=Vector2.one*.5f,alignment=SpriteAlignment.Center,spriteID=new GUID(Hash128.Compute(Path+name).ToString())};
            }
            provider.SetSpriteRects(rects);provider.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(rects.Select(r=>new SpriteNameFileIdPair(r.name,r.spriteID)));
            provider.Apply();importer.isReadable=false;importer.userData="UrbanServices1";importer.SaveAndReimport();
        }
        var sprites=AssetDatabase.LoadAllAssetsAtPath(Path).OfType<Sprite>().OrderBy(s=>s.name).ToArray();
        if(sprites.Length!=12)throw new InvalidOperationException("Esperados doze serviços direcionais.");
        theme.cityServicesSouth=sprites.Take(3).ToArray();theme.cityServicesEast=sprites.Skip(3).Take(3).ToArray();
        theme.cityServicesNorth=sprites.Skip(6).Take(3).ToArray();theme.cityServicesWest=sprites.Skip(9).Take(3).ToArray();
        theme.distributionCenterViews=new[]{sprites[0],sprites[3],sprites[6],sprites[9]};
        theme.workshopViews=new[]{sprites[1],sprites[4],sprites[7],sprites[10]};
        theme.fuelStationViews=new[]{sprites[2],sprites[5],sprites[8],sprites[11]};
        theme.distributionCenter=sprites[0];theme.workshop=sprites[1];theme.fuelStation=sprites[2];
        EditorUtility.SetDirty(theme);AssetDatabase.SaveAssets();
    }
}
