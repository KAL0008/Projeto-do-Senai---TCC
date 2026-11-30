using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[DisallowMultipleComponent]
public sealed class ManualVehicleController : MonoBehaviour
{
    const string DrivingModePreference = "UrbanLink.ManualDriving";
    public GridManager grid;
    public GameplayShortcuts shortcuts;
    public CanvasGroup controls;
    public Button modeButton, deliverButton;
    public TMP_Text modeLabel, hint;
    [SerializeField] bool manualEnabled=true;
    [Header("Textos dos botões por estado")]
    [SerializeField] string manualModeText = "Usar automático";
    [SerializeField] string automaticModeText = "Usar manual";
    [SerializeField] string deliveringText = "Entregando...";
    [SerializeField] string stopToDeliverText = "Pare para entregar";
    [SerializeField] string confirmDeliveryText = "Confirmar entrega (Espaço)";
    [SerializeField] string deliveryLaneText = "Pare na faixa do endereço";
    [SerializeField] string replanText = "Parar para replanejar";
    [SerializeField] string showRouteText = "Mostrar rota (Enter)";
    [SerializeField] string resumeRouteText = "Continuar rota (Enter)";
    [SerializeField] string startRouteText = "Iniciar rota (Enter)";
    bool releaseRequired, spaceWasHeld;
    Vector2Int direction;
    public bool ManualEnabled => manualEnabled;
    public bool ManualSwitchPending { get; private set; }
    public bool CanChangeDrivingMode => CanSwitchMode && !ManualSwitchPending;
    bool TabletVehiclesOpen => modeButton != null && modeButton.gameObject.activeInHierarchy &&
        modeButton.GetComponentInParent<TabletTabsController>() != null;
    bool CanSwitchMode => grid != null && grid.HasMap && grid.deliveryManager != null &&
        grid.deliveryManager.HasPhaseStarted() && !grid.deliveryManager.IsPhaseCompleted() &&
        !grid.DrawingRoute && !grid.RecoveryActive && !grid.IsConfirmingDelivery &&
        !grid.CenterTransferActive && !GameOptions.BlocksInput && (CanControl || TabletVehiclesOpen);
    public Vector2Int Direction => direction;
    public bool WantsToContinue => ManualEnabled && CanControl && !releaseRequired && direction!=Vector2Int.zero;
    static bool Active(GameObject obj)=>obj!=null&&obj.activeInHierarchy;
    public bool CanControl
    {
        get
        {
            if(!isActiveAndEnabled || grid==null || !grid.HasMap || grid.DrawingRoute || grid.GameplaySuspended || grid.CenterTransferActive || Time.timeScale<=0 || GameOptions.BlocksInput)return false;
            var dm=grid.deliveryManager;
            if(dm==null || !dm.HasPhaseStarted() || dm.IsPhaseCompleted() || grid.RecoveryActive)return false;
            if(Active(dm.instructionsPanel)||Active(dm.phaseResultPanel)||Active(dm.deliveryResultPanel))return false;
            if(shortcuts!=null)
            {
                if(shortcuts.centerPanelManager!=null&&Active(shortcuts.centerPanelManager.centerPanel))return false;
                if(shortcuts.orderPreviewPanel!=null&&Active(shortcuts.orderPreviewPanel.previewPanel))return false;
                if(shortcuts.blockingPanels!=null)foreach(var panel in shortcuts.blockingPanels)if(Active(panel))return false;
            }
            var selected=EventSystem.current!=null?EventSystem.current.currentSelectedGameObject:null;
            return selected==null||(selected.GetComponent<TMP_InputField>()==null&&selected.GetComponent<InputField>()==null);
        }
    }
    void Awake()
    {
        if(!TrainingSession.Active&&GetComponent<ManualDrivingPractice>()==null)gameObject.AddComponent<ManualDrivingPractice>();
        if (!TrainingSession.Active && PlayerPrefs.HasKey(DrivingModePreference))
            manualEnabled = PlayerPrefs.GetInt(DrivingModePreference) != 0;
        if(grid==null)grid=GetComponent<GridManager>();
        if (!TrainingSession.Active && !PlayerPrefs.HasKey(DrivingModePreference) && PhaseProgress.SelectedPhase == 1)
            manualEnabled = false;
        if(modeButton!=null)modeButton.onClick.AddListener(ToggleMode);
        if(deliverButton!=null)deliverButton.onClick.AddListener(Deliver);
        // Space belongs to delivery, not a previously selected UI button.
        if(modeButton!=null)modeButton.navigation=new Navigation{mode=Navigation.Mode.None};
        if(deliverButton!=null)deliverButton.navigation=new Navigation{mode=Navigation.Mode.None};
    }
    void OnDestroy()
    {
        if(modeButton!=null)modeButton.onClick.RemoveListener(ToggleMode);
        if(deliverButton!=null)deliverButton.onClick.RemoveListener(Deliver);
    }
    public void RequireRelease(){releaseRequired=true;direction=Vector2Int.zero;}
    public void ToggleMode()
    {
        SetDrivingMode(!manualEnabled);
    }
    public void SetDrivingMode(bool manual)
    {
        if (!CanSwitchMode || manualEnabled == manual || ManualSwitchPending) return;
        if (manual && grid.IsMoving())
        {
            ManualSwitchPending = true;
            grid.deliveryManager.ShowOperationNotice("O veículo vai parar no próximo trecho seguro para trocar para manual.");
            return;
        }
        ApplyDrivingMode(manual);
    }

    public void CompleteManualSwitch()
    {
        if (!ManualSwitchPending) return;
        ManualSwitchPending = false;
        if (CanSwitchMode) ApplyDrivingMode(true);
    }

    public void CancelManualSwitch() => ManualSwitchPending = false;

    void ApplyDrivingMode(bool manual)
    {
        if (manualEnabled) grid.StopFreeDriving();
        if (manual) grid.TakeManualDrivingPose();
        manualEnabled = manual;
        RequireRelease();
        ClearSelection();
        if (!TrainingSession.Active)
        {
            PlayerPrefs.SetInt(DrivingModePreference, manual ? 1 : 0);
            PlayerPrefs.Save();
        }
        grid.deliveryManager.ShowOperationNotice(ManualEnabled?"Condução manual: WASD ou setas. Espaço entrega no endereço.":"Condução automática: escolha um destino e inicie a rota.");
    }
    void Deliver(){if(CanControl&&grid.ConfirmManualDelivery())ClearSelection();}
    static void ClearSelection(){if(EventSystem.current!=null)EventSystem.current.SetSelectedGameObject(null);}
    void OnApplicationFocus(bool focus){if(!focus)RequireRelease();}
    void OnApplicationPause(bool paused){if(paused)RequireRelease();}
    void Update()
    {
        ReadDirection(out var held,out bool space);
        if(held==Vector2Int.zero)releaseRequired=false;
        direction=held;
        if (TrainingSession.Active && !FirstDayTraining.AllowsDriving) { grid?.StopFreeDriving(); RequireRelease(); return; }
        if(!CanControl){grid?.StopFreeDriving();RequireRelease();return;}
        if(!ManualEnabled)return;
        if(space&&!grid.IsMoving()){Deliver();return;}
        if(!releaseRequired) grid.DriveFreely((Vector2)held, Time.deltaTime);
        else grid.StopFreeDriving();
    }
    void LateUpdate()
    {
        bool available=CanControl;
        if(controls!=null){controls.alpha=available?1:0;controls.interactable=controls.blocksRaycasts=available;}
        if (modeButton != null) modeButton.interactable = CanSwitchMode && !ManualSwitchPending;
        if (modeLabel != null)
            modeLabel.text = ManualEnabled
                ? "<b><color=#B7E637>MANUAL</color></b>   ·   " + manualModeText
                : "<b><color=#9CEAF5>AUTOMÁTICO</color></b>   ·   " + automaticModeText;
        if(deliverButton!=null)
        {
            bool deliveryAvailable = !TrainingSession.Active || FirstDayTraining.AllowsDelivery;
            bool nextStop = grid.IsAtDeliveryStreet &&
                (grid.LogisticsPlan == null || grid.LogisticsPlan.IsNextDelivery(grid.VehicleCell));
            bool show = available && ManualEnabled &&
                (grid.IsConfirmingDelivery || deliveryAvailable && nextStop);
            deliverButton.gameObject.SetActive(show);
            deliverButton.interactable=show&&grid.CanHandOverDelivery&&!grid.IsConfirmingDelivery;
            if(show)
            {
                deliverButton.transform.SetAsLastSibling();
                var label=deliverButton.GetComponentInChildren<TMP_Text>();
                if(label!=null)label.text=grid.IsConfirmingDelivery?deliveringText:grid.IsMoving()?stopToDeliverText:grid.CanHandOverDelivery?confirmDeliveryText:deliveryLaneText;
            }
        }
        if(hint!=null){hint.gameObject.SetActive(deliverButton==null||!deliverButton.gameObject.activeSelf);hint.text=!ManualEnabled?"Selecione o destino e inicie a rota":grid.CanHandOverDelivery?"Espaço: confirmar entrega":grid.IsWaitingForTraffic?"Aguardando passagem no trânsito":grid.IsVehicleDisabled?"Veículo imobilizado · solicite assistência":"WASD / setas: dirigir • Solte para parar";}
        if(shortcuts!=null&&shortcuts.routeActionButton!=null)
        {var label=shortcuts.routeActionButton.GetComponentInChildren<TMP_Text>();if(label!=null)label.text=grid.IsMoving()&&grid.LogisticsPlan!=null&&grid.LogisticsPlan.OperationActive?replanText:ManualEnabled?showRouteText:grid.LogisticsPlan!=null&&grid.LogisticsPlan.HasDeparted?resumeRouteText:startRouteText;}
    }
    void ReadDirection(out Vector2Int value,out bool space)
    {
        bool up=false,down=false,left=false,right=false;
        space=false;
#if ENABLE_INPUT_SYSTEM
        var k=Keyboard.current;
        if(k!=null)
        {
            up=k.wKey.isPressed||k.upArrowKey.isPressed;down=k.sKey.isPressed||k.downArrowKey.isPressed;
            left=k.aKey.isPressed||k.leftArrowKey.isPressed;right=k.dKey.isPressed||k.rightArrowKey.isPressed;
            bool heldSpace=k.spaceKey.isPressed;space=heldSpace&&!spaceWasHeld;spaceWasHeld=heldSpace;
        }
#else
        up=Input.GetKey(KeyCode.W)||Input.GetKey(KeyCode.UpArrow);down=Input.GetKey(KeyCode.S)||Input.GetKey(KeyCode.DownArrow);
        left=Input.GetKey(KeyCode.A)||Input.GetKey(KeyCode.LeftArrow);right=Input.GetKey(KeyCode.D)||Input.GetKey(KeyCode.RightArrow);
        space=Input.GetKeyDown(KeyCode.Space);
#endif
        value=new Vector2Int((right?1:0)-(left?1:0),(up?1:0)-(down?1:0));
    }
}
