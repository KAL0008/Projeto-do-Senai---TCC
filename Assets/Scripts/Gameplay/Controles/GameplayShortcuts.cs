using UnityEngine;
using System.Collections.Generic;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[DefaultExecutionOrder(-100)]
public class GameplayShortcuts : MonoBehaviour
{
    [Header("Managers")]
    public GridManager gridManager;
    public DeliveryManager deliveryManager;
    public CenterPanelManager centerPanelManager;
    public RouteInfoManager routeInfoManager;
    public OrderPreviewPanel orderPreviewPanel;
    public FuelManager fuelManager;
    public MaintenanceManager maintenanceManager;

    private Button serviceActionButton;
    public Button ServiceActionButton => serviceActionButton;
    private TMP_Text serviceActionText;

    [Header("Botões equivalentes aos atalhos")]
    public Button centerActionButton;
    public Button routeActionButton;
    public Button closeCenterButton;

    [Header("Outras janelas que bloqueiam os atalhos")]
    public GameObject[] blockingPanels;
    public bool HasPanelToClose => CanCloseCurrentPanel();
    bool PlannerCoversActions => routeInfoManager != null
        && (routeInfoManager.IsPlannerOpen || Active(routeInfoManager.planningPanel));

    void Start()
    {
        var canvas = centerActionButton != null ? centerActionButton.GetComponentInParent<Canvas>().rootCanvas : null;
        if (canvas != null)
        {
            serviceActionButton = GameOptions.MakeButton(centerActionButton.transform.parent, "Serviço do veículo", 0, .01f, .30f, .42f, PerformService);
            var sourceRect=(RectTransform)centerActionButton.transform;
            var serviceRect=(RectTransform)serviceActionButton.transform;
            serviceRect.anchorMin=sourceRect.anchorMin;serviceRect.anchorMax=sourceRect.anchorMax;
            serviceRect.pivot=sourceRect.pivot;serviceRect.offsetMin=sourceRect.offsetMin;serviceRect.offsetMax=sourceRect.offsetMax;
            serviceActionText = serviceActionButton.GetComponentInChildren<TMP_Text>();
            serviceActionText.enableAutoSizing = true;
            serviceActionText.fontSizeMin = 16; serviceActionText.fontSizeMax = 22;
            serviceActionButton.gameObject.SetActive(false);
        }
        RefreshHints();
    }

    void PerformService()
    {
        if (GameOptions.BlocksInput) return;
        if (CanShowMaintenanceShortcut() && maintenanceManager.CanPerformMaintenanceNow()) maintenanceManager.PerformMaintenance();
        else if (CanShowStationFuelShortcut() && fuelManager.CanRefuelNow()) fuelManager.Refuel();
        RefreshHints();
    }

    void RefreshServiceButton(bool stationFuel, bool maintenance)
    {
        if (serviceActionButton == null) return;
        if (PlannerCoversActions)
        {
            serviceActionButton.gameObject.SetActive(false);
            return;
        }
        bool context = !IsTyping() && CanPlay() && !HasOpenPanel()
            && (gridManager.IsAtWorkshop() || gridManager.IsAtFuelStation());
        bool needed = stationFuel || maintenance;
        serviceActionButton.gameObject.SetActive(needed || context);
        bool available = maintenance ? maintenanceManager.CanPerformMaintenanceNow() : stationFuel && fuelManager.CanRefuelNow();
        serviceActionButton.interactable = available;
        if (maintenance) serviceActionText.text = maintenanceManager.GetMaintenanceShortcutText();
        else if (stationFuel) serviceActionText.text = fuelManager.GetRefuelShortcutText();
        else if (context && gridManager.IsAtWorkshop()) serviceActionText.text = "Oficina · Veículo em dia";
        else if (context && fuelManager != null && gridManager.vehicleManager != null)
            serviceActionText.text = !fuelManager.ConsumesFuel(gridManager.vehicleManager.currentVehicle) ? "Bicicleta · Não usa combustível"
                : gridManager.vehicleManager.currentVehicle == VehicleManager.VehicleType.ElectricVan ? "Posto · Bateria cheia" : "Posto · Tanque cheio";
        if(serviceActionButton.targetGraphic!=null)serviceActionButton.targetGraphic.color=available
            ? UrbanLinkPalette.Lime : needed ? UrbanLinkPalette.Purple : UrbanButtonStyle.Surface;
    }

    void Update()
    {
        if (GameOptions.BlocksInput) return;
        if (!IsTyping() && EscapeKeyPressed())
        {
            HandleEscape();
            RefreshHints();
            return;
        }
        bool typing = IsTyping();
        bool centerAvailable = !typing && CanOpenCenter();
        bool routeAvailable = !typing && CanStartRoute();
        bool escCanClose = !typing && CanCloseCurrentPanel();
        bool centerFuelAvailable = !typing && CanShowCenterFuelShortcut();
        bool stationFuelAvailable = !typing && CanShowStationFuelShortcut();
        bool maintenanceAvailable = !typing && CanShowMaintenanceShortcut();
        RefreshServiceButton(stationFuelAvailable, maintenanceAvailable);
        bool centerPanelOpen = centerPanelManager != null
            && Active(centerPanelManager.centerPanel);
        RefreshActionButtons(centerAvailable, routeAvailable, centerPanelOpen && escCanClose);
        if (centerAvailable && CenterKeyPressed())
        {
            ClearUISelection();
            centerPanelManager.OpenPanel();
            RefreshHints();
            return;
        }
        if (routeAvailable && RouteKeyPressed())
        {
            ClearUISelection();
            gridManager.StartSelectedRoute();
            RefreshHints();
            return;
        }
        if ((centerFuelAvailable || stationFuelAvailable)
            && FuelKeyPressed() && fuelManager.CanRefuelNow())
        {
            ClearUISelection();
            fuelManager.Refuel();
            RefreshHints();
            return;
        }
        if (maintenanceAvailable && MaintenanceKeyPressed()
            && maintenanceManager.CanPerformMaintenanceNow())
        {
            ClearUISelection();
            maintenanceManager.PerformMaintenance();
            RefreshHints();
        }
    }

    bool IsNestedCenterPanelOpen()
    {
        return (deliveryManager != null && Active(deliveryManager.deliveryResultPanel))
            || (orderPreviewPanel != null && Active(orderPreviewPanel.previewPanel));
    }

    bool CanShowCenterFuelShortcut()
    {
        if (!CanPlay() || fuelManager == null || !fuelManager.ShouldShowRefuelShortcut())
            return false;
        return gridManager.IsAtDistributionCenter()
            && centerPanelManager != null
            && Active(centerPanelManager.centerPanel)
            && !IsNestedCenterPanelOpen()
            && NoOtherBlockingPanels();
    }

    bool CanShowStationFuelShortcut()
    {
        return CanPlay() && fuelManager != null
            && fuelManager.ShouldShowRefuelShortcut()
            && gridManager.IsAtFuelStation()
            && !gridManager.IsAtDistributionCenter()
            && !HasOpenPanel();
    }

    bool CanShowMaintenanceShortcut()
    {
        return CanPlay() && !HasOpenPanel() && maintenanceManager != null
            && maintenanceManager.ShouldShowMaintenanceShortcut();
    }

    bool NoOtherBlockingPanels()
    {
        if (blockingPanels == null) return true;
        foreach (GameObject panel in blockingPanels)
            if (Active(panel)
                && (centerPanelManager == null || panel != centerPanelManager.centerPanel)
                && (orderPreviewPanel == null || panel != orderPreviewPanel.previewPanel)
                && (deliveryManager == null || panel != deliveryManager.deliveryResultPanel))
                return false;
        return true;
    }

    bool CanCloseCurrentPanel()
    {
        if (deliveryManager == null || !deliveryManager.HasPhaseStarted()
            || deliveryManager.IsPhaseCompleted() || Time.timeScale <= 0f
            || Active(deliveryManager.instructionsPanel)
            || Active(deliveryManager.phaseResultPanel)) return false;

        bool hasClosablePanel =
            (deliveryManager != null && Active(deliveryManager.deliveryResultPanel))
            || (orderPreviewPanel != null && Active(orderPreviewPanel.previewPanel))
            || (centerPanelManager != null && Active(centerPanelManager.centerPanel));
        if (!hasClosablePanel) return false;

        if (blockingPanels != null)
            foreach (GameObject panel in blockingPanels)
                if (Active(panel)
                    && panel != deliveryManager.deliveryResultPanel
                    && (orderPreviewPanel == null || panel != orderPreviewPanel.previewPanel)
                    && (centerPanelManager == null || panel != centerPanelManager.centerPanel))
                    return false;
        return true;
    }

    void HandleEscape()
    {
        // Instruções e resultado da fase exigem confirmação pelos seus botões.
        if (deliveryManager == null || !deliveryManager.HasPhaseStarted()
            || deliveryManager.IsPhaseCompleted() || Time.timeScale <= 0f
            || Active(deliveryManager.instructionsPanel)
            || Active(deliveryManager.phaseResultPanel)) return;

        GameObject history = deliveryManager.deliveryResultPanel;
        GameObject preview = orderPreviewPanel != null ? orderPreviewPanel.previewPanel : null;
        GameObject center = centerPanelManager != null ? centerPanelManager.centerPanel : null;

        // Outras janelas (por exemplo, pausa) preservam seu próprio comportamento.
        if (blockingPanels != null)
            foreach (GameObject panel in blockingPanels)
                if (Active(panel) && panel != history && panel != preview && panel != center)
                    return;

        // Dentro do tablet, Esc sempre encerra o Centro, mesmo quando uma
        // janela interna de Pedidos ou Entregas também está aberta.
        if (Active(center))
        {
            ClearUISelection();
            if (Active(history) && deliveryManager != null)
                deliveryManager.CloseDeliveryHistory();
            if (Active(preview) && orderPreviewPanel != null)
                orderPreviewPanel.ClosePanel();
            centerPanelManager.ClosePanel();
            return;
        }

        if (Active(history) && (!Active(preview) || IsAbove(history.transform, preview.transform)))
        {
            ClearUISelection();
            deliveryManager.CloseDeliveryHistory();
            return;
        }
        if (Active(preview))
        {
            ClearUISelection();
            orderPreviewPanel.ClosePanel();
            return;
        }
        if (CanPlay())
        {
            ClearUISelection();
            gridManager.CancelSelectedRoute();
        }
    }

    static bool IsAbove(Transform first, Transform second)
    {
        // Compara a posição visual das janelas na hierarquia do mesmo Canvas.
        List<int> firstPath = HierarchyPath(first);
        List<int> secondPath = HierarchyPath(second);
        int count = Mathf.Min(firstPath.Count, secondPath.Count);
        for (int i = 0; i < count; i++)
            if (firstPath[i] != secondPath[i]) return firstPath[i] > secondPath[i];
        return firstPath.Count >= secondPath.Count;
    }

    static List<int> HierarchyPath(Transform item)
    {
        List<int> path = new List<int>();
        while (item != null)
        {
            path.Add(item.GetSiblingIndex());
            item = item.parent;
        }
        path.Reverse();
        return path;
    }

    bool CanPlay()
    {
        return deliveryManager != null && gridManager != null
            && deliveryManager.HasPhaseStarted()
            && !deliveryManager.IsPhaseCompleted()
            && !gridManager.IsMoving() && Time.timeScale > 0f;
    }

    bool HasOpenPanel()
    {
        if (orderPreviewPanel != null && Active(orderPreviewPanel.previewPanel)) return true;
        if (centerPanelManager != null && Active(centerPanelManager.centerPanel)) return true;
        if (deliveryManager != null && (Active(deliveryManager.instructionsPanel)
            || Active(deliveryManager.phaseResultPanel)
            || Active(deliveryManager.deliveryResultPanel))) return true;
        if (blockingPanels != null)
            foreach (GameObject panel in blockingPanels)
                if (Active(panel)) return true;
        return false;
    }

    bool CanOpenCenter()
    {
        return CanPlay() && !HasOpenPanel() && centerPanelManager != null
            && centerPanelManager.CanOpenCenter();
    }

    bool CanStartRoute()
    {
        return CanPlay() && !HasOpenPanel() && routeInfoManager != null
            && (routeInfoManager.CanStartRoute || gridManager != null && !gridManager.IsMoving() &&
                !gridManager.DrawingRoute && !gridManager.RecoveryActive && !gridManager.IsVehicleDisabled &&
                gridManager.LogisticsPlan != null && gridManager.LogisticsPlan.HasConfirmedPlan &&
                gridManager.ManualDriver != null && !gridManager.ManualDriver.ManualEnabled)
            && (!TrainingSession.Active || FirstDayTraining.AllowsAutomaticStart);
    }

    public void OpenCenterFromButton()
    {
        if (IsTyping() || !CanOpenCenter()) return;
        ClearUISelection();
        centerPanelManager.OpenPanel();
    }

    public void StartRouteFromButton()
    {
        if(!IsTyping()&&gridManager!=null&&gridManager.IsMoving()&&gridManager.LogisticsPlan!=null&&gridManager.LogisticsPlan.OperationActive)
        {gridManager.LogisticsPlan.RequestSafeReplanning();return;}
        if (IsTyping() || !CanStartRoute()) return;
        ClearUISelection();
        gridManager.StartSelectedRoute();
    }

    public void CloseCenterFromButton()
    {
        if (IsTyping() || centerPanelManager == null
            || !Active(centerPanelManager.centerPanel) || !CanCloseCurrentPanel()) return;
        HandleEscape();
    }

    void RefreshActionButtons(bool centerAvailable, bool routeAvailable, bool canClose)
    {
        if (centerActionButton != null)
        {
            centerActionButton.gameObject.SetActive(centerAvailable && !PlannerCoversActions);
            var label=centerActionButton.GetComponentInChildren<TMP_Text>(true);if(label!=null)label.text="Entrar no Centro [E]";
        }
        if (routeActionButton != null)
            routeActionButton.gameObject.SetActive(!PlannerCoversActions
                && (routeAvailable || gridManager!=null&&gridManager.IsMoving()&&gridManager.LogisticsPlan!=null&&gridManager.LogisticsPlan.OperationActive));
        if (closeCenterButton != null) closeCenterButton.gameObject.SetActive(canClose);
    }

    static bool Active(GameObject panel)
    {
        return panel != null && panel.activeInHierarchy;
    }

    static bool IsTyping()
    {
        if (EventSystem.current == null) return false;
        GameObject selected = EventSystem.current.currentSelectedGameObject;
        return selected != null && (selected.GetComponent<TMP_InputField>() != null
            || selected.GetComponent<InputField>() != null);
    }

    static void ClearUISelection()
    {
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);
    }

    void RefreshHints()
    {
        bool typing = IsTyping();
        bool escCanClose = !typing && CanCloseCurrentPanel();
        bool centerPanelOpen = centerPanelManager != null
            && Active(centerPanelManager.centerPanel);
        RefreshActionButtons(!typing && CanOpenCenter(), !typing && CanStartRoute(), centerPanelOpen && escCanClose);
        bool centerFuelAvailable = !typing && CanShowCenterFuelShortcut();
        bool stationFuelAvailable = !typing && CanShowStationFuelShortcut();
        bool maintenanceAvailable = !typing && CanShowMaintenanceShortcut();
        RefreshServiceButton(stationFuelAvailable, maintenanceAvailable);
    }

    static bool FuelKeyPressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetKeyDown(KeyCode.F);
#else
        return false;
#endif
    }

    static bool MaintenanceKeyPressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.mKey.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetKeyDown(KeyCode.M);
#else
        return false;
#endif
    }

    static bool EscapeKeyPressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetKeyDown(KeyCode.Escape);
#else
        return false;
#endif
    }

    static bool CenterKeyPressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetKeyDown(KeyCode.E);
#else
        return false;
#endif
    }

    static bool RouteKeyPressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && (Keyboard.current.enterKey.wasPressedThisFrame
            || Keyboard.current.numpadEnterKey.wasPressedThisFrame);
#elif ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
#else
        return false;
#endif
    }
}
