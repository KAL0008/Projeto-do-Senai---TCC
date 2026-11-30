using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DefaultExecutionOrder(750)]
public sealed class CornerGameplayHud : MonoBehaviour
{
    public GridManager grid;
    public RectTransform progressCard, conditionCard;
    public Image parcelIcon, clockIcon, energyIcon, wearIcon;
    public CanvasGroup toolRail;
    public Button collapseTools, offscreenButton;
    public TMP_Text offscreenLabel, toolHint;
    public Image offscreenArrow;
    public GameObject hintPanel;
    [Header("Textos e ícones do HUD")]
    [SerializeField] string phaseGoalsCaption = "Metas da fase";
    [SerializeField] string deadlineCaption = "Prazo";
    [SerializeField] string overdueCaption = "em atraso";
    [SerializeField] string batteryCaption = "Bateria";
    [SerializeField] string fuelCaption = "Combustível";
    [SerializeField] Sprite batterySprite, fuelSprite;
    GridCell offscreenTarget;
    GridCell cachedCenter,cachedFuel,cachedWorkshop;
    bool collapsed;
    GameObject rainBadge;
    Image walletIcon;
    Image toolsToggleIcon;
    Button[] mapTools;
    Button driveModeTool;
    TMP_Text driveModeCaption;
    Image driveModeIcon;
    Sprite steeringWheel, gearShift;
    static readonly Color RainBlue = new Color32(146, 218, 255, 255);
    readonly Vector3[] corners=new Vector3[4];
    void Start()
    {
        collapseTools.onClick.AddListener(ToggleTools);
        offscreenButton.onClick.AddListener(FocusOrder);
        if(offscreenArrow!=null)
        {
            offscreenArrow.enabled = SetProgressIcon(offscreenArrow, CenterIcon.Kind.Arrow);
        }
        hintPanel.SetActive(false);
        LabelMapTools();
        BuildDriveModeTool();
        mapTools=toolRail!=null?toolRail.GetComponentsInChildren<Button>(true):System.Array.Empty<Button>();
        SetProgressIcon(parcelIcon, CenterIcon.Kind.Parcel);
        SetProgressIcon(clockIcon, CenterIcon.Kind.Clock);
        var wallet = new GameObject("IconeSaldo", typeof(RectTransform), typeof(Image));
        wallet.layer = progressCard.gameObject.layer;
        wallet.transform.SetParent(progressCard, false);
        walletIcon = wallet.GetComponent<Image>();
        walletIcon.enabled = SetProgressIcon(walletIcon, CenterIcon.Kind.Wallet);
        if(GetComponent<GameplayBackgroundSkin>()==null)gameObject.AddComponent<GameplayBackgroundSkin>();

    }

    void BuildDriveModeTool()
    {
        if (toolRail == null || grid == null || grid.ManualDriver == null || TrainingSession.Active) return;
        var driver = grid.ManualDriver;
        driveModeTool = GameOptions.MakeButton(toolRail.transform, "Modo de direção", 0, 0, 1, 1, driver.ToggleMode);
        driveModeTool.name = "ModoDeDirecao";
        driveModeTool.gameObject.layer = toolRail.gameObject.layer;
        driveModeTool.navigation = new Navigation { mode = Navigation.Mode.None };
        driveModeCaption = driveModeTool.GetComponentInChildren<TMP_Text>();
        driveModeCaption.gameObject.layer = toolRail.gameObject.layer;
        driveModeCaption.textWrappingMode = TextWrappingModes.NoWrap;
        GameplayBackgroundSkin.ButtonSurface(driveModeTool, GameplayBackgroundSkin.Cyan);

        steeringWheel = SpriteArt.Get("driving-mode-wheel");
        gearShift = SpriteArt.Get("driving-mode-shift");
        var icon = new GameObject("Ícone da direção", typeof(RectTransform), typeof(Image));
        icon.layer = toolRail.gameObject.layer;
        icon.transform.SetParent(driveModeTool.transform, false);
        driveModeIcon = icon.GetComponent<Image>();
        driveModeIcon.raycastTarget = false;
        driveModeIcon.preserveAspect = true;
        var rect = driveModeIcon.rectTransform;
        rect.anchorMin = new Vector2(.05f, .22f);
        rect.anchorMax = new Vector2(.21f, .78f);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        UpdateDriveModeTool();
    }

    void UpdateDriveModeTool()
    {
        if (driveModeTool == null) return;
        var driver = grid.ManualDriver;
        bool show = !grid.DrawingRoute && (grid.routeInfoManager == null || !grid.routeInfoManager.IsPlannerOpen);
        driveModeTool.gameObject.SetActive(show);
        driveModeTool.interactable = driver.CanChangeDrivingMode && (!driver.ManualEnabled || !grid.IsMoving());
        driveModeCaption.text = driver.ManualSwitchPending ? "Parando…" : driver.ManualEnabled ? "Manual" : "Automático";
        driveModeIcon.sprite = driver.ManualEnabled ? steeringWheel : gearShift;
    }

    static bool SetProgressIcon(Image image, CenterIcon.Kind kind)
    {
        var sprite = CenterIcon.GetColoredArtwork(kind) ?? CenterIcon.GetArtwork(kind.ToString());
        if (image == null || sprite == null) return false;
        image.sprite = sprite;
        image.material = null;
        image.color = Color.white;
        image.preserveAspect = true;
        image.raycastTarget = false;
        return true;
    }

    void LabelMapTools()
    {
        if (toolRail == null) return;
        var rail = (RectTransform)toolRail.transform;
        rail.anchorMin = new Vector2(.855f, rail.anchorMin.y);
        rail.anchorMax = new Vector2(.983f, rail.anchorMax.y);
        foreach (var button in toolRail.GetComponentsInChildren<Button>(true))
        {
            string caption = button.name switch
            {
                "LocalizarVeiculo" => "Meu veículo",
                "VerCidade" => "Ver cidade",
                "DesenharRota" => "Desenhar rota",
                _ => null
            };
            if (caption == null) continue;
            var hint = button.GetComponent<HudToolHint>();
            if (hint != null) hint.caption = button.name == "LocalizarVeiculo" ? "Centralizar no seu veículo" : button.name == "VerCidade" ? "Mostrar a cidade inteira" : "Traçar o caminho até a entrega";
            var label = button.GetComponentInChildren<TMP_Text>(true);
            if (label == null)
            {
                var child = new GameObject("NomeDaFerramenta", typeof(RectTransform), typeof(TextMeshProUGUI));
                child.layer = button.gameObject.layer;
                child.transform.SetParent(button.transform, false);
                label = child.GetComponent<TextMeshProUGUI>();
                label.font = toolHint.font;
            }
            label.gameObject.SetActive(true);
            label.enabled = true;
            label.text = caption;
            label.color = UrbanLinkPalette.SoftWhite;
            label.fontSize = 20;
            label.enableAutoSizing = false;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.alignment = TextAlignmentOptions.MidlineLeft;
            label.raycastTarget = false;
            label.rectTransform.anchorMin = new Vector2(.26f, .05f);
            label.rectTransform.anchorMax = new Vector2(.97f, .95f);
            label.rectTransform.offsetMin = label.rectTransform.offsetMax = Vector2.zero;
            foreach (var icon in button.GetComponentsInChildren<Image>(true))
            {
                if (icon == button.targetGraphic || icon.transform == button.transform || icon.sprite == null) continue;
                icon.rectTransform.anchorMin = new Vector2(.05f, .25f);
                icon.rectTransform.anchorMax = new Vector2(.21f, .75f);
                icon.rectTransform.offsetMin = icon.rectTransform.offsetMax = Vector2.zero;
                icon.preserveAspect = true;
                icon.raycastTarget = false;
            }
        }
    }
    public void SetToolsToggleIcon(Image icon)
    {
        toolsToggleIcon = icon;
        UpdateToolsToggleIcon();
    }
    void UpdateToolsToggleIcon()
    {
        if (toolsToggleIcon == null) return;
        toolsToggleIcon.rectTransform.localRotation = Quaternion.Euler(0, 0, collapsed ? 90 : -90);
    }
    void OnDestroy(){if(collapseTools!=null)collapseTools.onClick.RemoveListener(ToggleTools);if(offscreenButton!=null)offscreenButton.onClick.RemoveListener(FocusOrder);}
    public void ToggleTools(){collapsed=!collapsed;UpdateToolsToggleIcon();hintPanel.SetActive(false);}
    public void ShowHint(string text){HideHint();}
    public void HideHint(){if(hintPanel!=null)hintPanel.SetActive(false);}
    public void FocusOrder(){if(offscreenTarget!=null&&grid!=null&&grid.Navigation!=null&&grid.Navigation.CanNavigate)grid.Navigation.FocusCell(offscreenTarget);}
    public void PositionLocator(RectTransform help)
    {
        if(offscreenButton==null)return;
        var rect=(RectTransform)offscreenButton.transform;var parent=rect.parent as RectTransform;if(parent==null)return;
        float inset=180;
        if(help!=null&&help.gameObject.activeInHierarchy)
        {
            var bounds=RectTransformUtility.CalculateRelativeRectTransformBounds(parent,help);
            inset=Mathf.Max(inset,parent.rect.yMax-bounds.min.y+16);
        }
        rect.anchorMin=rect.anchorMax=Vector2.one;rect.pivot=Vector2.one;
        rect.sizeDelta=new Vector2(Mathf.Clamp(parent.rect.width*.15f,240,300),72);
        rect.anchoredPosition=new Vector2(-24,-inset);
    }
    void LateUpdate()
    {
        if(grid==null||!grid.HasMap)return;
        bool visible=grid.Navigation!=null&&grid.Navigation.CanNavigate;

        if(toolRail!=null){toolRail.alpha=visible&&!collapsed?1:0;toolRail.interactable=toolRail.blocksRaycasts=visible&&!collapsed;}
        UpdateDriveModeTool();
        FitToolRail();
        grid.routeInfoManager?.LayoutPlannerToggle(toolRail);
        if(!visible||collapsed)hintPanel.SetActive(false);
        var dm=grid.deliveryManager;bool cargo=dm.HasActiveDelivery();
        progressCard.anchorMin=new Vector2(.016f,cargo?.819f:.872f);
        dm.deliveriesText.text=(dm.IsFreePlay?"Entregas":phaseGoalsCaption)+"   "+dm.GetCompletedDeliveries()+(dm.IsFreePlay?"":"/"+dm.GetDeliveriesToFinish());
        Row(dm.deliveriesText.rectTransform,cargo?.68f:.51f,.96f);
        PlaceIcon(parcelIcon.rectTransform,cargo?.71f:.57f,cargo?.93f:.91f);
        clockIcon.gameObject.SetActive(cargo);dm.timerText.gameObject.SetActive(cargo);
        if(cargo)
        {
            Row(dm.timerText.rectTransform,.37f,.66f);
            PlaceIcon(clockIcon.rectTransform,.42f,.62f);
            dm.timerText.text=deadlineCaption+"   "+(dm.IsTimeExpired()?overdueCaption:Mathf.CeilToInt(dm.GetCurrentDeliveryTime())+" s");
            if (dm.IsTimeExpired()) dm.timerText.color = new Color32(255, 209, 122, 255);
        }
        UpdateRainBadge(visible && grid.weatherManager != null && grid.weatherManager.IsRaining());
        if (dm.moneyManager != null && dm.moneyManager.moneyText != null)
        {
            var balance = dm.moneyManager.moneyText;
            Row(balance.rectTransform,.06f,cargo?.35f:.48f);
            PlaceIcon(walletIcon.rectTransform,.10f,cargo?.30f:.40f);
        }
        walletIcon.gameObject.SetActive(dm.moneyManager != null && dm.moneyManager.moneyText != null);
        var vm=grid.vehicleManager;
        bool energy=vm!=null&&grid.fuelManager!=null&&grid.fuelManager.ConsumesFuel(vm.currentVehicle);
        bool showWear = MaintenanceManager.WearEnabledForPhase(dm.FaseAtual,TrainingSession.Active,dm.IsFreePlay);
        if (conditionCard != null)
        {
            conditionCard.gameObject.SetActive(!grid.DrawingRoute && (showWear || energy));
            conditionCard.anchorMax =new Vector2(.166f,energy && showWear ? .14f : .092f);
        }
        energyIcon.gameObject.SetActive(energy);
        wearIcon.gameObject.SetActive(showWear);
        grid.maintenanceManager.conditionText.gameObject.SetActive(showWear);
        if(energy)
        {
            bool electric = vm.currentVehicle == VehicleManager.VehicleType.ElectricVan;
            var customIcon = electric ? batterySprite : fuelSprite;
            var theme = UrbanVisualTheme.Current;
            if (customIcon != null || theme != null)
                energyIcon.sprite = customIcon != null ? customIcon : electric ? theme.batteryIcon : theme.fuelIcon;
            var label=grid.fuelManager.fuelText;label.enabled=true;label.gameObject.SetActive(true);
            Row(label.rectTransform, showWear ? .51f : .12f, .88f);
            PlaceIcon(energyIcon.rectTransform, showWear ? .55f : .15f, .85f);
            label.text=(electric?batteryCaption:fuelCaption)+"   "+Mathf.RoundToInt(grid.fuelManager.GetPercentage(vm.currentVehicle))+"%";
        }
        else if(grid.fuelManager!=null&&grid.fuelManager.fuelText!=null)grid.fuelManager.fuelText.gameObject.SetActive(false);
        Row(grid.maintenanceManager.conditionText.rectTransform,energy?.08f:.12f,energy?.49f:.88f);
        PlaceIcon(wearIcon.rectTransform,energy?.12f:.15f,energy?.43f:.85f);
        UpdateOffscreen(visible&&!(grid.routeInfoManager!=null&&grid.routeInfoManager.IsPlannerOpen));
    }
    void FitToolRail()
    {
        if(toolRail==null||mapTools==null)return;int count=0;
        foreach(var button in mapTools)if(button.gameObject.activeSelf)count++;
        var rail=(RectTransform)toolRail.transform;
        rail.anchorMin=new Vector2(.855f,.615f);rail.anchorMax=new Vector2(.983f,.615f);rail.pivot=new Vector2(.5f,1);
        rail.sizeDelta=new Vector2(0,36+count*62+Mathf.Max(0,count-1)*8);rail.anchoredPosition=Vector2.zero;
        int row=0;foreach(var button in mapTools)
        {
            if(!button.gameObject.activeSelf)continue;var rect=(RectTransform)button.transform;
            rect.anchorMin=new Vector2(.06f,1);rect.anchorMax=new Vector2(.94f,1);rect.pivot=new Vector2(.5f,1);
            rect.sizeDelta=new Vector2(0,62);rect.anchoredPosition=new Vector2(0,-18-row++*70);
        }
    }
    void UpdateRainBadge(bool visible)
    {
        if (rainBadge == null && visible)
        {
            rainBadge = new GameObject("Indicador de chuva", typeof(RectTransform), typeof(Image));
            rainBadge.layer = progressCard.gameObject.layer;
            var root = (RectTransform)rainBadge.transform;
            root.SetParent(progressCard, false);
            root.anchorMin = root.anchorMax = Vector2.zero;
            root.pivot = new Vector2(0f, 1f);
            root.anchoredPosition = new Vector2(0f, -10f);
            root.sizeDelta = new Vector2(111f, 29f);
            var panel = rainBadge.GetComponent<Image>();
            var surface = progressCard.GetComponent<Image>();
            if (surface != null) { panel.sprite = surface.sprite; panel.type = surface.type; }
            panel.color = UrbanLinkPalette.DarkPurple;
            GameplayBackgroundSkin.Surface(root, RainBlue);
            panel.raycastTarget = false;

            var sourceIcon = grid.weatherManager.rainIcon;
            var sourceImage = sourceIcon != null ? sourceIcon.GetComponentInChildren<Image>(true) : null;
            if (sourceImage != null && sourceImage.sprite != null)
            {
                var icon = new GameObject("Nuvem", typeof(RectTransform), typeof(Image));
                icon.layer = rainBadge.layer;
                var image = icon.GetComponent<Image>();
                image.rectTransform.SetParent(root, false);
                image.rectTransform.anchorMin = image.rectTransform.anchorMax = new Vector2(0f, .5f);
                image.rectTransform.anchoredPosition = new Vector2(17f, 0f);
                image.rectTransform.sizeDelta = Vector2.one * 21f;
                image.sprite = sourceImage.sprite;
                image.preserveAspect = true;
                image.raycastTarget = false;
            }
            var label = new GameObject("Chuva", typeof(RectTransform), typeof(TextMeshProUGUI));
            label.layer = rainBadge.layer;
            var text = label.GetComponent<TextMeshProUGUI>();
            text.rectTransform.SetParent(root, false);
            text.rectTransform.anchorMin = Vector2.zero;
            text.rectTransform.anchorMax = Vector2.one;
            text.rectTransform.offsetMin = new Vector2(34f, 0f);
            text.rectTransform.offsetMax = new Vector2(-6f, 0f);
            text.font = grid.deliveryManager.timerText.font;
            text.fontSize = 17f;
            text.fontStyle = FontStyles.Bold;
            text.alignment = TextAlignmentOptions.MidlineLeft;
            text.color = RainBlue;
            text.raycastTarget = false;
            text.text = "Chuva";
        }
        if (rainBadge != null && rainBadge.activeSelf != visible) rainBadge.SetActive(visible);
    }
    static void Row(RectTransform r,float y,float top){r.anchorMin=new Vector2(.25f,y);r.anchorMax=new Vector2(.95f,top);r.offsetMin=r.offsetMax=Vector2.zero;}
    static void PlaceIcon(RectTransform r,float y,float top){r.anchorMin=new Vector2(.075f,y);r.anchorMax=new Vector2(.19f,top);r.offsetMin=r.offsetMax=Vector2.zero;}
    bool MarkerVisible(GridCell cell,out Vector2 screen)
    {
        var marker=cell.DeliveryMarkerVisualBounds;var canvas=marker.GetComponentInParent<Canvas>();var camera=canvas!=null&&canvas.renderMode!=RenderMode.ScreenSpaceOverlay?canvas.worldCamera:null;
        screen=RectTransformUtility.WorldToScreenPoint(camera,marker.TransformPoint(marker.rect.center));
        var view=(RectTransform)grid.mapArea;view.GetWorldCorners(corners);
        Vector2 a=RectTransformUtility.WorldToScreenPoint(camera,corners[0]),b=RectTransformUtility.WorldToScreenPoint(camera,corners[2]);
        var safe=Rect.MinMaxRect(a.x+25,a.y+25,b.x-25,b.y-25);
        marker.GetWorldCorners(corners);
        foreach (var corner in corners)
            if (!safe.Contains(RectTransformUtility.WorldToScreenPoint(camera, corner))) return false;
        return safe.Contains(screen)&&!grid.Navigation.PointCoveredByInterface(screen);
    }
    void UpdateOffscreen(bool visible)
    {
        offscreenTarget=null;float nearest=float.MaxValue;
        var plan = grid.LogisticsPlan;
        if(visible&&!grid.DrawingRoute)
            foreach(var cell in grid.GetPendingDestinations())
            {
                if(cell==null || plan != null && plan.OperationActive && !cell.IsNextDelivery)continue;
                float distance=(((RectTransform)cell.transform).anchoredPosition-grid.RecoveryVehiclePosition).sqrMagnitude;
                if(grid.SelectedDestination==cell)distance=-1;
                if(distance>=nearest)continue;nearest=distance;offscreenTarget=cell;
            }
        if(visible&&!grid.DrawingRoute)
        {
            var destination = grid.AutomaticRouteDestination ?? grid.SelectedDestination;
            if (destination != null && (destination.IsFuelStation() || destination.IsWorkshop()))
                offscreenTarget = destination != grid.VehicleCell ? destination : null;
            else if (offscreenTarget == null && !grid.IsAtDistributionCenter() &&
                !(TrainingSession.Active && grid.IsAtWorkshop())) offscreenTarget = grid.DistributionCenter;
            if(cachedCenter!=grid.DistributionCenter)
            {
                cachedCenter=grid.DistributionCenter;cachedFuel=cachedWorkshop=null;
                foreach(var cell in grid.gridParent.GetComponentsInChildren<GridCell>())
                {if(cell.IsFuelStation())cachedFuel=cell;if(cell.IsWorkshop())cachedWorkshop=cell;}
            }
            var vm=grid.vehicleManager;
            bool fuel=vm!=null&&grid.fuelManager!=null&&grid.fuelManager.ConsumesFuel(vm.currentVehicle)&&grid.fuelManager.GetPercentage(vm.currentVehicle)<=20;
            bool wear=grid.maintenanceManager!=null&&grid.maintenanceManager.GetCurrentCondition()<=25;
            if(fuel&&cachedFuel!=null)offscreenTarget=cachedFuel;
            else if(wear&&cachedWorkshop!=null)offscreenTarget=cachedWorkshop;
        }
        offscreenButton.gameObject.SetActive(offscreenTarget!=null);
        if(offscreenTarget==null)return;
        Vector2 delta=((RectTransform)offscreenTarget.transform).anchoredPosition-grid.RecoveryVehiclePosition;
        int distanceCells=Mathf.CeilToInt((Mathf.Abs(delta.x)+Mathf.Abs(delta.y))/Mathf.Max(1,grid.cellSize));
        offscreenLabel.enableAutoSizing=true;offscreenLabel.fontSizeMin=14;offscreenLabel.fontSizeMax=20;
        string targetName=offscreenTarget==grid.DistributionCenter?(plan!=null&&plan.HasDeparted&&plan.NextConfirmedDelivery==null?"Voltar ao Centro":"Centro"):offscreenTarget.IsFuelStation()?"Posto":offscreenTarget.IsWorkshop()?"Oficina":"Pedido "+offscreenTarget.DeliveryNumber;
        offscreenLabel.text=targetName+"\nLocalizar no mapa";
        offscreenArrow.rectTransform.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg);
    }
}







