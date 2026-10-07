using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

public class DeliveryManager : MonoBehaviour
{
    [Header("Managers")]
    public ScoreManager scoreManager;
    public SatisfactionManager satisfactionManager;
    public CO2Manager co2Manager;
    public CostManager costManager;
    public MoneyManager moneyManager;
    public GridManager gridManager;
    public CargoManager cargoManager;

    [Header("Interface")]
    public TMP_Text timerText;
    public GameObject timeUpMessage;
    public TMP_Text deliveriesText;
    public TMP_Text pendingOrdersText;

    [Header("Prévia dos pedidos no Centro")]
    public TMP_Text orderPreviewText;
    private bool offerReady;
    private float offeredTime;

    [Header("Resultado da Entrega")]
    public GameObject deliveryResultPanel;
    public TMP_Text deliveryResultText;
    public Button deliverySummaryButton;
    public TMP_Text deliverySummaryButtonText;
    public Button closeDeliverySummaryButton;
    private string savedDeliverySummary = "";
    private bool hasUnreadDeliverySummary;
    private float batchCost;
    private float batchCO2;
    private float batchProfit;
    private int batchLateOrders;
    private string lastEnvironmentalResult = "";

    [Header("Fases")]
    public TMP_Text phaseText;
    public GameObject phaseResultPanel;
    public TMP_Text phaseResultText;
    public Button nextPhaseButton;
    public Button returnToMenuButton;
    [Tooltip("Nome exato da cena do menu principal, incluida na build.")]
    public string mainMenuSceneName = "Menu";

    [Header("Instrucoes iniciais")]
    public GameObject instructionsPanel;
    public TMP_Text instructionsText;

    [Header("Delivery")]
    [Min(1)] public int minimumDeliveryTime = 30;
    [Min(1)] public int maximumDeliveryTime = 60;
    public float deliveryTime { get; private set; } = 30f;
    public Button takeOrderButton;
    public float newDeliveryDelay = 3f;
    [Min(0f)] public float extraSecondsPerOrder = 15f;

    [System.Serializable]
    public class PhaseDeliverySettings
    {
        [Min(1)] public int goal;
        [Range(0f, 1f)] public float multipleOrderChance;
        [Range(1, 5)] public int maximumOrders;
        public PhaseDeliverySettings(int target, float chance, int maximum)
        {
            goal = target; multipleOrderChance = chance; maximumOrders = maximum;
        }
    }

    [Header("Pedidos por fase - elementos 0 a 4 = fases 1 a 5")]
    public PhaseDeliverySettings[] phaseSettings =
    {
        new PhaseDeliverySettings(5, .15f, 2),
        new PhaseDeliverySettings(8, .30f, 3),
        new PhaseDeliverySettings(12, .45f, 4),
        new PhaseDeliverySettings(16, .60f, 5),
        new PhaseDeliverySettings(20, .75f, 5)
    };
    private int pendingOrders;
    private int ordersInBatch;

    public const int TotalPhases = PhaseProgress.TotalPhases;
    public int FaseAtual { get; private set; } = 1;

    private float currentDeliveryTime;
    private bool deliveryCompleted;
    private bool timeExpired;
    private bool waitingForNextDelivery;
    private int completedDeliveries;
    private int totalCompletedDeliveries;
    private int deliveryVersion;
    private bool changingPhase;
    private bool phaseStarted;
    private bool deliveryActive;

    void OnValidate() { ValidatePhaseSettings(); }

    void ValidatePhaseSettings()
    {
        if (phaseSettings == null) phaseSettings = new PhaseDeliverySettings[TotalPhases];
        if (phaseSettings.Length != TotalPhases) System.Array.Resize(ref phaseSettings, TotalPhases);
        int[] goals = { 5, 8, 12, 16, 20 };
        for (int i = 0; i < TotalPhases; i++)
        {
            if (phaseSettings[i] == null)
                phaseSettings[i] = new PhaseDeliverySettings(goals[i], .15f * (i + 1), Mathf.Min(i + 2, 5));
            phaseSettings[i].goal = Mathf.Max(1, phaseSettings[i].goal);
            phaseSettings[i].multipleOrderChance = Mathf.Clamp01(phaseSettings[i].multipleOrderChance);
            phaseSettings[i].maximumOrders = Mathf.Clamp(phaseSettings[i].maximumOrders, 1, 5);
        }
    }

    PhaseDeliverySettings CurrentSettings()
    {
        int index = Mathf.Clamp(FaseAtual - 1, 0, TotalPhases - 1);
        if (phaseSettings == null || phaseSettings.Length != TotalPhases || phaseSettings[index] == null)
            ValidatePhaseSettings();
        return phaseSettings[index];
    }

    int DrawOrderCount()
    {
        PhaseDeliverySettings settings = CurrentSettings();
        int remaining = GetDeliveriesToFinish() - completedDeliveries;
        if (remaining <= 0) return 0;
        int maximum = Mathf.Min(settings.maximumOrders, remaining);
        if (maximum <= 1 || Random.value >= settings.multipleOrderChance) return 1;
        return Random.Range(2, maximum + 1);
    }

    void Awake()
    {
        // Ler a escolha antes de o GridManager gerar o mapa em Start.
        FaseAtual = PhaseProgress.SelectedPhase;
        if (cargoManager == null) cargoManager = FindFirstObjectByType<CargoManager>();
        ValidatePhaseSettings();
        ConfigureResultPanel();
        if (deliverySummaryButton != null)
            deliverySummaryButton.onClick.AddListener(OpenDeliverySummary);
        if (closeDeliverySummaryButton != null)
            closeDeliverySummaryButton.onClick.AddListener(CloseDeliverySummary);
        RefreshDeliverySummaryButton();
        UpdateTimerText();
        RefreshTakeOrderButton();
        if (timeUpMessage != null) timeUpMessage.SetActive(false);
        if (deliveryResultPanel != null) deliveryResultPanel.SetActive(false);
        if (phaseResultPanel != null) phaseResultPanel.SetActive(false);
        if (nextPhaseButton != null) nextPhaseButton.gameObject.SetActive(false);
        if (returnToMenuButton != null) returnToMenuButton.gameObject.SetActive(false);
    }

    void Start()
    {
        UpdateDeliveriesText();
        ShowInstructions();
    }

    void Update()
    {
        UpdateDeliveryTimer();
        EnsureOrderOffer();
        RefreshOrderPreview();
        RefreshTakeOrderButton();
    }

    void ShowInstructions()
    {
        offerReady = false;
        phaseStarted = false;
        deliveryActive = false;
        pendingOrders = ordersInBatch = 0;
        if (cargoManager != null) cargoManager.ClearCargo();
        UpdateDeliveriesText();
        deliveryVersion++;
        currentDeliveryTime = 0f;
        deliveryCompleted = false;
        timeExpired = false;
        waitingForNextDelivery = false;
        UpdateTimerText();
        if (timeUpMessage != null) timeUpMessage.SetActive(false);
        if (deliveryResultPanel != null) deliveryResultPanel.SetActive(false);
        if (instructionsText != null)
        {
            instructionsText.text = "COMO JOGAR - FASE " + FaseAtual
                + "\n\nSua meta: concluir " + GetDeliveriesToFinish() + " pedidos."
                + "\n\n1. No Centro, confira a prévia, escolha um veículo compatível e clique em ACEITAR CARGA. Bicicleta: 2 espaços; vans: 5. Pequeno: 1 espaço; volumoso: 3, apenas nas vans."
                + "\n2. Os pedidos ficam marcados no mapa. Escolha a ordem, confira a rota e clique em INICIAR ROTA."
                + "\n3. Cada endereco visitado entrega um pedido, inclusive ao passar por ele durante uma rota."
                + "\n4. Entregue todos os pedidos da carga antes de retirar mais no Centro."
                + "\n\nObserve o trânsito, os bloqueios e a condição do veículo."
                + "\n\nA carga tem um prazo unico sorteado, com tempo extra por pedido adicional. O prazo comeca na retirada.";
        }
        if (instructionsPanel != null)
        {
            instructionsPanel.SetActive(true);
            instructionsPanel.transform.SetAsLastSibling();
        }
        else
        {
            Debug.LogError("Configure Instructions Panel no DeliveryManager e o botao StartGame().");
        }
    }

    public void StartGame()
    {
        if (phaseStarted || changingPhase || IsPhaseCompleted()) return;
        phaseStarted = true;
        if (instructionsPanel != null) instructionsPanel.SetActive(false);
        RefreshTakeOrderButton();
    }

    public bool HasPhaseStarted()
    {
        return phaseStarted;
    }

    public bool HasActiveDelivery() { return deliveryActive; }

    public bool CanTakeOrder()
    {
        return phaseStarted && !changingPhase && !IsPhaseCompleted()
            && !deliveryActive && cargoManager != null && gridManager != null
            && gridManager.IsAtDistributionCenter() && !gridManager.IsMoving();
    }

    void RefreshTakeOrderButton()
    {
        if (takeOrderButton == null) return;
        takeOrderButton.gameObject.SetActive(phaseStarted && !IsPhaseCompleted());
        takeOrderButton.interactable = CanAcceptOrderOffer();
    }

    void EnsureOrderOffer()
    {
        if (offerReady || !CanTakeOrder() || moneyManager == null
            || cargoManager.vehicleManager == null) return;
        VehicleManager vehicles = cargoManager.vehicleManager;
        // Garante uma oferta transportável por algum veículo já adquirido.
        bool ownsVan = vehicles.IsVehicleUnlocked(VehicleManager.VehicleType.Van)
            || vehicles.IsVehicleUnlocked(VehicleManager.VehicleType.ElectricVan);
        var planningVehicle = ownsVan ? VehicleManager.VehicleType.Van
            : VehicleManager.VehicleType.Bicycle;
        int count = cargoManager.PlanOrders(DrawOrderCount(), FaseAtual, planningVehicle);
        if (count <= 0) return;
        int minimum = Mathf.Clamp(minimumDeliveryTime, 1, 86400);
        int maximum = Mathf.Clamp(maximumDeliveryTime, minimum, 86400);
        offeredTime = Random.Range(minimum, maximum + 1)
            + Mathf.Max(0f, extraSecondsPerOrder) * (count - 1);
        offerReady = true;
    }

    public bool CanAcceptOrderOffer()
    {
        return CanTakeOrder() && offerReady && moneyManager != null
            && cargoManager.vehicleManager != null
            && cargoManager.CanCarryPlannedOrders(cargoManager.vehicleManager.currentVehicle);
    }

    void RefreshOrderPreview()
    {
        if (orderPreviewText == null) return;
        string text;
        if (deliveryActive)
            text = "CARGA EM ANDAMENTO\nEntregue os " + pendingOrders
                + " pedido(s) restantes antes de aceitar outra carga.";
        else if (!phaseStarted || IsPhaseCompleted())
            text = "PEDIDOS\nInicie a fase para consultar os pedidos.";
        else if (!offerReady)
            text = "PEDIDOS\nVá ao Centro para consultar uma carga disponível.";
        else
        {
            VehicleManager vehicles = cargoManager.vehicleManager;
            bool needsVan = cargoManager.PlannedBulkyCount > 0 || cargoManager.PlannedSpaceCount > 2;
            text = "CARGA DISPONÍVEL\n\nPedidos: " + cargoManager.PlannedOrderCount
                + "\nPequenos: " + cargoManager.PlannedSmallCount + " (1 espaço cada)"
                + "\nVolumosos: " + cargoManager.PlannedBulkyCount + " (3 espaços cada)"
                + "\nEspaço necessário: " + cargoManager.PlannedSpaceCount
                + "\nPagamento bruto: R$ "
                + (moneyManager.GetDeliveryPayment() * cargoManager.PlannedOrderCount).ToString("0.00")
                + "\nPrazo da carga: " + Mathf.CeilToInt(offeredTime) + "s"
                + "\nVeículo necessário: " + (needsVan ? "Van comum ou elétrica" : "Qualquer veículo")
                + "\n\nEm uso: " + vehicles.GetVehicleName()
                + (cargoManager.CanCarryPlannedOrders(vehicles.currentVehicle)
                    ? "\nVeículo compatível." : "\nSelecione USAR VEÍCULO na ficha de uma van.")
                + "\n\nO prazo começa ao aceitar. Custos são descontados do pagamento.";
        }
        if (orderPreviewText.text != text) orderPreviewText.text = text;
    }

    public void TakeOrder()
    {
        // A primeira consulta apenas prepara a oferta; nunca aceita uma carga invisível.
        if (!offerReady)
        {
            EnsureOrderOffer();
            RefreshOrderPreview();
            return;
        }
        if (!CanAcceptOrderOffer()) return;
        int requestedOrders = cargoManager.PlannedOrderCount;
        if (!gridManager.TryPrepareOrder(requestedOrders)) return;
        cargoManager.AssignDestinations(gridManager.GetPendingDestinations());
        pendingOrders = ordersInBatch = gridManager.PendingOrderCount;
        batchCost = batchCO2 = batchProfit = 0f;
        batchLateOrders = 0;
        deliveryActive = true;
        deliveryVersion++;
        deliveryTime = offeredTime;
        offerReady = false;
        currentDeliveryTime = deliveryTime;
        deliveryCompleted = false;
        timeExpired = false;
        waitingForNextDelivery = false;
        if (timeUpMessage != null) timeUpMessage.SetActive(false);
        if (deliveryResultPanel != null) deliveryResultPanel.SetActive(false);
        if (co2Manager != null) co2Manager.StartNewDelivery();
        UpdateTimerText();
        UpdateDeliveriesText();
        RefreshTakeOrderButton();
    }

    void UpdateDeliveryTimer()
    {
        if (!phaseStarted || !deliveryActive || deliveryCompleted || timeExpired || IsPhaseCompleted() || changingPhase) return;
        currentDeliveryTime = Mathf.Max(0f, currentDeliveryTime - Time.deltaTime);
        if (currentDeliveryTime <= 0f)
        {
            timeExpired = true;
            if (timeUpMessage != null) timeUpMessage.SetActive(true);
            Debug.Log("PRAZO ESGOTADO!");
        }
        UpdateTimerText();
    }

    void UpdateTimerText()
    {
        if (timerText == null) return;
        timerText.gameObject.SetActive(true);
        timerText.text = deliveryActive
            ? "Prazo: " + Mathf.CeilToInt(currentDeliveryTime) + "s"
            : "Prazo:";
    }

    public void CompleteDelivery(GridCell destination = null)
    {
        if (!phaseStarted || !deliveryActive || deliveryCompleted || IsPhaseCompleted() || changingPhase) return;
        if (pendingOrders <= 0 || gridManager == null
            || gridManager.PendingOrderCount != pendingOrders - 1) return;
        // O GridManager remove o endereco antes desta chamada: impede pagamento duplicado.
        pendingOrders--;
        if (cargoManager != null) cargoManager.Deliver(destination);
        deliveryCompleted = pendingOrders == 0;
        deliveryActive = pendingOrders > 0;
        deliveryVersion++;
        UpdateTimerText();
        if (!deliveryActive && timeUpMessage != null) timeUpMessage.SetActive(false);
        completedDeliveries++;
        totalCompletedDeliveries++;
        UpdateDeliveriesText();

        if (!timeExpired && scoreManager != null)
            scoreManager.AddDeliveryPoints(currentDeliveryTime);
        if (satisfactionManager != null)
            satisfactionManager.EvaluateDelivery(currentDeliveryTime, deliveryTime, timeExpired);
        if (co2Manager != null)
        {
            int environmentalBonus = co2Manager.EvaluateEnvironmentalEfficiency();
            if (scoreManager != null && environmentalBonus > 0)
                scoreManager.AddBonusPoints(environmentalBonus, "Eficiência ambiental");
        }
        float deliveryCost = costManager != null ? costManager.GetDeliveryCost() : 0f;
        if (moneyManager != null) moneyManager.CompleteDelivery(deliveryCost);
        float orderCO2 = co2Manager != null ? co2Manager.GetDeliveryCO2() : 0f;
        float orderProfit = moneyManager != null ? moneyManager.GetLastDeliveryProfit() : 0f;
        lastEnvironmentalResult = co2Manager != null ? co2Manager.GetEnvironmentalResult() : "";
        lastEnvironmentalResult = (lastEnvironmentalResult ?? "").Replace("\u2082", "2");
        batchCost += deliveryCost;
        batchCO2 += orderCO2;
        batchProfit += orderProfit;
        if (timeExpired) batchLateOrders++;
        ShowDeliveryResult(deliveryCost, orderCO2, orderProfit);
        Debug.Log("ENTREGA CONCLUÍDA! Fase " + FaseAtual + ": " + completedDeliveries);
        RefreshTakeOrderButton();
        if (IsPhaseCompleted())
        {
            PhaseProgress.CompletePhase(FaseAtual);
            ShowPhaseResult();
        }
        else
        {
            // Cada pedido paga apenas o trecho desde a ultima entrega.
            // Nao reinicia o prazo compartilhado nem sorteia novos eventos.
            if (deliveryActive)
            {
                if (costManager != null) costManager.StartNewDelivery();
                if (co2Manager != null) co2Manager.StartNewDelivery();
            }
            StartCoroutine(WaitForNextDelivery());
        }
    }

    // O resumo abre apenas pelo botão. O jogo continua enquanto ele está aberto.
    void ConfigureResultPanel()
    {
        if (deliveryResultPanel == null) return;
        CanvasGroup group = deliveryResultPanel.GetComponent<CanvasGroup>();
        if (group == null) group = deliveryResultPanel.AddComponent<CanvasGroup>();
        group.alpha = 1f;
        group.interactable = true;
        group.blocksRaycasts = true;
        if (deliveryResultText != null) deliveryResultText.raycastTarget = false;
    }

    void RefreshDeliverySummaryButton()
    {
        bool available = !string.IsNullOrEmpty(savedDeliverySummary);
        if (deliverySummaryButton != null)
            deliverySummaryButton.interactable = available;
        if (deliverySummaryButtonText != null)
            deliverySummaryButtonText.text = hasUnreadDeliverySummary
                ? "Resumo da entrega\n• Novo" : "Resumo da entrega";
    }

    public void OpenDeliverySummary()
    {
        if (string.IsNullOrEmpty(savedDeliverySummary)
            || deliveryResultPanel == null || deliveryResultText == null) return;
        deliveryResultText.text = savedDeliverySummary;
        deliveryResultPanel.SetActive(true);
        deliveryResultPanel.transform.SetAsLastSibling();
        hasUnreadDeliverySummary = false;
        RefreshDeliverySummaryButton();
    }

    public void CloseDeliverySummary()
    {
        if (deliveryResultPanel != null) deliveryResultPanel.SetActive(false);
    }

    void OnDestroy()
    {
        if (deliverySummaryButton != null)
            deliverySummaryButton.onClick.RemoveListener(OpenDeliverySummary);
        if (closeDeliverySummaryButton != null)
            closeDeliverySummaryButton.onClick.RemoveListener(CloseDeliverySummary);
    }

    void ShowDeliveryResult(float deliveryCost, float orderCO2, float orderProfit)
    {
        // Uma cópia do resultado não muda ao aceitar outra carga ou reiniciar os custos.
        string heading = "FASE " + FaseAtual + " — ";
        if (deliveryActive)
        {
            string remaining = pendingOrders == 1 ? "Resta 1 pedido" : "Restam " + pendingOrders + " pedidos";
            savedDeliverySummary = heading + "PEDIDO ENTREGUE"
                + "\n\n" + (timeExpired ? "Entregue com atraso" : "Entregue dentro do prazo")
                + "\n" + remaining
                + "\n\nCusto do trecho: R$ " + deliveryCost.ToString("0.00")
                + "\nCO2 do trecho: " + orderCO2.ToString("0") + " g"
                + "\nLucro deste pedido: R$ " + orderProfit.ToString("0.00");
            if (!string.IsNullOrEmpty(lastEnvironmentalResult))
                savedDeliverySummary += "\n\n" + lastEnvironmentalResult;
        }
        else
        {
            savedDeliverySummary = heading + "CARGA CONCLUÍDA"
                + "\n\nPedidos entregues: " + ordersInBatch
                + "\n" + (batchLateOrders == 0 ? "Todos dentro do prazo"
                    : "Pedidos com atraso: " + batchLateOrders + "/" + ordersInBatch)
                + "\n\nCusto total: R$ " + batchCost.ToString("0.00")
                + "\nCO2 total: " + batchCO2.ToString("0") + " g"
                + "\nLucro total da carga: R$ " + batchProfit.ToString("0.00")
                + (IsPhaseCompleted() ? "\n\nMeta da fase concluída!"
                    : "\n\nVolte ao Centro para pegar novos pedidos.");
        }
        // Não abre o painel nem troca o texto que o jogador estiver lendo.
        hasUnreadDeliverySummary = true;
        RefreshDeliverySummaryButton();
    }

    void ShowPhaseResult()
    {
        waitingForNextDelivery = false;
        if (timeUpMessage != null) timeUpMessage.SetActive(false);
        if (deliveryResultPanel != null) deliveryResultPanel.SetActive(false);
        bool finished = IsGameFinished();
        if (phaseResultText != null)
        {
            phaseResultText.text = finished
                ? "URBANLINK FLOW CONCLUÍDO!\n\nVocê concluiu as 5 fases!\nEntregas nesta sessão: " + totalCompletedDeliveries
                : "FASE " + FaseAtual + " CONCLUÍDA!\n\nPedidos: " + completedDeliveries
                    + "/" + GetDeliveriesToFinish()
                    + "\n\nAvance para a fase " + (FaseAtual + 1) + " para expandir o mapa.";
        }
        if (phaseResultText != null)
        {
            phaseResultText.text += "\n\nÚLTIMA CARGA: " + ordersInBatch + " pedido(s)"
                + "\nCusto: R$ " + batchCost.ToString("0.00")
                + " | CO2: " + batchCO2.ToString("0") + " g"
                + "\nLucro: R$ " + batchProfit.ToString("0.00")
                + " | Atrasos: " + batchLateOrders;
        }
        if (nextPhaseButton != null)
        {
            nextPhaseButton.gameObject.SetActive(!finished);
            nextPhaseButton.interactable = !finished;
        }
        if (returnToMenuButton != null)
        {
            returnToMenuButton.gameObject.SetActive(true);
            returnToMenuButton.interactable = true;
        }
        if (phaseResultPanel != null)
        {
            phaseResultPanel.SetActive(true);
            phaseResultPanel.transform.SetAsLastSibling();
        }
    }

    // Vincular ao On Click do botao Proxima fase, uma unica vez no Inspector.
    public void AdvanceToNextPhase()
    {
        if (changingPhase || !IsPhaseCompleted() || IsGameFinished()) return;
        if (gridManager == null)
        {
            Debug.LogError("Configure Grid Manager no DeliveryManager.");
            return;
        }
        if (gridManager.IsMoving()) return;
        changingPhase = true;
        int nextPhase = FaseAtual + 1;
        gridManager.DefinirFase(nextPhase);
        if (gridManager.FaseAtual != nextPhase)
        {
            changingPhase = false;
            return;
        }
        FaseAtual = nextPhase;
        PhaseProgress.SelectPhase(nextPhase);
        completedDeliveries = 0;
        if (phaseResultPanel != null) phaseResultPanel.SetActive(false);
        if (nextPhaseButton != null) nextPhaseButton.gameObject.SetActive(false);
        if (returnToMenuButton != null) returnToMenuButton.gameObject.SetActive(false);
        UpdateDeliveriesText();
        changingPhase = false;
        ShowInstructions();
        RefreshTakeOrderButton();
    }

    // Vincular uma unica vez ao On Click do botao Voltar ao menu.
    public void ReturnToMenu()
    {
        if (!IsPhaseCompleted() || changingPhase) return;
        if (string.IsNullOrWhiteSpace(mainMenuSceneName)
            || !Application.CanStreamedLevelBeLoaded(mainMenuSceneName))
        {
            Debug.LogError("Configure Main Menu Scene Name com o nome exato da cena do menu e inclua essa cena na build.");
            return;
        }
        changingPhase = true;
        Time.timeScale = 1f;
        SceneManager.LoadScene(mainMenuSceneName);
    }

    // Vincular ao botao Selecionar fases no painel de conclusao.
    public void ReturnToPhaseSelection()
    {
        if (!IsPhaseCompleted() || changingPhase) return;
        if (!Application.CanStreamedLevelBeLoaded("SelecionarFases"))
        {
            Debug.LogError("Adicione a cena SelecionarFases a lista de cenas da build.");
            return;
        }
        changingPhase = true;
        Time.timeScale = 1f;
        SceneManager.LoadScene("SelecionarFases");
    }

    void UpdateDeliveriesText()
    {
        string cargo = "Pedidos restantes: " + pendingOrders;
        if (deliveriesText != null)
        {
            deliveriesText.text = "Meta da fase: " + completedDeliveries + "/" + GetDeliveriesToFinish();
            if (pendingOrdersText == null) deliveriesText.text += "\n" + cargo;
        }
        if (pendingOrdersText != null) pendingOrdersText.text = cargo;
        if (phaseText != null) phaseText.text = "Fase: " + FaseAtual + "/" + TotalPhases;
    }

    public IEnumerator WaitForNextDelivery()
    {
        if (!phaseStarted || IsPhaseCompleted()) yield break;
        int version = deliveryVersion;
        waitingForNextDelivery = !deliveryActive;
        yield return new WaitForSeconds(Mathf.Max(1f, newDeliveryDelay));
        // Uma espera antiga não pode alterar o estado de outra entrega.
        if (version != deliveryVersion || IsPhaseCompleted()) yield break;
        waitingForNextDelivery = false;
        if (!deliveryActive && timeUpMessage != null) timeUpMessage.SetActive(false);
    }

    public bool IsDeliveryCompleted() { return deliveryCompleted; }
    public bool IsTimeExpired() { return timeExpired; }
    public bool IsWaitingForNextDelivery() { return waitingForNextDelivery; }
    public bool IsPhaseCompleted() { return completedDeliveries >= GetDeliveriesToFinish(); }
    public bool IsGameFinished() { return FaseAtual == TotalPhases && IsPhaseCompleted(); }
    public float GetCurrentDeliveryTime() { return currentDeliveryTime; }
    public int GetCompletedDeliveries() { return completedDeliveries; }
    public int GetDeliveriesToFinish() { return CurrentSettings().goal; }
    public int GetPendingOrderCount() { return pendingOrders; }
    public int GetTotalCompletedDeliveries() { return totalCompletedDeliveries; }
}
