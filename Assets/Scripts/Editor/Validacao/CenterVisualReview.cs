using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class CenterVisualReview
{
    const string Key="UrbanLink.CenterVisualReview";static int stage,phase=1;static double next;
    static Vector2 parked;static bool parkedSaved,plannerReviewed;static string Log=>Path.Combine(Path.GetTempPath(),"UrbanLinkCenterVisualReview.txt");
    [InitializeOnLoadMethod]static void Register(){if(SessionState.GetBool(Key,false))EditorApplication.update+=Tick;}
    public static void Run()
    {
        CityUrbanImport.ApplyProject();
        SessionState.SetBool(Key+"ModeExists",PlayerPrefs.HasKey("UrbanLink.ManualDriving"));SessionState.SetInt(Key+"Mode",PlayerPrefs.GetInt("UrbanLink.ManualDriving",0));
        CityOverhaulImport.RefreshVehicleAtlas();
        File.WriteAllText(Log,"Entrada do Centro e revisão do tablet\n");
        ValidateMotion();
        SessionState.SetBool(Key+"Effects",GamePreferences.ReducedEffects);GamePreferences.ReducedEffects=false;
        EditorSceneManager.playModeStartScene=AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/Game.unity");
        EditorSceneManager.OpenScene("Assets/Scenes/Game.unity");SessionState.SetBool(Key,true);Register();EditorApplication.isPlaying=true;
    }
    static void Check(bool valid,string message){if(!valid)throw new Exception(message);File.AppendAllText(Log,"PASS "+message+"\n");}
    static void Delay(float seconds){next=EditorApplication.timeSinceStartup+seconds;}
    static void Tick()
    {
        if(!EditorApplication.isPlaying||EditorApplication.timeSinceStartup<next||Time.realtimeSinceStartup<3)return;
        try
        {
            var manager=UnityEngine.Object.FindAnyObjectByType<CenterPanelManager>();var dm=UnityEngine.Object.FindAnyObjectByType<DeliveryManager>();
            if(manager==null||dm==null||manager.Arrival==null)return;
            var grid=manager.gridManager;var arrival=manager.Arrival;
            if(stage==0)
            {
                typeof(PhaseProgress).GetField("selectedPhase",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,phase);
                SceneManager.LoadScene("Game");stage=1;Delay(2);return;
            }
            if(stage==1)
            {
                dm.StartGame();typeof(ManualVehicleController).GetField("manualEnabled",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(grid.ManualDriver,phase%2==1);
                parkedSaved=false;stage=2;Delay(1);return;
            }
            if(stage==2)
            {
                Check(!manager.centerPanel.activeSelf,"Fase "+phase+": aproximar-se não abre o tablet automaticamente");
                Check(arrival.DoorOpen<=.001f&&grid.DistributionCenter.ServiceVisualBounds.GetComponent<CenterGarageDoor>()==null,"Porta central permanece sem animação");
                parked=grid.RecoveryVehiclePosition;parkedSaved=true;Focus(grid);
                var models=new System.Collections.Generic.HashSet<int>();int count=0;
                foreach(var life in grid.gridParent.GetComponentsInChildren<CityBuildingLife>(true))
                {var image=life.GetComponent<Image>();int model=image!=null?CityUrbanCatalog.Index(image.sprite):-1;Check(model>=0,"Edifício urbano válido");models.Add(model);count++;}
                Check(count>0&&models.Count>=4,"Fase "+phase+": "+count+" edifícios, "+models.Count+" modelos distintos");
                CityLandscapeReview.Capture("Centro-Sem-Porta-Fase-"+phase);
                manager.OpenPanel();Check(!arrival.IsBusy&&!arrival.IsInside&&manager.centerPanel.activeSelf,"Painel do Centro abre sem animação do veículo");
                stage=3;Delay(.5f);return;
            }
            if(stage==3){CityLandscapeReview.Capture("Centro-Painel-Aberto-Fase-"+phase);stage=4;Delay(1);return;}
            if(stage==4)
            {
                Check(!arrival.IsInside&&!arrival.IsBusy&&manager.centerPanel.activeSelf,"Tablet continua aberto sem transição do veículo");
                Check(!grid.ManualDriver.CanControl,"Direção bloqueada dentro do tablet");
                var fleetTabs=manager.centerPanel.GetComponent<TabletTabsController>();
                fleetTabs.SelectProfile();Check(!grid.ManualDriver.modeButton.gameObject.activeInHierarchy,"Seletor de direção ausente do Perfil");
                fleetTabs.SelectOrders();Check(!grid.ManualDriver.modeButton.gameObject.activeInHierarchy,"Seletor de direção ausente dos Pedidos");
                fleetTabs.SelectDeliveries();Check(!grid.ManualDriver.modeButton.gameObject.activeInHierarchy,"Seletor de direção ausente das Entregas");
                fleetTabs.SelectVehicles();Check(grid.ManualDriver.modeButton.gameObject.activeInHierarchy,"Seletor de direção exclusivo de Veículos");
                Check(grid.ManualDriver.modeButton.transform.IsChildOf(fleetTabs.GetPage(1).transform),"Configuração pertence à página Veículos");
                Check(grid.ManualDriver.CanChangeDrivingMode,"É possível trocar a direção com o tablet aberto");
                bool initial=grid.ManualDriver.ManualEnabled;grid.ManualDriver.modeButton.onClick.Invoke();
                Check(grid.ManualDriver.ManualEnabled!=initial,"Botão alterna a direção dentro do tablet");
                grid.ManualDriver.modeButton.onClick.Invoke();Check(grid.ManualDriver.ManualEnabled==initial,"Segunda troca restaura a direção");
                if(phase>1){manager.ClosePanel();stage=10;Delay(1.4f);return;}
                var panel=manager.centerPanel.GetComponent<CenterPanelView>();
                File.AppendAllText(Log,"Prévia: "+PathOf(panel.vehiclePreviewArea)+" "+panel.vehiclePreviewArea.rect+"\n");
                var tabs=manager.centerPanel.GetComponent<TabletTabsController>();tabs.SelectVehicles();dm.cargoManager.vehicleManager.SelectBicycle();stage=5;Delay(.3f);return;
            }
            if(stage==5)
            {
                CityLandscapeReview.Capture("Tablet-Bicicleta-Revisada");
                CityLandscapeReview.Capture("Tablet-Direcao-1024x768",1024,768);
                DumpPreview(manager.centerPanel.GetComponent<CenterPanelView>());
                grid.vehicleManager.SelectVan();stage=6;Delay(.3f);return;
            }
            if(stage==6){CityLandscapeReview.Capture("Tablet-Van-Revisada");grid.vehicleManager.ElectricVanButtonPressed();stage=7;Delay(.3f);return;}
            if(stage==7){CityLandscapeReview.Capture("Tablet-Eletrica-Revisada");manager.centerPanel.GetComponent<TabletTabsController>().SelectDeliveries();stage=8;Delay(.3f);return;}
            if(stage==8){CityLandscapeReview.Capture("Tablet-Icones-Revisados");manager.ClosePanel();stage=9;Delay(.5f);return;}
            if(stage==9){CityLandscapeReview.Capture("Centro-Painel-Fechado-Fase-"+phase);stage=10;Delay(1);return;}
            if(stage==10)
            {
                Check(!arrival.IsBusy&&!arrival.IsInside&&!manager.centerPanel.activeSelf,"Fechar o tablet conclui a saída");
                Check(parkedSaved&&Vector2.Distance(grid.RecoveryVehiclePosition,parked)<grid.cellSize*.01f,"Veículo retorna à posição de estacionamento");
                if(phase==1&&!plannerReviewed)
                {
                    dm.TakeOrder();dm.SelectOrderOffer(0);dm.TakeOrder();grid.routeInfoManager.SetPlannerOpen(true);stage=11;Delay(.6f);return;
                }
                if(++phase<=5){stage=0;return;}Finish(0);
            }
            if(stage==11)
            {
                CityLandscapeReview.Capture("Planejamento-Revisado");
                var route=grid.routeInfoManager;var buttons=new[]{route.confirmPlanButton,route.applyTourButton,route.shortestRouteButton,route.trafficAwareRouteButton};
                for(int a=0;a<buttons.Length;a++)for(int b=a+1;b<buttons.Length;b++)
                {
                    if(buttons[a]==null||buttons[b]==null||!buttons[a].gameObject.activeInHierarchy||!buttons[b].gameObject.activeInHierarchy)continue;
                    var x=RectTransformUtility.CalculateRelativeRectTransformBounds(route.planningPanel.transform,buttons[a].transform);
                    var y=RectTransformUtility.CalculateRelativeRectTransformBounds(route.planningPanel.transform,buttons[b].transform);
                    Check(!new Rect(x.min.x,x.min.y,x.size.x,x.size.y).Overlaps(new Rect(y.min.x,y.min.y,y.size.x,y.size.y)),"Botões da rota sem sobreposição: "+buttons[a].name+" / "+buttons[b].name);
                }
                plannerReviewed=true;phase++;stage=0;return;
            }
        }
        catch(Exception error){File.AppendAllText(Log,error+"\n");Debug.LogException(error);Finish(1);}
    }
    static void Focus(GridManager grid)
    {
        var nav=grid.Navigation;var flags=BindingFlags.Instance|BindingFlags.NonPublic;
        typeof(MapNavigation).GetField("zoom",flags).SetValue(nav,3.2f);typeof(MapNavigation).GetField("following",flags).SetValue(nav,false);
        var r=grid.DistributionCenter.ServiceVisualBounds;
        typeof(MapNavigation).GetField("focus",flags).SetValue(nav,(Vector2)grid.gridParent.InverseTransformPoint(r.TransformPoint(r.rect.center)));
    }
    static void ValidateMotion()
    {
        var sample=new VehicleBodyMotion();float expectedAngle=0,expectedBounce=0;
        foreach(int fps in new[]{30,60,120})
        {
            sample.Reset();for(int i=0;i<fps*2;i++)sample.Tick(.8f,.6f,false,true,1f/fps);
            if(fps==30){expectedAngle=sample.Angle;expectedBounce=sample.Bounce;}
            else Check(Mathf.Abs(sample.Angle-expectedAngle)<.02f&&Mathf.Abs(sample.Bounce-expectedBounce)<.0001f,"Animação consistente em "+fps+" quadros/s");
        }
        float angle=sample.Angle,bounce=sample.Bounce;sample.Tick(2,1,true,true,0);
        Check(sample.Angle==angle&&sample.Bounce==bounce,"Pausa congela a animação dos veículos");
        sample.Tick(1,1,true,true,.02f,reducedEffects:true);Check(sample.Angle==0&&sample.Bounce==0&&sample.Scale==Vector2.one,"Efeitos reduzidos removem os movimentos decorativos");
        for(int model=0;model<TrafficFleetCatalog.Count;model++)
        {
            sample.Reset();for(int i=0;i<120;i++)sample.Tick(.8f,.7f,i>90,model==TrafficFleetCatalog.MotorcycleModel,1f/60,model);
            Check(!float.IsNaN(sample.Angle)&&Mathf.Abs(sample.Angle)<=2.31f&&sample.Scale.y>=.98f,"Movimento limitado e válido: "+TrafficFleetCatalog.SpriteName(model));
            for(int i=0;i<240;i++)sample.Tick(0,0,false,false,1f/60);
            Check(Mathf.Abs(sample.Angle)<.001f&&Mathf.Abs(sample.Bounce)<.00001f,"Veículo estabiliza ao parar: "+model);
        }
    }
    static string PathOf(Transform t){string s=t.name;while(t.parent!=null){t=t.parent;s=t.name+"/"+s;}return s;}
    static void DumpPreview(CenterPanelView panel)
    {
        var root=(RectTransform)panel.transform;
        foreach(var image in panel.GetComponentsInChildren<Image>(true))
        {
            if(!image.gameObject.activeInHierarchy)continue;
            var bounds=RectTransformUtility.CalculateRelativeRectTransformBounds(root,image.transform);
            if(image is VehicleArtwork||image.name.StartsWith("SpriteVisual")||image.name.Contains("Stat")||image.name.Contains("Energia")||image.name.Contains("Capacidade"))
                File.AppendAllText(Log,PathOf(image.transform)+" "+bounds+" sprite="+image.sprite?.name+"\n");
        }
    }
    static void Finish(int code){GamePreferences.ReducedEffects=SessionState.GetBool(Key+"Effects",false);if(SessionState.GetBool(Key+"ModeExists",false))PlayerPrefs.SetInt("UrbanLink.ManualDriving",SessionState.GetInt(Key+"Mode",0));else PlayerPrefs.DeleteKey("UrbanLink.ManualDriving");PlayerPrefs.Save();SessionState.SetBool(Key,false);EditorApplication.update-=Tick;EditorSceneManager.playModeStartScene=AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/MainMenu.unity");EditorApplication.Exit(code);}
}
