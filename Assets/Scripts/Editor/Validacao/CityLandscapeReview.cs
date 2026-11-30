using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Revisão repetível do cenário real, sem alterar o progresso salvo do jogador.
public static class CityLandscapeReview
{
    const string Key="UrbanLink.LandscapeReview";
    static int phase=1,stage,zoomIndex,serviceReviewIndex;static double next;
    static readonly float[] Zooms={1,1.2f,1.44f,1.728f,2.0736f,2.48832f,2.985984f,3.2f};
    static string Folder=>"C:/Users/Cliente/OneDrive/Desktop/Urbanlink Flow/Divulgação";
    static string Log=>Path.Combine(Path.GetTempPath(),"UrbanLinkLandscapeReview.txt");
    [InitializeOnLoadMethod]static void Register(){if(SessionState.GetBool(Key,false))EditorApplication.update+=Tick;}
    public static void RunVisualOnly()
    {
        File.WriteAllText(Log,"Revisão visual das cinco fases, sem reimportar ou alterar a arte\n");
        SessionState.SetBool(Key+"Effects",GamePreferences.ReducedEffects);GamePreferences.ReducedEffects=false;
        EditorSceneManager.playModeStartScene=AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/Game.unity");
        EditorSceneManager.OpenScene("Assets/Scenes/Game.unity");SessionState.SetBool(Key,true);Register();EditorApplication.isPlaying=true;
    }
    public static void Run()
    {
        CityUrbanImport.ApplyProject();
        UrbanDistrictImport.Apply();
        ImportGrass();
        var lawnTheme=AssetDatabase.LoadAssetAtPath<UrbanVisualTheme>("Assets/Resources/Icons/UrbanVisualTheme.asset");
        lawnTheme.cityGrassTint=new Color(.92f,.96f,1.4f,1);EditorUtility.SetDirty(lawnTheme);AssetDatabase.SaveAssets();
        ImportResidential();
        ImportVerge();
        File.WriteAllText(Log,"Revisão de cenário\n");
        File.AppendAllLines(Log,TrafficSimulationChecks.RunChecks());
        File.AppendAllLines(Log,PedestrianNavigationChecks.RunChecks());
        File.AppendAllLines(Log,PedestrianPresentationChecks.RunChecks());
        SessionState.SetBool(Key+"Effects",GamePreferences.ReducedEffects);GamePreferences.ReducedEffects=false;
        EditorSceneManager.playModeStartScene=AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/Game.unity");
        EditorSceneManager.OpenScene("Assets/Scenes/Game.unity");SessionState.SetBool(Key,true);Register();EditorApplication.isPlaying=true;
    }
    static void ImportGrass()
    {
        const string path="Assets/Art/City/Natureza/GramadoIntegrado.png";
        var theme=AssetDatabase.LoadAssetAtPath<UrbanVisualTheme>("Assets/Resources/Icons/UrbanVisualTheme.asset");
        if(theme.cityGrass!=null&&AssetDatabase.GetAssetPath(theme.cityGrass)==path)return;
        AssetDatabase.ImportAsset(path);var importer=(TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;
        importer.mipmapEnabled=false;importer.maxTextureSize=2048;importer.npotScale=TextureImporterNPOTScale.None;
        importer.textureCompression=TextureImporterCompression.CompressedHQ;importer.filterMode=FilterMode.Bilinear;importer.wrapMode=TextureWrapMode.Repeat;importer.SaveAndReimport();
        theme.cityGrass=AssetDatabase.LoadAssetAtPath<Sprite>(path);theme.cityGrassTint=Color.white;EditorUtility.SetDirty(theme);AssetDatabase.SaveAssets();
    }
    static void ImportResidential()
    {
        const string path="Assets/Art/City/Natureza/CasasComJardins.png";
        var theme=AssetDatabase.LoadAssetAtPath<UrbanVisualTheme>("Assets/Resources/Icons/UrbanVisualTheme.asset");
        var existing=AssetImporter.GetAtPath(path);
        if(theme.cityResidential!=null&&theme.cityResidential.Length==12&&existing!=null&&existing.userData=="UrbanArchitecture5")return;
        AssetDatabase.ImportAsset(path);var importer=(TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Multiple;importer.alphaIsTransparency=true;
        importer.mipmapEnabled=false;importer.isReadable=true;importer.maxTextureSize=2048;importer.npotScale=TextureImporterNPOTScale.None;
        importer.textureCompression=TextureImporterCompression.Uncompressed;importer.filterMode=FilterMode.Bilinear;importer.SaveAndReimport();
        var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(path);var pixels=tex.GetPixels32();
        var factories=new UnityEditor.U2D.Sprites.SpriteDataProviderFactories();factories.Init();var provider=factories.GetSpriteEditorDataProviderFromObject(importer);provider.InitSpriteEditorDataProvider();
        var rects=new UnityEditor.SpriteRect[12];var pairs=new System.Collections.Generic.List<UnityEditor.SpriteNameFileIdPair>();
        for(int turns=0;turns<4;turns++)for(int model=0;model<3;model++)
        {
            int row=turns==1?2:turns==2?1:turns;
            int sx=model*tex.width/3,sy=(3-row)*tex.height/4,ex=(model+1)*tex.width/3,ey=(4-row)*tex.height/4;
            int xmin=ex,ymin=ey,xmax=sx,ymax=sy;
            for(int y=sy;y<ey;y++)for(int x=sx;x<ex;x++)if(pixels[y*tex.width+x].a>180){xmin=Math.Min(xmin,x);xmax=Math.Max(xmax,x);ymin=Math.Min(ymin,y);ymax=Math.Max(ymax,y);}
            xmin=Math.Max(sx,xmin-4);ymin=Math.Max(sy,ymin-4);xmax=Math.Min(ex-1,xmax+4);ymax=Math.Min(ey-1,ymax+4);
            string name=$"Casa_{turns}_{model}";var id=new UnityEngine.GUID(Hash128.Compute(path+name).ToString());int i=turns*3+model;
            rects[i]=new UnityEditor.SpriteRect{name=name,rect=new Rect(xmin,ymin,xmax-xmin+1,ymax-ymin+1),pivot=Vector2.one*.5f,alignment=SpriteAlignment.Center,spriteID=id};pairs.Add(new UnityEditor.SpriteNameFileIdPair(name,id));
        }
        provider.SetSpriteRects(rects);provider.GetDataProvider<UnityEditor.U2D.Sprites.ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(pairs);provider.Apply();importer.isReadable=false;importer.userData="UrbanArchitecture5";importer.SaveAndReimport();
        var sprites=new Sprite[12];foreach(var asset in AssetDatabase.LoadAllAssetsAtPath(path))if(asset is Sprite sprite){var name=sprite.name.Split('_');sprites[int.Parse(name[1])*3+int.Parse(name[2])]=sprite;}
        theme.cityResidential=sprites;EditorUtility.SetDirty(theme);AssetDatabase.SaveAssets();
    }
    static void ImportVerge()
    {
        const string path="Assets/Art/City/Natureza/OrlasDeJardim.png";
        var theme=AssetDatabase.LoadAssetAtPath<UrbanVisualTheme>("Assets/Resources/Icons/UrbanVisualTheme.asset");
        if(theme.cityVerge!=null&&theme.cityVerge.Length==4)return;
        AssetDatabase.ImportAsset(path);var importer=(TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Multiple;importer.alphaIsTransparency=true;
        importer.mipmapEnabled=false;importer.isReadable=true;importer.maxTextureSize=2048;importer.npotScale=TextureImporterNPOTScale.None;
        importer.textureCompression=TextureImporterCompression.Uncompressed;importer.filterMode=FilterMode.Bilinear;importer.SaveAndReimport();
        var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(path);var pixels=tex.GetPixels32();
        var factories=new UnityEditor.U2D.Sprites.SpriteDataProviderFactories();factories.Init();var provider=factories.GetSpriteEditorDataProviderFromObject(importer);provider.InitSpriteEditorDataProvider();
        var rects=new UnityEditor.SpriteRect[4];var pairs=new System.Collections.Generic.List<UnityEditor.SpriteNameFileIdPair>();
        for(int i=0;i<4;i++)
        {
            int sx=i%2*tex.width/2,sy=(1-i/2)*tex.height/2,xmin=tex.width,ymin=tex.height,xmax=0,ymax=0;
            for(int y=sy;y<sy+tex.height/2;y++)for(int x=sx;x<sx+tex.width/2;x++)if(pixels[y*tex.width+x].a>30){xmin=Math.Min(xmin,x);xmax=Math.Max(xmax,x);ymin=Math.Min(ymin,y);ymax=Math.Max(ymax,y);}
            xmin=Math.Max(sx,xmin-5);ymin=Math.Max(sy,ymin-5);xmax=Math.Min(sx+tex.width/2-1,xmax+5);ymax=Math.Min(sy+tex.height/2-1,ymax+5);
            string name="Orla"+i;var id=new UnityEngine.GUID(Hash128.Compute(path+name).ToString());
            rects[i]=new UnityEditor.SpriteRect{name=name,rect=new Rect(xmin,ymin,xmax-xmin+1,ymax-ymin+1),pivot=Vector2.one*.5f,alignment=SpriteAlignment.Center,spriteID=id};pairs.Add(new UnityEditor.SpriteNameFileIdPair(name,id));
        }
        provider.SetSpriteRects(rects);provider.GetDataProvider<UnityEditor.U2D.Sprites.ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(pairs);provider.Apply();importer.isReadable=false;importer.SaveAndReimport();
        var sprites=new System.Collections.Generic.List<Sprite>();foreach(var asset in AssetDatabase.LoadAllAssetsAtPath(path))if(asset is Sprite sprite)sprites.Add(sprite);
        sprites.Sort((a,b)=>string.CompareOrdinal(a.name,b.name));theme.cityVerge=sprites.ToArray();EditorUtility.SetDirty(theme);AssetDatabase.SaveAssets();
    }
    static void Phase(int value)
    {
        typeof(PhaseProgress).GetField("selectedPhase",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,value);
        typeof(PhaseProgress).GetField("freePlaySelected",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,false);
        SceneManager.LoadScene("Game");
    }
    static void Tick()
    {
        if(!EditorApplication.isPlaying||Time.realtimeSinceStartup<3||EditorApplication.timeSinceStartup<next)return;
        try
        {
            var dm=UnityEngine.Object.FindAnyObjectByType<DeliveryManager>();if(dm==null)return;
            if(stage==0){Phase(phase);stage=1;next=EditorApplication.timeSinceStartup+2;return;}
            if(stage==1)
            {
                var coach=dm.GetComponent<PhaseCoach>();if(coach!=null)coach.enabled=false;
                dm.StartGame();dm.TakeOrder();
                for(int offer=0;offer<3;offer++){dm.SelectOrderOffer(offer);if(dm.CanAcceptOrderOffer())break;}
                dm.TakeOrder();
                if(!dm.HasActiveDelivery())throw new Exception("Não foi possível aceitar carga para validar os endereços.");
                UnityEngine.Object.FindAnyObjectByType<RouteInfoManager>()?.SetPlannerOpen(false);
                var grid=dm.gridManager;int houses=0,shops=0;
                for(int r=0;r<grid.rows;r++)for(int c=0;c<grid.columns;c++)
                {
                    var cell=grid.GetCell(r,c);if(!cell.HasResidentialAddress)continue;houses++;
                    Vector2 facing=Quaternion.Euler(0,0,90*cell.EntranceTurns)*Vector2.down;
                    var road=grid.GetCell(r+Mathf.RoundToInt(facing.y),c+Mathf.RoundToInt(facing.x));
                    if(road==null||(!TrafficRoadNetwork.IsNpcRoad(road.baseCellType)&&!road.IsBlocked()))throw new Exception("Casa sem acesso à rua: "+r+","+c);
                    var shop=cell.GetComponent<CityShopEntrance>();
                    if(shop!=null){if(!shop.TryGetPoints(grid.gridParent,grid.cellSize,out _,out _))throw new Exception("Entrada comercial inválida: "+r+","+c);shops++;}
                }
                File.AppendAllText(Log,$"Fase {phase}: {houses} fachadas voltadas para ruas, {shops} entradas comerciais válidas.\n");
                var activeLots=CityLocationCatalog.DeliveryLots(grid);var classified=new int[6];
                for(int r=0;r<grid.rows;r++)for(int c=0;c<grid.columns;c++)
                {
                    var tile=grid.GetCell(r,c);if(tile==null)continue;
                    var category=CityLocationCatalog.Classify(tile,activeLots,out _,out _);classified[(int)category]++;
                    if((tile.IsDistributionCenter()||tile.IsWorkshop()||tile.IsFuelStation())&&category!=CityLocationCatalog.Category.Services)throw new Exception("Serviço classificado como cenário.");
                }
                for(int i=0;i<classified.Length;i++)File.AppendAllText(Log,CityLocationCatalog.Names[i]+": "+classified[i]+"\n");
                zoomIndex=0;SetZoom(dm.gridManager,Zooms[0]);stage=2;next=EditorApplication.timeSinceStartup+1;return;
            }
            if(stage==3)
            {
                var guidance=UnityEngine.Object.FindAnyObjectByType<GameplayTutorial>()?.guidancePanel;
                bool visible=guidance!=null&&guidance.activeSelf;if(visible)guidance.SetActive(false);
                Capture($"Urbano-Servico-{serviceReviewIndex+1}-Fase-1");
                if(visible)guidance.SetActive(true);
                if(++serviceReviewIndex<3){FocusService(dm.gridManager,serviceReviewIndex);next=EditorApplication.timeSinceStartup+.5;return;}
                phase++;stage=0;return;
            }
            if(zoomIndex==0)
            {
                File.AppendAllText(Log,$"Fase {phase}: "+CitySceneryChecks.Check(dm.gridManager)+"\n");
                var lots=CityLocationCatalog.DeliveryLots(dm.gridManager);
                if(lots.Count==0)throw new Exception("Pedido sem imóvel classificado como entrega ativa.");
                foreach(var address in lots)if(CityLocationCatalog.Classify(address,lots,out _,out _)!=CityLocationCatalog.Category.Delivery)throw new Exception("Endereço ativo classificado como cenário.");
                File.AppendAllText(Log,$"Fase {phase}: carga aceita; {lots.Count} imóvel(is) identificado(s) como entrega ativa.\n");
            }
            Capture($"Cenario-Fase-{phase}-Zoom-{zoomIndex+1}");
            if(zoomIndex==Zooms.Length-1)
            {
                int roofDetails=0;foreach(var item in dm.gridManager.gridParent.GetComponentsInChildren<CityRoofEquipment>(true))if(item.gameObject.activeInHierarchy)roofDetails++;
                File.AppendAllText(Log,$"Fase {phase}: exaustores animados visíveis={roofDetails}, efeitos reduzidos={GamePreferences.ReducedEffects}.\n");
                if(!GamePreferences.ReducedEffects&&!TrainingSession.Active&&roofDetails==0)throw new Exception("Nenhum detalhe animado visível no zoom próximo.");
                var tutorial=UnityEngine.Object.FindAnyObjectByType<GameplayTutorial>();
                var rain=UnityEngine.Object.FindAnyObjectByType<RainStartNotice>(FindObjectsInactive.Include);
                bool wasGuidance=tutorial!=null&&tutorial.guidancePanel!=null&&tutorial.guidancePanel.activeSelf;
                float rainAlpha=rain!=null&&rain.banner!=null?rain.banner.alpha:0;
                if(wasGuidance)tutorial.guidancePanel.SetActive(false);if(rain!=null&&rain.banner!=null)rain.banner.alpha=0;
                Capture($"Jardins-Fase-{phase}-Detalhe");
                if(wasGuidance)tutorial.guidancePanel.SetActive(true);if(rain!=null&&rain.banner!=null)rain.banner.alpha=rainAlpha;
            }
            File.AppendAllText(Log,$"Fase {phase}: captura em zoom {Zooms[zoomIndex]}.\n");
            if(++zoomIndex<Zooms.Length){SetZoom(dm.gridManager,Zooms[zoomIndex]);next=EditorApplication.timeSinceStartup+.4;return;}
            if(phase==1){serviceReviewIndex=0;stage=3;FocusService(dm.gridManager,0);next=EditorApplication.timeSinceStartup+.5;return;}
            if(++phase<=5){stage=0;return;}
            Finish(0);
        }
        catch(Exception error){File.AppendAllText(Log,error+"\n");Debug.LogException(error);Finish(1);}
    }
    static void SetZoom(GridManager grid,float value)
    {
        var nav=grid.Navigation;if(nav==null)return;var flags=BindingFlags.Instance|BindingFlags.NonPublic;
        typeof(MapNavigation).GetField("zoom",flags).SetValue(nav,Mathf.Min(value,nav.maximumZoom));
        typeof(MapNavigation).GetField("following",flags).SetValue(nav,false);
        GridCell target=null;
        for(int r=1;r<grid.rows-1&&target==null;r++)for(int c=1;c<grid.columns-1;c++)
            if(grid.GetCell(r,c).HasResidentialAddress){target=grid.GetCell(r,c);break;}
        if(target!=null)typeof(MapNavigation).GetField("focus",flags).SetValue(nav,((RectTransform)target.transform).anchoredPosition);
    }
    static void FocusService(GridManager grid,int index)
    {
        SetZoom(grid,3.2f);
        for(int r=0;r<grid.rows;r++)for(int c=0;c<grid.columns;c++)
        {
            var cell=grid.GetCell(r,c);bool matches=index==0?cell.IsDistributionCenter():index==1?cell.IsWorkshop():cell.IsFuelStation();
            if(!matches)continue;
            var rect=cell.ServiceVisualBounds;
            Vector2 position=grid.gridParent.InverseTransformPoint(rect.TransformPoint(rect.rect.center));
            typeof(MapNavigation).GetField("focus",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(grid.Navigation,position);return;
        }
        throw new Exception("Serviço ausente na fase: "+index);
    }
    static void Finish(int code){GamePreferences.ReducedEffects=SessionState.GetBool(Key+"Effects",false);SessionState.SetBool(Key,false);EditorApplication.update-=Tick;EditorSceneManager.playModeStartScene=AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/MainMenu.unity");EditorApplication.Exit(code);}
    public static void Capture(string name,int width=1920,int height=1080)
    {
        var cam=Camera.main;var rt=new RenderTexture(width,height,24);cam.targetTexture=rt;
        var canvases=new System.Collections.Generic.List<Canvas>();
        foreach(var c in UnityEngine.Object.FindObjectsByType<Canvas>())if(c.isRootCanvas&&c.renderMode==RenderMode.ScreenSpaceOverlay){canvases.Add(c);c.renderMode=RenderMode.ScreenSpaceCamera;c.worldCamera=cam;c.planeDistance=1;}
        Canvas.ForceUpdateCanvases();foreach(var marker in UnityEngine.Object.FindObjectsByType<FloatingDeliveryMarker>())marker.SendMessage("LateUpdate");foreach(var label in UnityEngine.Object.FindObjectsByType<PlayerLocatorLabel>())label.SendMessage("LateUpdate");Canvas.ForceUpdateCanvases();cam.Render();RenderTexture.active=rt;
        var tex=new Texture2D(width,height,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,width,height),0,0);tex.Apply();File.WriteAllBytes(Path.Combine(Folder,name+".png"),ImageConversion.EncodeToPNG(tex));
        cam.targetTexture=null;RenderTexture.active=null;foreach(var c in canvases)c.renderMode=RenderMode.ScreenSpaceOverlay;UnityEngine.Object.DestroyImmediate(tex);rt.Release();UnityEngine.Object.DestroyImmediate(rt);
    }
}




