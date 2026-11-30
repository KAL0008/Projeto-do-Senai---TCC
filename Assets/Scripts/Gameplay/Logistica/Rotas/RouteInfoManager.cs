using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

public partial class RouteInfoManager : MonoBehaviour
{
    [Header("Interface")]
    public TMP_Text routeInfoText;
    public GameObject planningPanel;
    public Button shortestRouteButton;
    public Button trafficAwareRouteButton;
    public Button nextPriorityButton, reverseTourButton, applyTourButton;
    readonly List<GridCell> tourPriorities = new List<GridCell>();
    public IReadOnlyList<GridCell> TourPriorities => tourPriorities;
    public event System.Action TourOrderChanged;
    public GridManager gridManager;
    public DeliveryManager deliveryManager;
    public CenterPanelManager centerPanelManager;
    public bool CanStartRoute { get; private set; }
    private string baseText = "";
    private string fuelText = "";
    private string warningText = "";
    private bool hasRoute;
    private string tourText = "", tourHeader = "", tourDetails = "";
    private float nextTourRefresh;
    private bool unavailableRoute;
    private float estimatedSeconds;
    private float tourDeliverySeconds;
    private Button assistanceButton;
    private Button detailsButton;
    private bool expandedDetails;
    private string compactRoute = "", compactEnergy = "";
    private bool plannerOpen;
    private float plannerReveal;
    private string lastOpenedDestination;
    private CanvasGroup plannerGroup;
    public Button PlannerToggle { get; private set; }
    public bool IsPlannerOpen => plannerOpen;
    public bool IsPlannerFullyOpen => plannerOpen && plannerReveal >= .999f && Active(planningPanel);
    public ScrollRect DetailsScroll { get; private set; }

    void Start()
    {
        nextPriorityButton?.onClick.AddListener(CycleTourPriority);
        reverseTourButton?.onClick.AddListener(ReverseTourPriority);
        applyTourButton?.onClick.AddListener(ApplyTour);
        confirmPlanButton?.onClick.AddListener(ConfirmOperation);
        replanButton?.onClick.AddListener(ReplanOperation);
        BuildDetailsArea();
        ClearRouteInfo();
        if (planningPanel != null)
        {
            detailsButton = GameOptions.MakeButton(planningPanel.transform, "Ver detalhes", .53f, .35f, .94f, .41f, ToggleDetails);
        }
        if (planningPanel != null)
        {
            planningPanel.transform.SetAsLastSibling();
            assistanceButton = GameOptions.MakeButton(planningPanel.transform, "Solicitar assistência", .53f, .35f, .94f, .41f, RequestAssistance);
            assistanceButton.gameObject.SetActive(false);
            plannerGroup = planningPanel.GetComponent<CanvasGroup>();
            if (plannerGroup == null) plannerGroup = planningPanel.AddComponent<CanvasGroup>();
            PlannerToggle = GameOptions.MakeButton(planningPanel.transform.parent, "‹\nRota", .944f, .31f, .983f, .38f, TogglePlanner);
            PlannerToggle.name = "AbaDoPlanejamento";
            UIFocusRing.Attach(PlannerToggle);
            ApplyPlannerVisibility(false);
        }
    }

    void BuildDetailsArea()
    {
        if (routeInfoText == null || planningPanel == null) return;
        var root = new GameObject("DetalhesDaRota", typeof(RectTransform), typeof(Image), typeof(ScrollRect));
        var rect = root.GetComponent<RectTransform>(); rect.SetParent(planningPanel.transform, false);
        rect.anchorMin = new Vector2(.05f, .43f); rect.anchorMax = new Vector2(.95f, .90f); rect.offsetMin = rect.offsetMax = Vector2.zero;
        root.GetComponent<Image>().color = Color.clear;
        var viewport = new GameObject("ÁreaDeLeitura", typeof(RectTransform), typeof(RectMask2D)).GetComponent<RectTransform>();
        viewport.SetParent(rect, false); viewport.anchorMin = Vector2.zero; viewport.anchorMax = Vector2.one;
        viewport.offsetMin = Vector2.zero; viewport.offsetMax = new Vector2(-14, 0);
        var content = routeInfoText.rectTransform; content.SetParent(viewport, false);
        content.anchorMin = new Vector2(0, 1); content.anchorMax = Vector2.one; content.pivot = new Vector2(.5f, 1);
        content.anchoredPosition = Vector2.zero; content.sizeDelta = Vector2.zero;
        routeInfoText.margin = new Vector4(5, 5, 5, 10); routeInfoText.raycastTarget = true;
        var fitter = routeInfoText.gameObject.AddComponent<ContentSizeFitter>(); fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        DetailsScroll = root.GetComponent<ScrollRect>(); DetailsScroll.viewport = viewport; DetailsScroll.content = content;
        DetailsScroll.horizontal = false; DetailsScroll.vertical = true; DetailsScroll.movementType = ScrollRect.MovementType.Clamped; DetailsScroll.scrollSensitivity = 32;
        var track = new GameObject("RolagemDaPrévia", typeof(RectTransform), typeof(Image), typeof(Scrollbar));
        var trackRect = track.GetComponent<RectTransform>(); trackRect.SetParent(rect, false);
        trackRect.anchorMin = new Vector2(1, 0); trackRect.anchorMax = Vector2.one; trackRect.pivot = Vector2.one;
        trackRect.sizeDelta = new Vector2(8, 0); trackRect.anchoredPosition = Vector2.zero;
        track.GetComponent<Image>().color = UrbanLinkPalette.Purple;
        var handle = new GameObject("Marcador", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
        handle.SetParent(trackRect, false); handle.anchorMin = Vector2.zero; handle.anchorMax = Vector2.one; handle.offsetMin = handle.offsetMax = Vector2.zero;
        handle.GetComponent<Image>().color = UrbanLinkPalette.Lime;
        var bar = track.GetComponent<Scrollbar>(); bar.direction = Scrollbar.Direction.BottomToTop; bar.handleRect = handle; bar.targetGraphic = handle.GetComponent<Image>();
        DetailsScroll.verticalScrollbar = bar; DetailsScroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
    }

    void ToggleDetails()
    {
        expandedDetails = !expandedDetails;
        detailsButton.GetComponentInChildren<TMP_Text>().text = expandedDetails ? "Resumir rota" : "Ver detalhes";
        if (hasRoute) RefreshText(); else RefreshIdleText();
        ResetScroll();
    }

    void ResetScroll() { if (DetailsScroll != null) { DetailsScroll.StopMovement(); DetailsScroll.verticalNormalizedPosition = 1; } }

    void RequestAssistance()
    {
        if (deliveryManager == null) return;
        var recovery = deliveryManager.GetComponent<VehicleRecoveryManager>();
        if (recovery == null || !recovery.TryOpenRouteAssistance())
            deliveryManager.ShowOperationNotice("Não foi possível abrir a assistência agora. Pare o veículo e confira se há uma oficina ou posto disponível no mapa.");
    }

    public void TogglePlanner()
    {
        if (GameOptions.BlocksInput) return;
        SetPlannerOpen(!plannerOpen);
    }

    public void SetPlannerOpen(bool open)
    {
        plannerOpen = open;
        if (open) operationRefresh = 0;
    }

    void ApplyPlannerVisibility(bool available)
    {
        if (planningPanel == null) return;
        float target = available && plannerOpen ? 1f : 0f;
        plannerReveal = GamePreferences.ReducedEffects || !available ? target
            : Mathf.MoveTowards(plannerReveal, target, Time.unscaledDeltaTime * 7f);
        var rect = (RectTransform)planningPanel.transform;
        rect.anchoredPosition = Vector2.right * (rect.rect.width + 48f) * (1f - plannerReveal);
        bool show = available && (plannerOpen || plannerReveal > .001f);
        if (planningPanel.activeSelf != show) planningPanel.SetActive(show);
        if (plannerGroup != null)
        {
            plannerGroup.interactable = plannerGroup.blocksRaycasts = available && plannerOpen;
        }
        if (PlannerToggle == null) return;
        PlannerToggle.gameObject.SetActive(available && (gridManager==null||!gridManager.DrawingRoute));
        var label = PlannerToggle.GetComponentInChildren<TMP_Text>();
        string caption = plannerOpen ? "Fechar" : "‹\nRota";
        if (label.text != caption) label.text = caption;
        label.fontSizeMin = 12; label.fontSizeMax = 20;
    }

    public void LayoutPlannerToggle(CanvasGroup tools)
    {
        if (PlannerToggle == null) return;
        var tab = (RectTransform)PlannerToggle.transform;
        var parent = (RectTransform)tab.parent;
        float top = .38f;
        if (tools != null && tools.isActiveAndEnabled && tools.alpha > .01f && parent.rect.height > 0f)
        {
            // Usa a altura real da aba, que varia com as ferramentas disponíveis.
            var rail = (RectTransform)tools.transform;
            float bottom = parent.InverseTransformPoint(rail.TransformPoint(rail.rect.min)).y;
            top = Mathf.Min(top, (bottom - parent.rect.yMin - 12f) / parent.rect.height);
        }
        // Fechada, a aba fica abaixo das ferramentas. Aberta, o botão vira parte do cabeçalho.
        tab.anchorMin = Vector2.Lerp(new Vector2(.944f, top - .07f), new Vector2(.90f, .77f), plannerReveal);
        tab.anchorMax = Vector2.Lerp(new Vector2(.983f, top), new Vector2(.962f, .815f), plannerReveal);
        tab.offsetMin = tab.offsetMax = Vector2.zero;
    }

    void LateUpdate()
    {
        if (routeInfoText != null)
        {
            var canvas = routeInfoText.canvas;
            if (canvas != null) ConfigureTextSize(((RectTransform)canvas.rootCanvas.transform).rect.height);
        }
        bool visible = deliveryManager != null && deliveryManager.HasPhaseStarted()
            && !deliveryManager.IsPhaseCompleted() && gridManager != null && !gridManager.IsMoving() && !gridManager.RecoveryActive
            && !Active(deliveryManager.instructionsPanel)
            && (centerPanelManager == null || !Active(centerPanelManager.centerPanel));
        if (gridManager != null && gridManager.IsMoving()) plannerOpen = false;
        ApplyPlannerVisibility(visible);
        bool canPlan=visible&&deliveryManager.HasActiveDelivery()&&!gridManager.DrawingRoute;
        bool confirmedOperation=gridManager!=null&&gridManager.LogisticsPlan!=null&&gridManager.LogisticsPlan.HasConfirmedPlan;
        canPlan&=!confirmedOperation;
        UpdateOperationButtons(visible);
        if(nextPriorityButton!=null){nextPriorityButton.gameObject.SetActive(canPlan&&gridManager.PendingOrderCount>1);nextPriorityButton.interactable=gridManager.PendingOrderCount>1;}
        if(reverseTourButton!=null){reverseTourButton.gameObject.SetActive(canPlan&&gridManager.PendingOrderCount>1);reverseTourButton.interactable=gridManager.PendingOrderCount>1;}
        if(applyTourButton!=null)applyTourButton.gameObject.SetActive(canPlan&&!(gridManager.LogisticsPlan!=null&&gridManager.LogisticsPlan.HasDeparted));
        bool routeOptions = visible && !confirmedOperation && (deliveryManager.HasActiveDelivery() || gridManager.SelectedDestination != null);
        if(shortestRouteButton!=null){shortestRouteButton.gameObject.SetActive(routeOptions);if(canPlan)shortestRouteButton.interactable=true;}
        if(trafficAwareRouteButton!=null){trafficAwareRouteButton.gameObject.SetActive(routeOptions);if(canPlan)trafficAwareRouteButton.interactable=true;}
        UpdateActionHierarchy(canPlan);
        if (assistanceButton != null)
            assistanceButton.gameObject.SetActive(visible && hasRoute && !CanStartRoute && warningText.Length > 0
                && gridManager.CanRequestRouteAssistance);
        if (visible && deliveryManager.HasActiveDelivery() && Time.unscaledTime >= nextTourRefresh)
        {
            tourText = BuildTourText();
            int split = tourText.IndexOf("\nAté a última entrega");
            tourHeader = split >= 0 ? tourText.Substring(0, split).TrimStart() : "";
            tourDetails = split >= 0 ? tourText.Substring(split) : tourText;
            nextTourRefresh = Time.unscaledTime + 2f;
        }
        else if (deliveryManager == null || !deliveryManager.HasActiveDelivery()) tourText = tourHeader = tourDetails = "";
        if (detailsButton != null) detailsButton.gameObject.SetActive(visible && (hasRoute || tourText.Length > 0)
            && (assistanceButton == null || !assistanceButton.gameObject.activeSelf));
        if (hasRoute) RefreshText();
        else if (!unavailableRoute) RefreshIdleText();
    }

    static bool Active(GameObject panel) { return panel != null && panel.activeInHierarchy; }

    public void ConfigureTextSize(float canvasHeight)
    {
        if (routeInfoText == null) return;
        float scale = Mathf.Clamp(canvasHeight / 1080f, .5f, 2f);
        routeInfoText.enableAutoSizing = false;
        routeInfoText.fontSize = 22f * scale;
    }

    public void ShowRouteInfo(RouteEstimate estimate, bool shortest, string vehicle, bool raining, string destination = "", string firstDelivery = "", string serviceHint = "", string trafficComparison = "", string sustainabilityHint = "", string blockageHint = "", bool custom = false)
    {
        // A refresh of the same route must respect the player's collapsed state.
        if (!hasRoute || destination != lastOpenedDestination) SetPlannerOpen(true);
        lastOpenedDestination = destination;
        unavailableRoute = false;
        nextTourRefresh = 0;
        bool passesDeliveryFirst = !string.IsNullOrEmpty(firstDelivery) && firstDelivery != destination;
        string earlierDelivery = passesDeliveryFirst ? "\n<color=#B2D925>Entrega antes: " + firstDelivery + "</color>" : "";
        string comparison = string.IsNullOrEmpty(trafficComparison) ? "" : "\n<size=85%>" + trafficComparison + "</size>";
        string blockage = string.IsNullOrEmpty(blockageHint)?"":"\n\n"+blockageHint;
        string environment = string.IsNullOrEmpty(sustainabilityHint) ? "" : "\n<size=85%>" + sustainabilityHint + "</size>";
        string trafficShare = gridManager != null && gridManager.FaseAtual >= 2
            ? "\nCongestionado: " + estimate.congestionCells + "/" + estimate.cells + " trechos" : "";
        compactRoute = "<color=#B2D925><b>" + (passesDeliveryFirst ? "DESTINO DA ROTA" : "PRÓXIMA PARADA") + "</b></color>\n<b>" + destination + "</b>" + earlierDelivery
            + (TrainingSession.Active ? "" : "\n<size=85%>" + (custom ? "Rota desenhada" : shortest ? "Menor distância" : "Evitar trânsito") + "</size>") + comparison + blockage
            + "\n\n<b>~" + estimate.seconds.ToString("0.0") + " s  •  R$ " + estimate.cost.ToString("0.00") + "</b>"
            + "\nCO₂: " + estimate.co2.ToString("0.#") + " g" + environment + "\nDesgaste: +" + estimate.wear + "%" + trafficShare
            + (estimate.trafficDelay>=.1f?"\nTrânsito: +"+estimate.trafficDelay.ToString("0.0")+" s":"")
            + (string.IsNullOrEmpty(serviceHint)?"":"\n\n"+serviceHint);
        hasRoute = true;
        estimatedSeconds = estimate.seconds;
        fuelText = warningText = compactEnergy = "";
        baseText = "<color=#B2D925><b>PRÉVIA DA ROTA</b></color>\n"
            + (string.IsNullOrEmpty(destination) ? "" : "<b>Destino: " + destination + "</b>\n")
            + (passesDeliveryFirst ? "Entrega antes: " + firstDelivery + "\n" : "")
            + vehicle + " • " + (custom ? "Rota desenhada" : shortest ? "Menor distância" : "Evitar trânsito") + comparison + blockage
            + "\n\n<b>~" + estimate.seconds.ToString("0.0") + " s • R$ " + estimate.cost.ToString("0.00") + "</b>"
            + "\nCO₂: " + estimate.co2.ToString("0.#") + " g • " + estimate.cells + " trechos" + environment
            + "\nDesgaste: +" + estimate.wear + "%"
            + "\nTrânsito: +" + estimate.trafficDelay.ToString("0.0") + " s" + trafficShare
            + (raining ? "\nChuva: +" + estimate.weatherDelay.ToString("0.0") + " s" : " • Tempo seco")
            + (string.IsNullOrEmpty(serviceHint)?"":"\n\n"+serviceHint);
        if (shortestRouteButton != null) shortestRouteButton.interactable = custom || !shortest;
        if (trafficAwareRouteButton != null) trafficAwareRouteButton.interactable = custom || shortest;
        SetButtonState(true);
        RefreshText();
        ResetScroll();
    }

    public void ShowFuelRequirement(string label, float required, float reserve)
    {
        compactEnergy = "\n" + label + ": ~" + required.ToString("0.#") + "%";
        fuelText = "\n" + label + ": " + required.ToString("0.#") + "% na rota\nReserva até posto/Centro: "
            + (reserve >= 0f ? reserve.ToString("0.#") + "%" : "indisponível");
        RefreshText();
    }

    string GetDeadlineText()
    {
        if (deliveryManager == null || !deliveryManager.HasActiveDelivery()) return "\n\nSem carga ativa.";
        float remaining = deliveryManager.GetCurrentDeliveryTime();
        string text = "\n\n<b>Prazo da carga: " + Mathf.CeilToInt(remaining) + " s</b>";
        text += TrainingSession.Active ? "\nO prazo inclui as paradas após a saída." : deliveryManager.IsPlanningDelivery ? "\nComeça ao iniciar a rota." : "\nO prazo inclui as paradas.";
        float expected=gridManager!=null&&gridManager.HasAppliedDeliveryTour?tourDeliverySeconds:estimatedSeconds;
        if (expected >= remaining)
            text += "\n<color=#FFD54F>Risco de atraso nas entregas.</color>";
        else
            text += "\nFolga prevista: ~" + Mathf.Max(0f, remaining - expected).ToString("0.0") + " s.";
        return text;
    }

    void RefreshText()
    {
        if(ShowOperationReview())return;
        if(gridManager!=null&&gridManager.HasAppliedDeliveryTour)
        {
            SetText(tourHeader+"\n\n"+warningText+GetDeadlineText()
                +(expandedDetails?tourDetails:"\n\nConfira os detalhes de reserva antes de iniciar."));
            return;
        }
        if (!expandedDetails)
        {
            string deadline = deliveryManager != null && deliveryManager.HasActiveDelivery()
                ? "\n\n<b>Prazo: " + Mathf.CeilToInt(deliveryManager.GetCurrentDeliveryTime()) + " s</b>"
                    + (TrainingSession.Active ? "\nO prazo inclui as paradas após a saída."
                        : deliveryManager.IsPlanningDelivery ? "\nComeça na primeira saída." : "\nInclui todas as paradas.")
                    + (estimatedSeconds >= deliveryManager.GetCurrentDeliveryTime() ? "\n<color=#FFD54F>Risco de atraso.</color>" : "")
                : "\n\nSem carga ativa.";
            SetText(warningText + (warningText.Length > 0 ? "\n\n" : "") + compactRoute + compactEnergy + deadline);
            return;
        }
        SetText((tourHeader.Length > 0 ? tourHeader + "\n<size=85%>Role para conferir o percurso completo.</size>\n\n" : "")
            + warningText + (warningText.Length > 0 ? "\n\n" : "") + baseText + fuelText + GetDeadlineText()
            + "\n<size=85%>Serviços cobrados à parte.</size>" + tourDetails);
    }

    public void ShowVehicleRisk(string text, bool canStart)
    {
        warningText = text;
        SetButtonState(canStart);
        RefreshText();
    }

    public void ShowInsufficientFuel()
    {
        warningText = "\n<color=#FFD54F>Autonomia insuficiente (rota + reserva).</color>";
        SetButtonState(false);
        RefreshText();
    }

    public void ShowInsufficientCondition()
    {
        warningText = "\n<color=#FFD54F>Desgaste alto: falta reserva para a rota e a Oficina.</color>";
        SetButtonState(false);
        RefreshText();
    }

    public void ShowBlockedRoute(string reason)
    {
        ShowNoRoute();
        SetText("<color=#FFD54F><b>TRECHO FECHADO</b></color>\n\n"+reason);
    }

    public void ShowNoRoute()
    {
        ClearRouteInfo();
        SetPlannerOpen(true);
        unavailableRoute = true;
        SetText("<b>ROTA INDISPONÍVEL</b>\n\nEscolha outro destino acessível.");
    }

    public void ClearRouteInfo()
    {
        unavailableRoute = false;
        hasRoute = false;
        nextTourRefresh = 0;
        tourText = tourHeader = tourDetails = "";
        baseText = fuelText = warningText = compactRoute = compactEnergy = "";
        RefreshIdleText();
        SetButtonState(false);
        if (shortestRouteButton != null) shortestRouteButton.interactable = false;
        if (trafficAwareRouteButton != null) trafficAwareRouteButton.interactable = false;
        ResetScroll();
    }

    void RefreshIdleText()
    {
        if (deliveryManager == null || gridManager == null) return;
        if (ShowOperationReview()) return;
        if (!deliveryManager.HasActiveDelivery())
            SetText(gridManager.IsAtDistributionCenter()
                ? "<color=#B2D925><b>PRÓXIMO PASSO</b></color>\n\nAbra o Centro → Pedidos.\nEscolha e aceite uma carga."
                : "<color=#B2D925><b>VOLTE AO CENTRO</b></color>\n\nSelecione o Centro no mapa e inicie a rota para retirar outra carga.");
        else SetText(tourText.Length > 0 ? (expandedDetails ? tourHeader + tourDetails : tourHeader + "\n\nEscolha uma entrega no mapa.")
            : "<color=#B2D925><b>ESCOLHA UM DESTINO</b></color>\n\nClique em uma entrega numerada no mapa. A ordem é sua; confira a prévia antes de iniciar. O prazo é compartilhado pela carga.");
    }

    public string BuildTourText()
    {
        if (gridManager == null || deliveryManager == null || !deliveryManager.HasActiveDelivery()) return "";
        SyncTourPriority();
        var plan = gridManager.PlanDeliveryTour(tourPriorities, gridManager.PrefersShortestRoute);
        tourDeliverySeconds=plan.deliveries.seconds;
        if (!plan.complete) return "\n\n<b>PLANO DA CARGA</b>\nNão foi possível alcançar todos os destinos.";
        var total = plan.withReturn;
        var shorter=gridManager.PlanDeliveryTour(tourPriorities,true);
        var aware=gridManager.PlanDeliveryTour(tourPriorities,false);
        string compare="\n\n<b>COMPARE O PERCURSO COMPLETO</b>\n"+TourComparison("Rota com menor distância",shorter)+"\n\n"+TourComparison("Rota para evitar trânsito",aware);
        if(shorter.complete&&aware.complete&&Mathf.Abs(shorter.withReturn.seconds-aware.withReturn.seconds)<.1f&&shorter.withReturn.cells==aware.withReturn.cells)
            compare+="\n<size=85%>As opções têm resultado semelhante agora.</size>";
        string text = "\n\n<color=#B2D925><b>PLANO DE ENTREGAS</b></color>"
            + (plan.returnAvailable ? "" : "\n<color=#FFD54F>Volta ao Centro indisponível.</color>")
            + compare
            + "\nAté a última entrega: ~" + plan.deliveries.seconds.ToString("0.0") + " s"
            + "\nCom volta ao Centro: ~" + total.seconds.ToString("0.0") + " s • R$ " + total.cost.ToString("0.00")
            + "\n" + total.cells + " trechos • CO₂ " + total.co2.ToString("0.#") + " g • desgaste +" + total.wear + "%";
        var vehicle = gridManager.vehicleManager;
        var fuel = gridManager.fuelManager;
        if (fuel != null && vehicle != null && fuel.ConsumesFuel(vehicle.currentVehicle))
        {
            float energy = total.cells * fuel.GetConsumption(vehicle.currentVehicle);
            text += "\n" + fuel.GetLabel(vehicle.currentVehicle) + ": ~" + energy.ToString("0.#") + "% no percurso";
            if (energy > fuel.GetPercentage(vehicle.currentVehicle)) text += "\n<color=#FFD54F>Planeje abastecimento/recarga.</color>";
        }
        if (gridManager.maintenanceManager != null && total.wear >= gridManager.maintenanceManager.GetCurrentCondition())
            text += "\n<color=#FFD54F>Planeje uma parada na Oficina.</color>";
        if (plan.deliveries.seconds >= deliveryManager.GetCurrentDeliveryTime())
            text += "\n<color=#FFD54F>Há risco de atraso na carga.</color>";
        return text + "\n<size=85%>Priorizar outra: muda a primeira parada. Você também pode clicar no pedido no mapa. Inverter: troca a ordem. Escolha distância/trânsito e aplique o plano. No automático, inicie a rota completa; no manual, siga o traço e confirme as entregas. A fase termina ao cumprir sua meta. Previsões com volta ao Centro; serviços, multas e tempo nas paradas à parte.</size>";
    }

    static string TourComparison(string label,DeliveryTourPlan plan)
    {
        if(!plan.complete||!plan.returnAvailable)return label+": indisponível";
        var e=plan.withReturn;
        return label+":\n~"+e.seconds.ToString("0.0")+" s • R$ "+e.cost.ToString("0.00")+" • "+e.co2.ToString("0.#")+" g CO₂";
    }
    void SyncTourPriority()
    {
        var pending=gridManager.GetPendingDestinations();
        tourPriorities.RemoveAll(c=>c==null||!pending.Contains(c));
        foreach(var cell in pending)if(!tourPriorities.Contains(cell))tourPriorities.Add(cell);
    }
    public void RefreshTourPriorities() { if(gridManager!=null)SyncTourPriority(); }
    public bool ReorderTourStop(int from,int to)
    {
        if(gridManager==null||gridManager.IsMoving()||gridManager.DrawingRoute)return false;
        SyncTourPriority();
        if(from<0||to<0||from>=tourPriorities.Count||to>=tourPriorities.Count||from==to)return false;
        var stop=tourPriorities[from];tourPriorities.RemoveAt(from);tourPriorities.Insert(to,stop);nextTourRefresh=0;TourOrderChanged?.Invoke();return true;
    }
    public bool SuggestTourOrder()
    {
        if(gridManager==null||gridManager.IsMoving()||gridManager.DrawingRoute)return false;
        SyncTourPriority();
        var suggested=gridManager.SuggestDeliverySequence(tourPriorities);
        if(suggested==null||suggested.Count!=tourPriorities.Count)return false;
        if (TrainingSession.Active)
        {
            bool changed = false;
            for (int i = 0; i < suggested.Count; i++) changed |= suggested[i] != tourPriorities[i];
            if (!changed)
            {
                deliveryManager.ShowOperationNotice("A sugestão já é a ordem atual. Mova uma parada para comparar os resultados.");
                return false;
            }
        }
        tourPriorities.Clear();tourPriorities.AddRange(suggested);nextTourRefresh=0;TourOrderChanged?.Invoke();return true;
    }
    public void CycleTourPriority()
    {
        if(gridManager==null||gridManager.IsMoving())return;
        SyncTourPriority();
        if(tourPriorities.Count<2)return;
        var first=tourPriorities[0];tourPriorities.RemoveAt(0);tourPriorities.Add(first);nextTourRefresh=0;TourOrderChanged?.Invoke();
    }
    public void PrioritizeDelivery(GridCell cell)
    {
        if(gridManager==null||gridManager.IsMoving()||cell==null)return;
        SyncTourPriority();
        if(!tourPriorities.Remove(cell))return;
        tourPriorities.Insert(0,cell);nextTourRefresh=0;TourOrderChanged?.Invoke();
    }
    public void ReverseTourPriority()
    {
        if(gridManager==null||gridManager.IsMoving())return;
        SyncTourPriority();tourPriorities.Reverse();nextTourRefresh=0;TourOrderChanged?.Invoke();
    }
    public void ApplyTour()
    {
        if(gridManager==null)return;
        SyncTourPriority();
        if(!gridManager.ApplyDeliveryTour(tourPriorities,gridManager.PrefersShortestRoute,out var reason))
            deliveryManager.ShowOperationNotice(reason);
        nextTourRefresh=0;
    }

    void SetText(string text)
    {
        if (routeInfoText != null && routeInfoText.text != text) routeInfoText.text = text;
    }

    public void SetButtonState(bool state) { CanStartRoute = state && !(gridManager!=null&&gridManager.LogisticsPlan!=null&&gridManager.LogisticsPlan.MovementLocked); }
}
