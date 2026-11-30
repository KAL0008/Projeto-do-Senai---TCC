using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Revisão de apresentação. Os avisos e o resultado são prévias visuais, sem completar fases.
public static class InterfaceStyleReview
{
    const string Key="UrbanLink.InterfaceStyleReview";
    const string TrainingProgressKey = "UrbanLinkFlow.FirstDay.v2";
    const string DrivingModeKey = "UrbanLink.ManualDriving";
    static readonly BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
    static List<Action> steps;static int index;static double next;
    static string Log=>Path.Combine(Path.GetTempPath(),"UrbanLinkInterfaceStyleReview.txt");
    static T Find<T>() where T:UnityEngine.Object=>UnityEngine.Object.FindAnyObjectByType<T>(FindObjectsInactive.Include);
    static DeliveryManager DM=>Find<DeliveryManager>();
    static CenterPanelManager Center=>Find<CenterPanelManager>();
    static TabletTabsController Tabs=>Find<TabletTabsController>();
    [InitializeOnLoadMethod]static void Register(){if(SessionState.GetBool(Key,false))EditorApplication.update+=Tick;}
    public static void Run() => Begin("gallery");
    public static void RunNoticeCheck() => Begin("notices");
    public static void RunRouteDragCheck() => Begin("route");
    public static void RunFleetReportAndEvents() => Begin("fleet-report-events");
    public static void RunMapDrivingModeCheck() => Begin("map-driving-mode");
    [MenuItem("UrbanLink/Validar barra de desenho e aba da Capi")]
    public static void RunTrainingUIReview()
    {
        if (!EditorApplication.isPlayingOrWillChangePlaymode) Begin("training-ui");
    }

    static void Begin(string mode)
    {
        if (mode == "gallery") IconStyleReview.ApplyColorStyle();
        SessionState.SetString(Key+"Mode", mode);
        File.WriteAllText(Log, "Revisão da interface UrbanLink Flow · " + mode + "\n");
        SessionState.SetBool(Key+"Effects",GamePreferences.ReducedEffects);GamePreferences.ReducedEffects=false;
        SessionState.SetBool(Key+"BrightnessExists",PlayerPrefs.HasKey("UrbanLinkFlow.Settings.Brightness"));
        SessionState.SetFloat(Key+"Brightness",GamePreferences.Brightness);
        if (mode == "map-driving-mode")
        {
            SessionState.SetBool(Key+"DrivingExists",PlayerPrefs.HasKey(DrivingModeKey));
            SessionState.SetInt(Key+"DrivingMode",PlayerPrefs.GetInt(DrivingModeKey));
        }
        EditorSceneManager.playModeStartScene=AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/MainMenu.unity");
        EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity");SessionState.SetBool(Key,true);Register();EditorApplication.isPlaying=true;
    }
    static void BuildSteps()
    {
        steps=new List<Action>();
        string mode = SessionState.GetString(Key+"Mode", "gallery");
        if (mode != "gallery")
        {
            Add(() =>
            {
                typeof(PhaseProgress).GetField("selectedPhase", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, mode == "fleet-report-events" ? 4 : 1);
                SceneManager.LoadScene("Game");
            }, 2);
            Add(() =>
            {
                var coach = Find<PhaseCoach>();
                if (coach != null) coach.enabled = false;
                DM.StartGame();
            }, 1);
            if (mode == "map-driving-mode")
            {
                var origin = Vector2.zero;
                bool initialMode = false;
                Add(() =>
                {
                    var grid = DM.gridManager;
                    initialMode = grid.ManualDriver.ManualEnabled;
                    origin = grid.RecoveryVehiclePosition;
                    CheckPlannerTabClearance();
                    CheckDrivingModeTool(initialMode).onClick.Invoke();
                });
                Add(() =>
                {
                    var grid = DM.gridManager;
                    var button = CheckDrivingModeTool(!initialMode);
                    if (Vector2.Distance(origin,grid.RecoveryVehiclePosition) > .1f)
                        throw new Exception("A troca de direção deslocou o veículo parado.");
                    button.onClick.Invoke();
                });
                Add(() =>
                {
                    CheckDrivingModeTool(initialMode);
                    DM.gridManager.routeInfoManager.SetPlannerOpen(true);
                });
                Add(() =>
                {
                    var hud = Find<CornerGameplayHud>();
                    if (hud.toolRail.transform.Find("ModoDeDirecao").gameObject.activeSelf)
                        throw new Exception("O seletor de direção ficou por baixo do planejamento.");
                    DM.gridManager.routeInfoManager.SetPlannerOpen(false);
                    hud.ToggleTools();
                });
                Add(() =>
                {
                    var hud = Find<CornerGameplayHud>();
                    if (hud.toolRail.alpha > .01f || hud.toolRail.blocksRaycasts)
                        throw new Exception("A aba recolhida ainda aceita cliques.");
                    hud.ToggleTools();
                });
                Add(() =>
                {
                    CheckDrivingModeTool(initialMode);
                    File.AppendAllText(Log,"PASS ícones, troca nos dois sentidos, posição preservada e aba recolhível\n");
                });
                return;
            }
            if (mode == "fleet-report-events")
            {
                Add(() => { Center.ShowTabletAfterEntry(); Tabs.SelectVehicles(); });
                Add(OpenFleetFromButton);
                Add(() => CheckFleet("Fase 4"));
                Add(() => { Find<FleetComparison>().Close(); Center.ClosePanel(); });
                Add(() =>
                {
                    var operation = new DeliveryPlanning.Operation { delivered = 1, onTime = 1, cells = 13, seconds = 17.4f };
                    operation.plans.Add(new OperationPlanRecord { vehicle = "Bicicleta" });
                    Find<OperationReportView>().Show(null, operation);
                });
                Add(() =>
                {
                    var report = Find<OperationReportView>();
                    if (report.closeButton.targetGraphic is not Image image || image.sprite?.name != "surface-p-14-1.1-CDF03CFFCDF03CFFCDF03CFF"
                        || report.previousPlan.interactable || report.nextPlan.interactable || report.actual[0].color != GameplayBackgroundSkin.Lime
                        || report.title.transform.parent.Find("FundoIlustrado") == null)
                        throw new Exception("Contraste ou estados do relatório incorretos.");
                    report.Close();
                    File.AppendAllText(Log,"PASS relatório com fundo escuro, valores destacados e navegação indisponível em plano único\n");
                });
                Add(() =>
                {
                    DM.TakeOrder();
                    for (int i=0;i<3&&!DM.CanAcceptOrderOffer();i++) DM.SelectOrderOffer(i);
                    if(DM.CanAcceptOrderOffer()) DM.TakeOrder();
                    var grid=DM.gridManager;
                    if(!DM.HasActiveDelivery()) throw new Exception("Sem carga para a demonstração de eventos.");
                    if(!grid.ApplyDeliveryTour(grid.routeInfoManager.TourPriorities,true,out var reason,false)
                        || !grid.LogisticsPlan.ConfirmPlan(out reason)) throw new Exception(reason);
                    grid.routeInfoManager.SetPlannerOpen(false);
                    DM.BeginDeliveryRoute();
                    grid.weatherManager.SetRain(false);
                    DM.Events.HoldRandomEventsForRecording=true;
                    if(!DM.Events.TryStartRecordingEvent(UrbanEventKind.PassingRain)||!grid.weatherManager.IsRaining())
                        throw new Exception("A ferramenta do Editor não ativou chuva em uma carga real.");
                    if(DM.Events.TryStartRecordingEvent(UrbanEventKind.FlexibleCustomer))
                        throw new Exception("A ferramenta do Editor substituiu um evento em andamento.");
                    DM.Events.ClearEvent();
                    if(!DM.Events.TryStartRecordingEvent(UrbanEventKind.FlexibleCustomer))
                        throw new Exception("A ferramenta do Editor não iniciou uma segunda gravação na mesma carga.");
                    File.AppendAllText(Log,"PASS acionamento do Editor em carga real, chuva visível e segunda gravação após encerrar evento\n");
                });
                Add(() =>
                {
                    SessionState.SetBool(Key+"RestoreTraining", true);
                    SessionState.SetBool(Key+"TrainingExists", PlayerPrefs.HasKey(TrainingProgressKey));
                    SessionState.SetString(Key+"TrainingProgress", PlayerPrefs.GetString(TrainingProgressKey, ""));
                    SceneManager.LoadScene("Tutorial");
                },2);
                Add(() => { Center.ShowTabletAfterEntry(); Tabs.SelectVehicles(); });
                Add(OpenFleetFromButton);
                Add(() => CheckFleet("Treinamento"));
                Add(() =>
                {
                    Find<FleetComparison>().Close();
                    Center.ClosePanel();
                    var grid = DM.gridManager;
                    var workshop = grid.TrainingService(true);
                    typeof(GridManager).GetField("vehicleRow", Private).SetValue(grid, workshop.row);
                    typeof(GridManager).GetField("vehicleColumn", Private).SetValue(grid, workshop.column);
                    grid.routeInfoManager.SetPlannerOpen(false);
                });
                Add(() =>
                {
                    if (!Find<GameplayShortcuts>().ServiceActionButton.gameObject.activeInHierarchy)
                        throw new Exception("A ação da oficina deveria aparecer com o painel de rota fechado.");
                    DM.gridManager.routeInfoManager.SetPlannerOpen(true);
                });
                Add(() =>
                {
                    var shortcuts = Find<GameplayShortcuts>();
                    if (!DM.gridManager.routeInfoManager.IsPlannerOpen || shortcuts.ServiceActionButton.gameObject.activeInHierarchy ||
                        shortcuts.routeActionButton.gameObject.activeInHierarchy)
                        throw new Exception("Ação do mapa sobreposta ao painel de rota na oficina.");
                    File.AppendAllText(Log,"PASS ações da oficina e da rota não se sobrepõem ao painel no treinamento\n");
                    DM.gridManager.routeInfoManager.SetPlannerOpen(false);
                });
                return;
            }
            if (mode == "route")
            {
                Add(() => DM.gridManager.RouteSketch.Begin());
                Add(CheckDraggedRoute);
                return;
            }
            if (mode == "training-ui")
            {
                Add(() => DM.gridManager.RouteSketch.Begin());
                Add(CheckToolbarArtwork);
                Add(() =>
                {
                    SessionState.SetBool(Key+"RestoreTraining", true);
                    SessionState.SetBool(Key+"TrainingExists", PlayerPrefs.HasKey(TrainingProgressKey));
                    SessionState.SetString(Key+"TrainingProgress", PlayerPrefs.GetString(TrainingProgressKey, ""));
                    SceneManager.LoadScene("Tutorial");
                }, 2);
                Add(CheckCapiTab);
                return;
            }
            Add(() =>
            {
                typeof(DeliveryManager).GetMethod("HideDeliveryNotice", Private).Invoke(DM, null);
                DM.gridManager.weatherManager.SetRain(false);
                DM.gridManager.weatherManager.SetRain(true);
            }, 1);
            Add(() => CheckNoticeIcon(Find<RainStartNotice>().banner.gameObject, "notice-rain-outlined"));
            Add(() => DM.ShowPenaltyNotice("Sinal vermelho avançado • Multa: R$ 30,00"));
            Add(() => CheckNoticeIcon(Find<GameplayTutorial>().guidancePanel, "notice-fine-outlined"));
            return;
        }
        Add(()=>{var intro=Find<UrbanLinkIntro>();if(intro!=null)typeof(UrbanLinkIntro).GetField("skipRequested",Private).SetValue(intro,true);},2);
        Shot("01-Menu-principal");
        Add(GameOptions.Open);Shot("02-Configuracoes-menu");Add(()=>Find<GameOptions>().Close());
        Add(()=>Find<MainMenuController>().OnCreditsButton());Shot("03-Creditos");Add(()=>Find<MainMenuController>().OnBackButton());
        Add(()=>SceneLoading.Load("SelecionarFases"),.3f);Shot("04-Carregamento");Add(()=>{},4);Shot("05-Selecao-de-fases");
        Add(()=>{typeof(PhaseProgress).GetField("selectedPhase",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,1);SceneManager.LoadScene("Game");},2);
        Shot("06-Objetivos-da-fase");Add(()=>{DM.StartGame();var coach=Find<PhaseCoach>();if(coach!=null)coach.enabled=false;},1.3f);
        Shot("07-Gameplay");
        Add(()=>Find<GameplayTutorial>().OpenHelp());Shot("08-Ajuda-introducao");
        Add(()=>Find<GameplayTutorial>().NextPage());Shot("09-Ajuda-conducao");
        Add(()=>Find<GameplayTutorial>().NextPage());Shot("10-Ajuda-planejamento");
        Add(()=>Find<GameplayTutorial>().NextPage());Shot("11-Ajuda-servicos");Add(()=>Find<GameplayTutorial>().FinishIntro());
        Add(()=>Center.OpenPanel(),2.5f);
        Add(()=>Tabs.SelectProfile());Shot("12-Tablet-perfil");
        Add(()=>Tabs.SelectVehicles());Shot("13-Tablet-veiculos");
        Add(()=>Find<FleetComparison>().Open());Shot("14-Comparacao-da-frota");Add(()=>Find<FleetComparison>().Close());
        Add(()=>{Tabs.SelectOrders();DM.TakeOrder();DM.SelectOrderOffer(1);});Shot("15-Tablet-pedidos");
        Add(()=>Tabs.SelectDeliveries());Shot("16-Tablet-entregas");
        Add(()=>{Tabs.SelectOrders();DM.TakeOrder();Center.ClosePanel();},1.5f);
        Add(()=>DM.gridManager.routeInfoManager.SetPlannerOpen(true));Shot("17-Planejamento-da-rota");
        Add(()=>DM.gridManager.routeInfoManager.SetPlannerOpen(false));
        Add(()=>Find<GameplayPause>().Open());Shot("18-Pausa");
        Add(()=>typeof(GameplayPause).GetMethod("ConfirmExit",Private).Invoke(Find<GameplayPause>(),new object[]{true}));Shot("19-Confirmacao-de-saida");Add(()=>Find<GameplayPause>().Resume());
        Add(GameOptions.Open);Shot("20-Configuracoes-gameplay");
        Add(()=>
        {
            var options=Find<GameOptions>();var view=options.GetComponent<EditablePanelView>();
            var label=view.Get<TMPro.TMP_Text>("effectsLabel");var position=label.rectTransform.anchoredPosition;
            var size=label.rectTransform.sizeDelta;float font=label.fontSize;
            view.Get<Button>("effects").onClick.Invoke();Canvas.ForceUpdateCanvases();
            if(label.rectTransform.anchoredPosition!=position||label.rectTransform.sizeDelta!=size||label.fontSize!=font)
                throw new Exception("A troca de efeitos deslocou o texto.");
            view.Get<Button>("effects").onClick.Invoke();
            File.AppendAllText(Log,"PASS Efeitos completos/reduzidos preservam posição, área e fonte do texto\n");
        });
        string[] brightnessNames={"Escuro","Normal","Claro"};
        float[] brightnessValues={GamePreferences.DarkBrightness,1,GamePreferences.LightBrightness};
        for(int i=0;i<brightnessNames.Length;i++)
        {
            string name=brightnessNames[i];float value=brightnessValues[i];
            Add(()=>
            {
                Button choice=null;foreach(var button in Find<GameOptions>().GetComponentsInChildren<Button>())if(button.name==name)choice=button;
                if(choice==null)throw new Exception("Opção de brilho ausente: "+name);
                choice.onClick.Invoke();if(!Mathf.Approximately(GamePreferences.Brightness,value))throw new Exception("Brilho incorreto: "+name);
                File.AppendAllText(Log,"PASS Brilho "+name+" acionado pelo botão real\n");
            });
            Add(()=>Find<GameOptions>().Close());Shot("Brilho-"+name+"-Gameplay");Add(GameOptions.Open);
        }
        Add(()=>{GamePreferences.Brightness=1;Find<GameOptions>().Close();});
        Add(()=>
        {
            typeof(DeliveryManager).GetMethod("HideDeliveryNotice",Private).Invoke(DM,null);
            var weather=DM.gridManager.weatherManager;typeof(WeatherManager).GetField("isRaining",Private).SetValue(weather,true);
            typeof(WeatherManager).GetMethod("UpdateWeatherInterface",Private).Invoke(weather,null);
            (typeof(WeatherManager).GetField("WeatherChanged",Private).GetValue(weather) as Action<bool>)?.Invoke(true);
        },.8f);Shot("21-Aviso-de-chuva");
        Add(()=>DM.ShowPenaltyNotice("Multa de trânsito • Respeite o sinal vermelho e a faixa de pedestres."));Shot("22-Aviso-de-multa-previa");
        Add(()=>DM.ShowServiceNotice("Manutenção","Veículo pronto para seguir a rota.",0));Shot("23-Aviso-de-servico-previa");
        Add(()=>{typeof(DeliveryManager).GetMethod("HideDeliveryNotice",Private).Invoke(DM,null);DM.gridManager.maintenanceManager.AddCollisionWear(100);},.3f);
        Add(()=>{var recovery=Find<VehicleRecoveryManager>();if(recovery.State==VehicleRecoveryManager.RecoveryState.Idle)recovery.TryOpenRecovery();});Shot("24-Atendimento-e-assistencia");
        Add(()=>SceneManager.LoadScene("Game"),2);Add(()=>{DM.StartGame();var coach=Find<PhaseCoach>();if(coach!=null)coach.enabled=false;},1);
        Add(()=>typeof(DeliveryManager).GetMethod("ShowPhaseResult",Private).Invoke(DM,null));Shot("25-Resultado-da-fase-previa");
        Add(()=>{Time.timeScale=1;SceneManager.LoadScene("Tutorial");},3);Shot("26-Treinamento-guiado");
    }
    static Button CheckDrivingModeTool(bool manual)
    {
        var hud = Find<CornerGameplayHud>();
        var item = hud.toolRail.transform.Find("ModoDeDirecao");
        var button = item != null ? item.GetComponent<Button>() : null;
        if (button == null || !button.gameObject.activeInHierarchy || !button.IsInteractable() ||
            DM.gridManager.ManualDriver.ManualEnabled != manual ||
            button.GetComponentInChildren<TMPro.TMP_Text>().text != (manual ? "Manual" : "Automático") ||
            item.Find("Ícone da direção").GetComponent<Image>().sprite?.name != (manual ? "driving-mode-wheel" : "driving-mode-shift"))
            throw new Exception("Estado do seletor de direção no HUD incorreto.");
        return button;
    }
    static void CheckPlannerTabClearance()
    {
        var hud=Find<CornerGameplayHud>();
        var rail=(RectTransform)hud.toolRail.transform;
        var tab=(RectTransform)DM.gridManager.routeInfoManager.PlannerToggle.transform;
        var parent=(RectTransform)tab.parent;
        float railBottom=parent.InverseTransformPoint(rail.TransformPoint(rail.rect.min)).y;
        float tabTop=parent.InverseTransformPoint(tab.TransformPoint(tab.rect.max)).y;
        int visibleRows=Array.FindAll(rail.GetComponentsInChildren<Button>(true), button=>button.gameObject.activeInHierarchy).Length;
        if(visibleRows!=4||!tab.gameObject.activeInHierarchy||railBottom-tabTop<10)
            throw new Exception("A aba Rota se sobrepõe às quatro ferramentas ("+visibleRows+" linhas, espaço "+(railBottom-tabTop)+").");
        File.AppendAllText(Log,"PASS aba Rota separada do menu com quatro ferramentas\n");
    }
    static void OpenFleetFromButton()
    {
        var button = Array.Find(UnityEngine.Object.FindObjectsByType<Button>(FindObjectsInactive.Include),
            item => item.gameObject.activeInHierarchy && item.name == "CompararVeiculos");
        if (button == null) throw new Exception("Botão Comparar veículos ausente.");
        button.onClick.Invoke();
    }

    static void CheckFleet(string scenario)
    {
        var art = Array.FindAll(UnityEngine.Object.FindObjectsByType<VehicleArtwork>(),
            item => item.transform.root.name == "ComparacaoVeiculos");
        if (!FleetComparison.BlocksInput || art.Length != 3 ||
            Array.Exists(art, item => item.transform.Find("SpriteVisual0")?.GetComponent<Image>()?.sprite == null))
            throw new Exception("Comparador sem as três imagens em "+scenario);
        File.AppendAllText(Log,"PASS comparação com bicicleta, van e van elétrica em "+scenario+"\n");
    }
    static void CheckToolbarArtwork()
    {
        var sketch = DM.gridManager.RouteSketch;
        if (!sketch.IsDrawing || !sketch.toolbar.activeInHierarchy || !sketch.cancelButton.IsInteractable() ||
            sketch.undoButton.IsInteractable() || sketch.clearButton.IsInteractable())
            throw new Exception("Estados dos botões não correspondem ao rascunho vazio.");
        foreach (var button in new[] { sketch.undoButton, sketch.clearButton, sketch.generateButton, sketch.applyButton, sketch.cancelButton })
        {
            var image = button.targetGraphic as Image;
            if (image == null || image.sprite == null || image.sprite.name != "interface-hud" ||
                image.overrideSprite != image.sprite || image.material != image.defaultMaterial ||
                image.type != Image.Type.Sliced || button.colors.disabledColor.a < .99f)
                throw new Exception("O fundo do botão voltou ao estilo branco: " + button.name);
        }
        File.AppendAllText(Log, "PASS cinco botões com fundo escuro e estados ativo/inativo legíveis\n");
        sketch.Cancel();
    }

    static void CheckCapiTab()
    {
        var guide = Find<GuidedTraining>();
        var controller = Find<FirstDayTraining>();
        var collapse = Array.Find(guide.card.GetComponentsInChildren<Button>(true), item => item.name == "Recolher");
        var tab = guide.transform.Find("AbaDaCapi").GetComponent<Button>();
        collapse.onClick.Invoke();
        if (guide.card.gameObject.activeSelf || !tab.gameObject.activeInHierarchy)
            throw new Exception("A caixa da Capi não recolheu em uma aba.");
        controller.Progress.Observe("mission.started");
        tab.onClick.Invoke();
        if (!guide.card.gameObject.activeInHierarchy || tab.gameObject.activeSelf ||
            guide.instruction.text != controller.Progress.Current.Instruction)
            throw new Exception("A aba da Capi não restaurou a instrução atual.");
        File.AppendAllText(Log, "PASS aba da Capi recolhe, mantém o progresso e reabre na etapa atual\n");
    }
    static void CheckDraggedRoute()
    {
        var grid = DM.gridManager;
        var sketch = grid.RouteSketch;
        var navigation = grid.Navigation;
        var origin = grid.VehicleCell;
        var first = origin.ServiceEntrance;
        GridCell second = null;
        foreach (var delta in new[] { Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left })
        {
            var candidate = first == null ? null : grid.GetCell(first.row + delta.y, first.column + delta.x);
            if (candidate == null || candidate == origin || !grid.CanSketchStep(first, candidate)) continue;
            second = candidate;
            break;
        }
        if (!sketch.IsDrawing || first == null || second == null) throw new Exception("Mapa indisponível para testar o arrasto.");
        Vector2 ScreenPoint(Vector3 point) => RectTransformUtility.WorldToScreenPoint(null, point);
        var start = ScreenPoint(origin.transform.position);
        var pointer = new PointerEventData(EventSystem.current)
        {
            button = PointerEventData.InputButton.Left, pressPosition = start, position = start
        };
        int before = sketch.Draft.Count;
        navigation.OnBeginDrag(pointer);
        pointer.position = ScreenPoint(first.transform.position);
        navigation.OnDrag(pointer);
        Vector2 direction = (second.transform.localPosition - first.transform.localPosition).normalized;
        Vector3 offset = TrafficRoadNetwork.RightLane(direction, grid.cellSize);
        pointer.position = ScreenPoint(second.transform.position + grid.gridParent.TransformVector(offset));
        navigation.OnDrag(pointer);
        navigation.OnEndDrag(pointer);
        if (sketch.Draft.Count < 2 || sketch.Draft[0] != first || sketch.Draft[1] != second)
            throw new Exception("Um arrasto contínuo não percorreu os dois trechos esperados.");
        sketch.Undo();
        if (sketch.Draft.Count != before) throw new Exception("Desfazer não restaurou o traçado anterior.");
        File.AppendAllText(Log, "PASS arrasto contínuo atravessa dois trechos e Desfazer remove o gesto inteiro\n");

        var hud = Find<CornerGameplayHud>();
        foreach (var button in new[] { hud.collapseTools, hud.offscreenButton, grid.routeInfoManager.PlannerToggle,
            sketch.drawButton, sketch.applyButton, hud.toolRail.GetComponentInChildren<Button>(true) })
        {
            if (button == null || button.targetGraphic is not Image background || background.sprite == null ||
                background.sprite.name != "interface-hud" || background.type != Image.Type.Sliced)
                throw new Exception("Botão de gameplay sem o PNG de fundo.");
        }
        File.AppendAllText(Log, "PASS botões de gameplay usam o PNG com fatiamento de 9 partes\n");
        sketch.Cancel();
    }
    static void CheckNoticeIcon(GameObject panel, string spriteName)
    {
        var icon = panel.GetComponentInChildren<GameplayNoticeIllustration>();
        if (icon == null || !icon.isActiveAndEnabled || icon.color.a < .99f || icon.sprite == null ||
            icon.sprite.name != spriteName || icon.canvasRenderer.GetInheritedAlpha() <= .05f)
            throw new Exception("Ilustração de aviso invisível: " + spriteName);
        File.AppendAllText(Log, "PASS " + spriteName + " visível\n");
    }
    static void Add(Action action,double delay=.4){steps.Add(()=>{action();next=EditorApplication.timeSinceStartup+delay;});}
    static void Shot(string name){Add(()=>{CityLandscapeReview.Capture("Estilo-"+name);if(name.StartsWith("02-")||name.StartsWith("15-"))CityLandscapeReview.Capture("Estilo-"+name+"-1024",1024,768);File.AppendAllText(Log,"CAPTURA "+name+"\n");},.1);}
    static void Tick()
    {
        if(!EditorApplication.isPlaying||Time.realtimeSinceStartup<3||EditorApplication.timeSinceStartup<next)return;
        try{if(steps==null)BuildSteps();if(index>=steps.Count){Finish(0);return;}steps[index++]();}
        catch(Exception error){File.AppendAllText(Log,error+"\n");Debug.LogException(error);Finish(1);}
    }
    static void Finish(int code)
    {
        if (SessionState.GetString(Key+"Mode", "") == "map-driving-mode")
        {
            if (SessionState.GetBool(Key+"DrivingExists",false))
                PlayerPrefs.SetInt(DrivingModeKey,SessionState.GetInt(Key+"DrivingMode",0));
            else PlayerPrefs.DeleteKey(DrivingModeKey);
        }
        if (SessionState.GetBool(Key+"RestoreTraining", false))
        {
            var controller = Find<FirstDayTraining>();
            if (controller != null) controller.enabled = false;
            if (SessionState.GetBool(Key+"TrainingExists", false))
                PlayerPrefs.SetString(TrainingProgressKey, SessionState.GetString(Key+"TrainingProgress", ""));
            else PlayerPrefs.DeleteKey(TrainingProgressKey);
            SessionState.EraseBool(Key+"RestoreTraining");
        }
        GamePreferences.ReducedEffects=SessionState.GetBool(Key+"Effects",false);SessionState.SetBool(Key,false);EditorApplication.update-=Tick;
        GamePreferences.Brightness=SessionState.GetFloat(Key+"Brightness",1);
        if(!SessionState.GetBool(Key+"BrightnessExists",false))PlayerPrefs.DeleteKey("UrbanLinkFlow.Settings.Brightness");
        PlayerPrefs.Save();File.AppendAllText(Log,"RESULTADO "+(code==0?"PASS":"FAIL")+"\n");
        EditorSceneManager.playModeStartScene=AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/MainMenu.unity");
        if (Application.isBatchMode) EditorApplication.Exit(code);
        else EditorApplication.isPlaying = false;
    }
}
