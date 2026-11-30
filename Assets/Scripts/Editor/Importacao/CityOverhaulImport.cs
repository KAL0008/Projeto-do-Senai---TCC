using System;
using System.Linq;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using Object=UnityEngine.Object;

public static class CityOverhaulImport
{
    const string Folder="Assets/Art/City/CityOverhaul/";
    public static void RefreshVehicleAtlas()
    {
        var theme=AssetDatabase.LoadAssetAtPath<UrbanVisualTheme>("Assets/Resources/Icons/UrbanVisualTheme.asset");
        var vehicles=Atlas("Veiculos",3,4,"Veiculo",true);
        theme.vehiclesTop=vehicles.Take(3).ToArray();theme.vehiclesSide=vehicles.Skip(3).Take(3).ToArray();
        theme.cityBikeFrames=new[]{vehicles[0],vehicles[9],vehicles[10]};theme.recoveryTruck=vehicles[11];
        TrafficFleetImport.TryAssign(theme);EditorUtility.SetDirty(theme);AssetDatabase.SaveAssets();
    }
    public static void Apply()
    {
        AssetDatabase.Refresh();
        var theme=AssetDatabase.LoadAssetAtPath<UrbanVisualTheme>("Assets/Resources/Icons/UrbanVisualTheme.asset");
        theme.cityLotsSouth=Atlas("Lotes_S",4,5,"Lote",false);
        theme.cityLotsEast=Atlas("Lotes_E",4,5,"Lote",false);
        theme.cityLotsNorth=Atlas("Lotes_N",4,5,"Lote",false);
        theme.cityLotsWest=Atlas("Lotes_W",4,5,"Lote",false);
        UrbanDistrictImport.AssignServices(theme);
        var vehicles=Atlas("Veiculos",3,4,"Veiculo",true);
        theme.vehiclesTop=vehicles.Take(3).ToArray();theme.vehiclesSide=vehicles.Skip(3).Take(3).ToArray();theme.reverseVanTop=false;
        theme.trafficCars=vehicles.Skip(6).Take(3).ToArray();theme.recoveryTruck=vehicles[11];theme.cityBikeFrames=new[]{vehicles[0],vehicles[9],vehicles[10]};
        TrafficFleetImport.TryAssign(theme);
        var terrain=Atlas("Terrenos",2,2,"Terreno",false);theme.cityGrass=terrain[0];theme.cityConcrete=terrain[2];theme.cityPavers=terrain[3];theme.cityGrassTint=Color.white;
        theme.cityCrosswalk=Crosswalk();theme.cityLaneDash=AssetDatabase.LoadAllAssetsAtPath(Folder+"Ruas.png").OfType<Sprite>().First(s=>s.name=="TracoCentral");
        theme.cityRoadMaterial=Material("CityRoad","UrbanLink/UI/Illustrated Road");theme.cityRoadMaterial.SetTexture("_TerrainTex",AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"Terrenos.png"));
        theme.cityCrosswalkMaterial=Material("CityCrosswalk","UrbanLink/UI/Illustrated Road Paint");
        theme.neighborhood=theme.cityLotsSouth;theme.neighborhoodEast=theme.cityLotsEast;theme.neighborhoodNorth=theme.cityLotsNorth;theme.neighborhoodWest=theme.cityLotsWest;
        theme.distributionCenterViews=new[]{theme.cityServicesSouth[0],theme.cityServicesEast[0],theme.cityServicesNorth[0],theme.cityServicesWest[0]};
        theme.workshopViews=new[]{theme.cityServicesSouth[1],theme.cityServicesEast[1],theme.cityServicesNorth[1],theme.cityServicesWest[1]};
        theme.fuelStationViews=new[]{theme.cityServicesSouth[2],theme.cityServicesEast[2],theme.cityServicesNorth[2],theme.cityServicesWest[2]};
        theme.distributionCenter=theme.distributionCenterViews[0];theme.workshop=theme.workshopViews[0];theme.fuelStation=theme.fuelStationViews[0];
        theme.lotGroundStyles=Array.Empty<UrbanVisualTheme.LotGroundStyle>();theme.useCityOverhaul=true;
        EditorUtility.SetDirty(theme.cityRoadMaterial);EditorUtility.SetDirty(theme);AssetDatabase.SaveAssets();
        Debug.Log("City overhaul: 80 neighborhood views, 16 service views, 12 vehicle sprites and imported terrain textures linked.");
        EditorApplication.Exit(0);
    }
    static Material Material(string name,string shader)
    {
        string path=Folder+name+".mat";var value=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(value==null){value=new Material(Shader.Find(shader));AssetDatabase.CreateAsset(value,path);}return value;
    }
    static TextureImporter Prepare(string file,bool readable)
    {
        var path=Folder+file+".png";AssetDatabase.ImportAsset(path);var importer=(TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Multiple;importer.alphaIsTransparency=true;
        importer.mipmapEnabled=false;importer.npotScale=TextureImporterNPOTScale.None;importer.filterMode=FilterMode.Bilinear;importer.wrapMode=TextureWrapMode.Clamp;
        importer.textureCompression=TextureImporterCompression.Uncompressed;importer.maxTextureSize=2048;importer.isReadable=readable;importer.SaveAndReimport();return importer;
    }
    static Sprite[] Atlas(string file,int columns,int rows,string prefix,bool trim)
    {
        bool isolated=file!="Terrenos";
        var importer=Prepare(file,isolated);importer.GetSourceTextureWidthAndHeight(out int width,out int height);Color32[] pixels=isolated?AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+file+".png").GetPixels32():null;
        var xs=Dividers(width,columns,q=>{int count=0;for(int y=0;y<height;y++)if(pixels[y*width+q].a>64)count++;return count;},isolated);
        var ys=Dividers(height,rows,q=>{int count=0;for(int x=0;x<width;x++)if(pixels[(height-1-q)*width+x].a>64)count++;return count;},isolated);
        var cells=new Rect[columns*rows];
        var rectangles=new Rect[columns*rows];
        for(int i=0;i<rectangles.Length;i++)
        {
            int x0=xs[i%columns],x1=xs[i%columns+1];
            int y0=height-ys[i/columns+1],y1=height-ys[i/columns];
            var rect=new Rect(x0,y0,x1-x0,y1-y0);cells[i]=rect;
            if(isolated)
            {
                int left=x1,right=x0,bottom=y1,top=y0;
                for(int y=y0;y<y1;y++)for(int x=x0;x<x1;x++)if(pixels[y*width+x].a>64){left=Math.Min(left,x);right=Math.Max(right,x+1);bottom=Math.Min(bottom,y);top=Math.Max(top,y+1);}
                int pad=4;left=Math.Max(x0,left-pad);right=Math.Min(x1,right+pad);bottom=Math.Max(y0,bottom-pad);top=Math.Min(y1,top+pad);
                rect=new Rect(left,bottom,right-left,top-bottom);
            }
            if(!isolated)rect=Rect.MinMaxRect(rect.xMin+2,rect.yMin+2,rect.xMax-2,rect.yMax-2);
            rectangles[i]=rect;
        }
        // Bike animation shares one identical local bounding box, preventing frame-to-frame scale jumps.
        if(trim&&rectangles.Length==12)
        {
            float w=new[]{0,9,10}.Max(i=>rectangles[i].width),h=new[]{0,9,10}.Max(i=>rectangles[i].height);
            foreach(int i in new[]{0,9,10}){var c=cells[i];float cx=Mathf.Clamp(rectangles[i].center.x,c.xMin+w*.5f,c.xMax-w*.5f),cy=Mathf.Clamp(rectangles[i].center.y,c.yMin+h*.5f,c.yMax-h*.5f);rectangles[i]=new Rect(Mathf.Round(cx-w*.5f),Mathf.Round(cy-h*.5f),Mathf.Round(w),Mathf.Round(h));}
        }
        return Slice(importer,file,rectangles,Enumerable.Range(0,rectangles.Length).Select(i=>prefix+"_"+i.ToString("00")).ToArray());
    }
    static int[] Dividers(int length,int count,Func<int,int> projection,bool isolated)
    {
        var cuts=new int[count+1];cuts[count]=length;
        for(int i=1;i<count;i++)
        {
            int ideal=Mathf.RoundToInt(length*i/(float)count),best=ideal;float score=float.MaxValue;
            if(isolated)for(int q=Mathf.Max(cuts[i-1]+2,ideal-Mathf.RoundToInt(length/(float)count*.40f));q<Mathf.Min(length-1,ideal+Mathf.RoundToInt(length/(float)count*.40f));q++)
            {float candidate=projection(q)+Mathf.Abs(q-ideal)*.0001f;if(candidate<score){score=candidate;best=q;}}
            cuts[i]=best;
        }
        return cuts;
    }
    static Sprite Crosswalk()
    {
        var importer=Prepare("Ruas",false);importer.GetSourceTextureWidthAndHeight(out int w,out int h);
        float cellW=w/3f,cellH=h/2f;
        var rect=new Rect(Mathf.Round(cellW*.25f),Mathf.Round(h-cellH*1.23f),Mathf.Round(cellW*.51f),Mathf.Round(cellH*.10f));
        return Slice(importer,"Ruas",new[]{rect,new Rect(224,945,8,57)},new[]{"FaixaDePedestres","TracoCentral"})[0];
    }
    static Sprite[] Slice(TextureImporter importer,string file,Rect[] rectangles,string[] names)
    {
        string path=Folder+file+".png";var factories=new SpriteDataProviderFactories();factories.Init();var provider=factories.GetSpriteEditorDataProviderFromObject(importer);provider.InitSpriteEditorDataProvider();
        var list=rectangles.Select((r,i)=>new SpriteRect{name=names[i],rect=r,pivot=Vector2.one*.5f,alignment=SpriteAlignment.Center,spriteID=new GUID(Hash128.Compute(path+"/"+names[i]).ToString())}).ToArray();
        provider.SetSpriteRects(list);provider.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(list.Select(t=>new SpriteNameFileIdPair(t.name,t.spriteID)));provider.Apply();importer.isReadable=false;importer.SaveAndReimport();
        var all=AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToArray();return names.Select(n=>all.Single(s=>s.name==n)).ToArray();
    }
}

