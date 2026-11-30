using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public static class CityUrbanImport
{
    public static void ApplyProject()
    {
        var theme=AssetDatabase.LoadAssetAtPath<UrbanVisualTheme>("Assets/Resources/Icons/UrbanVisualTheme.asset");
        var buildings=new Sprite[CityUrbanCatalog.ModelCount*4];
        Import("EdificiosResidenciais",0,buildings);Import("EdificiosComerciais",6,buildings);Import("EdificiosDiversos",12,buildings);
        theme.cityUrbanBuildings=buildings;EditorUtility.SetDirty(theme);AssetDatabase.SaveAssets();
        foreach(string scene in new[]{"Game","Tutorial"})
        {
            var opened=EditorSceneManager.OpenScene("Assets/Scenes/"+scene+".unity");
            var driver=UnityEngine.Object.FindAnyObjectByType<ManualVehicleController>();
            var tabs=UnityEngine.Object.FindAnyObjectByType<TabletTabsController>(FindObjectsInactive.Include);
            if(driver==null||driver.modeButton==null||tabs==null)throw new InvalidOperationException("Não foi possível localizar a configuração de direção em "+scene);
            var page=tabs.GetPage(1).transform;var content=page.Find("ConteudoDaFrota");
            if(content==null)
            {
                var prior=new List<Transform>();foreach(Transform child in page)if(child!=driver.modeButton.transform)prior.Add(child);
                var root=new GameObject("ConteudoDaFrota",typeof(RectTransform));root.layer=page.gameObject.layer;root.transform.SetParent(page,false);
                var rect=(RectTransform)root.transform;rect.anchorMin=new Vector2(0,.13f);rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;
                foreach(var child in prior)child.SetParent(rect,false);content=rect;
            }
            var mode=driver.modeButton;mode.transform.SetParent(page,false);
            var serializedDriver=new SerializedObject(driver);serializedDriver.FindProperty("manualModeText").stringValue="Usar automático";serializedDriver.FindProperty("automaticModeText").stringValue="Usar manual";serializedDriver.ApplyModifiedPropertiesWithoutUndo();
            var modeRect=(RectTransform)mode.transform;modeRect.anchorMin=new Vector2(.18f,.025f);modeRect.anchorMax=new Vector2(.82f,.095f);modeRect.offsetMin=modeRect.offsetMax=Vector2.zero;modeRect.localScale=Vector3.one;
            mode.gameObject.SetActive(true);mode.navigation=new Navigation{mode=Navigation.Mode.None};
            var label=mode.GetComponentInChildren<TMP_Text>(true);label.enableAutoSizing=true;label.fontSizeMin=13;label.fontSizeMax=22;label.margin=new Vector4(16,4,16,4);
            label.text="AUTOMÁTICO · Usar manual";
            EditorSceneManager.MarkSceneDirty(opened);EditorSceneManager.SaveScene(opened);
        }
        EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity");
    }
    static void Import(string name,int modelOffset,Sprite[] destination)
    {
        string path="Assets/Art/City/CityOverhaul/"+name+".png";
        AssetDatabase.ImportAsset(path);var importer=(TextureImporter)AssetImporter.GetAtPath(path);
        if(importer.userData!="UrbanDiversity2")
        {
            importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Multiple;importer.alphaIsTransparency=true;
            importer.isReadable=true;importer.mipmapEnabled=false;importer.maxTextureSize=2048;importer.npotScale=TextureImporterNPOTScale.None;
            importer.filterMode=FilterMode.Bilinear;importer.textureCompression=TextureImporterCompression.CompressedHQ;importer.SaveAndReimport();
            var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(path);var pixels=texture.GetPixels32();
            var components=BuildingBounds(pixels,texture.width,texture.height);
            var factories=new SpriteDataProviderFactories();factories.Init();var provider=factories.GetSpriteEditorDataProviderFromObject(importer);provider.InitSpriteEditorDataProvider();
            var rects=new SpriteRect[24];var pairs=new List<SpriteNameFileIdPair>();
            for(int turns=0;turns<4;turns++)for(int model=0;model<6;model++)
            {
                int row=turns==1?2:turns==2?1:turns;
                int sx=model*texture.width/6,ex=(model+1)*texture.width/6;
                var bounds=components[row,model];int xmin=bounds.xMin,ymin=bounds.yMin,xmax=bounds.xMax-1,ymax=bounds.yMax-1;
                if(xmax<=xmin||ymax<=ymin)throw new InvalidOperationException("Edifício vazio: "+name+" "+model+"/"+turns);
                xmin=Math.Max(sx,xmin-3);ymin=Math.Max(0,ymin-3);xmax=Math.Min(ex-1,xmax+3);ymax=Math.Min(texture.height-1,ymax+3);
                string spriteName=$"Urbano_{turns}_{model+modelOffset}";var id=new GUID(Hash128.Compute(path+spriteName).ToString());
                rects[turns*6+model]=new SpriteRect{name=spriteName,rect=new Rect(xmin,ymin,xmax-xmin+1,ymax-ymin+1),pivot=Vector2.one*.5f,alignment=SpriteAlignment.Center,spriteID=id};pairs.Add(new SpriteNameFileIdPair(spriteName,id));
            }
            provider.SetSpriteRects(rects);provider.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(pairs);provider.Apply();importer.isReadable=false;importer.userData="UrbanDiversity2";importer.SaveAndReimport();
        }
        foreach(var asset in AssetDatabase.LoadAllAssetsAtPath(path))if(asset is Sprite sprite){var parts=sprite.name.Split('_');destination[int.Parse(parts[1])*CityUrbanCatalog.ModelCount+int.Parse(parts[2])]=sprite;}
    }
    // Os edifícios podem ultrapassar alguns pixels da divisão nominal do atlas.
    // Escolhe a silhueta conectada, sem incluir fragmentos da fileira vizinha.
    static RectInt[,] BuildingBounds(Color32[] pixels,int width,int height)
    {
        var found=new RectInt[4,6];var areas=new int[4,6];var seen=new bool[pixels.Length];var queue=new Queue<int>();
        for(int column=0;column<6;column++)
        {
            int left=column*width/6,right=(column+1)*width/6;
            for(int y=0;y<height;y++)for(int x=left;x<right;x++)
            {
                int start=y*width+x;if(seen[start]||pixels[start].a<=180)continue;
                queue.Enqueue(start);seen[start]=true;int count=0,xmin=x,xmax=x,ymin=y,ymax=y;
                while(queue.Count>0)
                {
                    int index=queue.Dequeue(),px=index%width,py=index/width;count++;
                    xmin=Math.Min(xmin,px);xmax=Math.Max(xmax,px);ymin=Math.Min(ymin,py);ymax=Math.Max(ymax,py);
                    Visit(px-1,py);Visit(px+1,py);Visit(px,py-1);Visit(px,py+1);
                }
                int row=Mathf.Clamp((int)((height-1-(ymin+ymax)*.5f)/(height/4f)),0,3);
                if(count>areas[row,column]){areas[row,column]=count;found[row,column]=new RectInt(xmin,ymin,xmax-xmin+1,ymax-ymin+1);}
            }
            void Visit(int x,int y){if(x<left||x>=right||y<0||y>=height)return;int i=y*width+x;if(seen[i]||pixels[i].a<=180)return;seen[i]=true;queue.Enqueue(i);}
        }
        return found;
    }
}
