using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

// Scene-authored presentation for the first-day mission.
[DefaultExecutionOrder(1000)]
public sealed class GuidedTraining : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    public RectTransform card;
    [Header("Mascote")]
    public Image mascotPortrait;
    [SerializeField] string mascotName = "Capi";
    [System.Serializable]
    struct ExpressionPortrait
    {
        public MascotExpression expression;
        public Sprite sprite;
    }
    [SerializeField] ExpressionPortrait[] expressionPortraits = System.Array.Empty<ExpressionPortrait>();
    [SerializeField, Min(0)] float lettersPerSecond = 65f;
    [SerializeField, Range(.2f, .3f)] float cardHeight = .242f;
    public TMP_Text title, instruction, progressLabel, actionLabel;
    public Graphic dragHandle;
    public Image progressFill;
    public Button action, repeat, restart, skip;
    public RectTransform[] shades, borders;
    FirstDayTraining controller;
    GridManager grid;
    CenterDashboardView dashboard;
    CenterPanelManager center;
    GameplayShortcuts shortcuts;
    RectTransform screen;
    TrainingStep step;
    readonly Vector3[] corners = new Vector3[4];
    float changedAt;
    CanvasGroup cardVisibility;
    Button collapseButton, reopenTab;
    bool collapsed;
    Sprite defaultPortrait;
    Vector3 portraitScale;
    int instructionLength;
    bool revealImmediately;
    Vector2? playerCardPosition;
    Vector2 dragOffset;
    bool draggingCard;
    bool showingTrafficWait;
    bool showingAutomaticReady;
    const string FirstDeliveryMessage = "Primeira entrega feita. Siga a linha verde até o segundo pedido. Se a rota automática estiver parada, pressione Enter.";
    const string AutomaticReadyMessage = "Pressione Enter para a bicicleta seguir a rota automaticamente.";

    public void Initialize(FirstDayTraining training)
    {
        controller = training;
        grid = training.Grid;
        dashboard = FindAnyObjectByType<CenterDashboardView>(FindObjectsInactive.Include);
        center = FindAnyObjectByType<CenterPanelManager>();
        shortcuts = FindAnyObjectByType<GameplayShortcuts>();
        screen = (RectTransform)transform;
        // Only the header intercepts the pointer. The body stays transparent to map input.
        progressLabel.raycastTarget = true;
        cardVisibility = card.GetComponent<CanvasGroup>();
        if (cardVisibility == null) cardVisibility = card.gameObject.AddComponent<CanvasGroup>();
        cardVisibility.alpha = GamePreferences.ReducedEffects ? 1f : 0f;
        BuildDialogueTab();
        foreach (var shade in shades) shade.gameObject.SetActive(false);
        if (mascotPortrait != null)
        {
            defaultPortrait = mascotPortrait.sprite;
            portraitScale = mascotPortrait.rectTransform.localScale;
        }
        action.onClick.AddListener(Act);
        repeat.onClick.AddListener(training.Progress.Repeat);
        restart.onClick.AddListener(training.Replay);
        skip.onClick.AddListener(training.Skip);
    }

    void BuildDialogueTab()
    {
        var header = progressLabel.rectTransform;
        header.anchorMax = new Vector2(.775f, header.anchorMax.y);
        progressLabel.enableAutoSizing = true;
        progressLabel.fontSizeMin = 14;
        progressLabel.fontSizeMax = progressLabel.fontSize;
        collapseButton = GameOptions.MakeButton(card, "Recolher", .79f, .835f, .90f, .965f,
            () => SetCollapsed(true));
        reopenTab = GameOptions.MakeButton(screen, "Capi · Abrir", .025f, .13f, .18f, .18f,
            () => SetCollapsed(false));
        reopenTab.name = "AbaDaCapi";
        GameplayBackgroundSkin.ButtonSurface(collapseButton, GameplayBackgroundSkin.Cyan);
        GameplayBackgroundSkin.ButtonSurface(reopenTab, GameplayBackgroundSkin.Lime);
        reopenTab.gameObject.SetActive(false);
    }

    void SetCollapsed(bool value)
    {
        collapsed = value;
        draggingCard = false;
        card.gameObject.SetActive(!value);
        reopenTab.gameObject.SetActive(value);
        var events = EventSystem.current;
        if (events != null && events.currentSelectedGameObject == (value ? collapseButton : reopenTab).gameObject)
            events.SetSelectedGameObject((value ? reopenTab : collapseButton).gameObject);
        if (value)
        {
            ShowHighlight(false);
            PositionTab();
        }
    }

    void PositionTab()
    {
        var rect = (RectTransform)reopenTab.transform;
        rect.anchorMin = rect.anchorMax = new Vector2(card.anchorMin.x, card.anchorMax.y);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(Mathf.Min(184f, screen.rect.width * .35f), 48f);
    }

    void Act()
    {
        if (controller.Progress.CurrentStatus == TrainingProgress.Status.Completed)
            TrainingSession.StartPhaseOne();
        else
            controller.PerformPromptAction();
    }

    public void ShowInstruction(TrainingStep next)
    {
        bool repeated = step == next;
        step = next;
        showingTrafficWait = false;
        showingAutomaticReady = next.Id == "automatic" && !grid.ManualDriver.ManualEnabled;
        title.text = next.Title;
        SetDialogue(showingAutomaticReady ? AutomaticReadyMessage : next.Instruction,
            next.Expression, repeated || next.Id != "welcome");
        progressLabel.text = mascotName + " · CENTRAL DE OPERAÇÕES     " +
            (controller.Progress.CompletedSteps + 1) + " / " + TrainingStep.Count;
        SetProgress(controller.Progress.Fraction);
        bool hasAction = next.Id == "welcome" || next.Id == "rain";
        action.gameObject.SetActive(hasAction);
        actionLabel.text = next.Id == "rain" ? "Ativar chuva" : "Começar missão";
    }

    public void ShowCompletion(DeliveryPlanning.Operation operation)
    {
        if (collapsed) SetCollapsed(false);
        step = null;
        title.text = "Primeiro dia concluído";
        progressLabel.text = mascotName + " · MISSÃO CONCLUÍDA";
        SetDialogue(operation == null ? "Mandou bem! Sua primeira operação está concluída." :
            $"Mandou bem! Você entregou {operation.delivered} pedidos, {operation.onTime} no prazo. " +
            $"A operação percorreu {operation.cells} trechos e custou {CenterDashboardView.Currency(operation.actualCost)}. " +
            "O trajeto e o tempo parado também entram na conta.", MascotExpression.Celebrating, true);
        SetProgress(1);
        actionLabel.text = "Começar fase 1";
        action.gameObject.SetActive(true);
        repeat.gameObject.SetActive(false);
        skip.gameObject.SetActive(false);
    }

    void SetDialogue(string message, MascotExpression expression, bool instant)
    {
        changedAt = Time.unscaledTime;
        revealImmediately = instant;
        instruction.text = message;
        instructionLength = message.Length;
        instruction.maxVisibleCharacters = instant || GamePreferences.ReducedEffects || lettersPerSecond <= 0
            ? int.MaxValue : 0;
        if (mascotPortrait == null) return;
        Sprite portrait = defaultPortrait;
        foreach (var item in expressionPortraits)
        {
            if (item.expression != expression || item.sprite == null) continue;
            portrait = item.sprite;
            break;
        }
        mascotPortrait.sprite = portrait;
    }

    public void CelebrateDelivery()
    {
        SetDialogue(FirstDeliveryMessage, MascotExpression.Celebrating, false);
    }

    void AnimateDialogue(bool obscured)
    {
        bool reduced = GamePreferences.ReducedEffects;
        float alpha = obscured ? 0f : 1f;
        cardVisibility.alpha = reduced ? alpha : Mathf.MoveTowards(cardVisibility.alpha, alpha, Time.unscaledDeltaTime * 9f);
        cardVisibility.blocksRaycasts = !obscured;
        cardVisibility.interactable = !obscured;
        float elapsed = Time.unscaledTime - changedAt;
        int visible = Mathf.FloorToInt(elapsed * lettersPerSecond);
        instruction.maxVisibleCharacters = revealImmediately || reduced || lettersPerSecond <= 0 || visible >= instructionLength
            ? int.MaxValue : visible;
        if (mascotPortrait != null)
        {
            float settle = 1f - Mathf.SmoothStep(0, 1, elapsed / .26f);
            mascotPortrait.rectTransform.localScale = portraitScale * (reduced ? 1f : 1f - .045f * settle);
        }
    }

    void SetProgress(float fraction) => progressFill.fillAmount = fraction;

    static RectTransform RectOf(Component component) => component != null ? component.transform as RectTransform : null;
    bool TabletOpen => center != null && center.centerPanel.activeInHierarchy;
    RectTransform ResolveTarget()
    {
        if (step == null) return null;
        var routes = grid.routeInfoManager;
        var sketch = grid.RouteSketch;
        var planning = dashboard != null ? dashboard.planning : null;
        var tabs = dashboard != null ? dashboard.tabs : null;
        var vehicles = grid.vehicleManager;
        switch (step.Target)
        {
            case "map": return RectOf(grid.Navigation);
            case "action": return RectOf(action);
            case "center": return RectOf(shortcuts.centerActionButton);
            case "profile": return RectOf(TabletOpen ? tabs.GetTabButton(0) : shortcuts.centerActionButton);
            case "vehicle":
                return RectOf(!TabletOpen ? shortcuts.centerActionButton :
                    tabs.GetCurrentTab() != 1 ? tabs.GetTabButton(1) : vehicles.bicycleButton);
            case "cargo":
                return RectOf(!TabletOpen ? shortcuts.centerActionButton : tabs.GetCurrentTab() != 2 ?
                    (Component)tabs.GetTabButton(2) : grid.deliveryManager.orderPaperCards[0]);
            case "accept": return RectOf(TabletOpen ? grid.deliveryManager.takeOrderButton : shortcuts.centerActionButton);
            case "sequence": case "locate":
                if (!TabletOpen) return RectOf(shortcuts.centerActionButton);
                if (tabs.GetCurrentTab() != 2) return RectOf(tabs.GetTabButton(2));
                return planning == null || planning.rows.Length == 0 ? null :
                    step.Target == "locate" ? RectOf(planning.rows[0].locate) : RectOf(planning.rows[0]);
            case "sketch": return sketch.IsDrawing ? grid.DistributionCenter.ServiceEntrance?.transform as RectTransform : RectOf(sketch.drawButton);
            case "undo": return RectOf(sketch.IsDrawing ? sketch.undoButton : sketch.drawButton);
            case "review": return RectOf(!sketch.IsDrawing ? sketch.drawButton : sketch.DraftIsValid ? sketch.applyButton : sketch.generateButton);
            case "traffic": return PlannerTarget(routes, grid.Traffic.trafficLayerButton);
            case "confirm": return PlannerTarget(routes, routes.confirmPlanButton);
            case "mode":
                return RectOf(grid.ManualDriver.ManualEnabled ? action : shortcuts.routeActionButton);
            case "replan": return grid.IsMoving() ? RectOf(shortcuts.routeActionButton) : PlannerTarget(routes, routes.replanButton);
            case "reconfirm":
                return RectOf(sketch.IsDrawing ? sketch.DraftIsValid ? sketch.applyButton : sketch.generateButton :
                    routes.IsPlannerFullyOpen && routes.confirmPlanButton.interactable ? routes.confirmPlanButton : sketch.drawButton);
            case "route":
                if (grid.IsMoving()) return null;
                return RectOf(grid.ManualDriver.CanControl && grid.CanHandOverDelivery ? grid.ManualDriver.deliverButton : shortcuts.routeActionButton);
            case "report": return RectOf(grid.LogisticsPlan.reportView.closeButton);
            case "fuel": return grid.TrainingService(false)?.ServiceVisualBounds;
            case "workshop":
                if (grid.IsAtWorkshop() && routes.IsPlannerOpen) return RectOf(routes.PlannerToggle);
                return grid.IsAtWorkshop() ? RectOf(shortcuts.ServiceActionButton) :
                    grid.SelectedDestination == grid.TrainingService(true) ? RectOf(shortcuts.routeActionButton) : grid.TrainingService(true)?.ServiceVisualBounds;
            default: return null;
        }
    }

    static RectTransform PlannerTarget(RouteInfoManager routes, Button button)
    {
        if (!routes.IsPlannerOpen) return RectOf(routes.PlannerToggle);
        return routes.IsPlannerFullyOpen ? RectOf(button) : null;
    }

    void LateUpdate()
    {
        if (screen == null) return;
        if (!TrainingSession.Active) { reopenTab.gameObject.SetActive(false); ShowHighlight(false); return; }
        bool obscured = GameplayPause.BlocksInput || GameOptions.IsOpen || OperationReportView.BlocksInput || FleetComparison.BlocksInput;
        reopenTab.gameObject.SetActive(collapsed && !obscured);
        if (step != null && (step.Id == "delivery" || step.Id == "return"))
        {
            bool waiting = grid.IsMoving() && grid.IsWaitingForTraffic;
            if (waiting != showingTrafficWait)
            {
                showingTrafficWait = waiting;
                bool firstDelivered = step.Id == "delivery" && grid.LogisticsPlan.ActiveOperation?.delivered == 1;
                SetDialogue(waiting ? "Aguarde a passagem liberar. A bicicleta vai retomar a rota sozinha."
                    : firstDelivered ? FirstDeliveryMessage : step.Instruction,
                    waiting ? MascotExpression.Explaining : firstDelivered ? MascotExpression.Celebrating : step.Expression, true);
            }
        }
        AnimateDialogue(obscured || collapsed);
        if (obscured) { ShowHighlight(false); return; }
        if (step != null && step.Id == "automatic")
        {
            bool canSwitch = grid.ManualDriver.ManualEnabled && !grid.IsMoving();
            action.gameObject.SetActive(canSwitch);
            if (canSwitch) actionLabel.text = "Trocar para automático";
            bool ready = !grid.ManualDriver.ManualEnabled;
            if (ready != showingAutomaticReady)
            {
                showingAutomaticReady = ready;
                SetDialogue(ready ? AutomaticReadyMessage : step.Instruction, step.Expression, true);
            }
        }
        var target = ResolveTarget();
        Rect hole = default;
        bool valid = target != null && target.gameObject.activeInHierarchy && LocalBounds(target, out hole);
        if (valid)
        {
            foreach(var group in target.GetComponentsInParent<CanvasGroup>())
                if(group.alpha<.95f || !group.interactable) valid=false;
        }
        if (target == (RectTransform)action.transform) valid = false;
        var selectable = valid ? target.GetComponent<Selectable>() : null;
        if (selectable != null && (!selectable.isActiveAndEnabled || !selectable.IsInteractable())) valid = false;
        bool buttonTarget = valid && selectable != null;
        if (grid.DrawingRoute && !buttonTarget) valid = false;
        PlaceCard(valid ? hole : default, valid);
        if (collapsed) PositionTab();
        DrawHighlight(hole, valid && !collapsed, buttonTarget);
    }

    bool LocalBounds(RectTransform target, out Rect result)
    {
        var canvas = target.GetComponentInParent<Canvas>();
        var camera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
        var ownCanvas = GetComponent<Canvas>();
        var ownCamera = ownCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : ownCanvas.worldCamera;
        target.GetWorldCorners(corners);
        Vector2 min = Vector2.one * float.MaxValue, max = -min;
        foreach (var corner in corners)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(screen,
                RectTransformUtility.WorldToScreenPoint(camera, corner), ownCamera, out var local);
            min = Vector2.Min(min, local);
            max = Vector2.Max(max, local);
        }
        min = Vector2.Max(screen.rect.min, min - Vector2.one * 5);
        max = Vector2.Min(screen.rect.max, max + Vector2.one * 5);
        result = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        return result.width > 0 && result.height > 0;
    }

    void PlaceCard(Rect target, bool hasTarget)
    {
        // During drawing, keep the lower route toolbar clear.
        bool top = grid.DrawingRoute;
        var area = screen.rect;
        Rect toolbar = default;
        var toolbarRect = top ? grid.RouteSketch.toolbar.transform as RectTransform : null;
        bool hasToolbar = toolbarRect != null && LocalBounds(toolbarRect, out toolbar);
        if (playerCardPosition.HasValue)
        {
            var position = playerCardPosition.Value;
            var bounds = Rect.MinMaxRect(area.xMin + position.x * area.width, area.yMin + position.y * area.height,
                area.xMin + (position.x + .5f) * area.width, area.yMin + (position.y + cardHeight) * area.height);
            if (draggingCard || ((!hasTarget || !bounds.Overlaps(target)) &&
                (!hasToolbar || !bounds.Overlaps(toolbar))))
            {
                card.anchorMin = position;
                card.anchorMax = position + new Vector2(.5f, cardHeight);
                return;
            }
        }
        float left = .025f, right = .525f;
        float y = top ? .65f : TabletOpen ? .025f : .13f;
        var candidate = Rect.MinMaxRect(area.xMin + area.width * left, area.yMin + area.height * y,
            area.xMin + area.width * right, area.yMin + area.height * (y + cardHeight));
        if (hasTarget && candidate.Overlaps(target))
        {
            if (TabletOpen) y = .975f - cardHeight;
            else { left = .475f; right = .975f; }
        }
        card.anchorMin = new Vector2(left, y);
        card.anchorMax = new Vector2(right, y + cardHeight);
    }

    public void OnBeginDrag(PointerEventData data)
    {
        if (screen == null || data.button != PointerEventData.InputButton.Left ||
            (data.pointerPressRaycast.gameObject != progressLabel.gameObject &&
                (dragHandle == null || data.pointerPressRaycast.gameObject != dragHandle.gameObject)) ||
            !PointerInScreen(data.pressPosition, data.pressEventCamera, out var pointer)) return;
        dragOffset = card.anchorMin - pointer;
        draggingCard = true;
        OnDrag(data);
    }

    public void OnDrag(PointerEventData data)
    {
        if (!draggingCard || !PointerInScreen(data.position, data.pressEventCamera, out var pointer)) return;
        var position = pointer + dragOffset;
        playerCardPosition = new Vector2(Mathf.Clamp(position.x, .015f, .485f),
            Mathf.Clamp(position.y, .015f, .985f - cardHeight));
    }

    public void OnEndDrag(PointerEventData data) => draggingCard = false;

    bool PointerInScreen(Vector2 position, Camera camera, out Vector2 normalized)
    {
        normalized = default;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(screen, position, camera, out var local)) return false;
        normalized = Rect.PointToNormalized(screen.rect, local);
        return true;
    }

    void ShowHighlight(bool visible)
    {
        foreach (var border in borders) border.gameObject.SetActive(visible);
    }

    void DrawHighlight(Rect hole, bool valid, bool buttonTarget)
    {
        ShowHighlight(valid);
        if (!valid) return;
        float thickness = buttonTarget ? 6f : 3f;
        if (buttonTarget)
            hole = Rect.MinMaxRect(hole.xMin-5f, hole.yMin-5f, hole.xMax+5f, hole.yMax+5f);
        Place(borders[0], new Rect(hole.xMin, hole.yMin, hole.width, thickness));
        Place(borders[1], new Rect(hole.xMin, hole.yMax - thickness, hole.width, thickness));
        Place(borders[2], new Rect(hole.xMin, hole.yMin, thickness, hole.height));
        Place(borders[3], new Rect(hole.xMax - thickness, hole.yMin, thickness, hole.height));
        foreach (var border in borders)
        {
            var image = border.GetComponent<Image>();
            image.color = UrbanLinkPalette.Lime;
            image.raycastTarget = false;
        }
    }

    static void Place(RectTransform rect, Rect area)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
        rect.anchoredPosition = area.center;
        rect.sizeDelta = area.size;
    }
}


