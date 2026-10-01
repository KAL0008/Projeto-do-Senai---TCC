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

    [Header("Interface")]
    public TMP_Text timerText;
    public GameObject timeUpMessage;
    public TMP_Text deliveriesText;
    public TMP_Text pendingOrdersText;

    [Header("Resultado da Entrega")]
    public GameObject deliveryResultPanel;
    public TMP_Text deliveryResultText;
    [Min(1f)] public float cargoSummaryDuration = 7f;
    private float batchCost;
    private float batchCO2;
    private float batchProfit;
    private int batchLateOrders;
    private bool lastOrderWasLate;
    private string lastEnvironmentalResult = "";
    private float lastOrderCost, lastOrderCO2, lastOrderProfit;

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
        ValidatePhaseSettings();
        ConfigureResultPanel();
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
        if (deliveryActive && deliveryResultPanel != null && deliveryResultPanel.activeSelf)
            ShowDeliveryResult(lastOrderCost, lastOrderCO2, lastOrderProfit);
        RefreshTakeOrderButton();
    }

    void ShowInstructions()
    {
        phaseStarted = false;
        deliveryActive = false;
        pendingOrders = ordersInBatch = 0;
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
                + "\n\n1. No Centro, clique em PEGAR PEDIDO para sortear de 1 a 5 pedidos, conforme a fase."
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
            && !deliveryActive && gridManager != null
            && gridManager.IsAtDistributionCenter();
    }

    void RefreshTakeOrderButton()
    {
        if (takeOrderButton == null) return;
        takeOrderButton.gameObject.SetActive(phaseStarted && !IsPhaseCompleted());
        takeOrderButton.interactable = CanTakeOrder();
    }

    public void TakeOrder()
    {
        if (!CanTakeOrder()) return;
        int requestedOrders = DrawOrderCount();
        if (requestedOrders <= 0 || !gridManager.TryPrepareOrder(requestedOrders)) return;
        pendingOrders = ordersInBatch = gridManager.PendingOrderCount;
        batchCost = batchCO2 = batchProfit = 0f;
        batchLateOrders = 0;
        deliveryActive = true;
        deliveryVersion++;
        int minimum = Mathf.Clamp(minimumDeliveryTime, 1, 86400);
        int maximum = Mathf.Clamp(maximumDeliveryTime, minimum, 86400);
        deliveryTime = Random.Range(minimum, maximum + 1)
            + Mathf.Max(0f, extraSecondsPerOrder) * (ordersInBatch - 1);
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

    public void CompleteDelivery()
    {
        if (!phaseStarted || !deliveryActive || deliveryCompleted || IsPhaseCompleted() || changingPhase) return;
        if (pendingOrders <= 0 || gridManager == null
            || gridManager.PendingOrderCount != pendingOrders - 1) return;
        // O GridManager remove o endereco antes desta chamada: impede pagamento duplicado.
        pendingOrders--;
        deliveryCompleted = pendingOrders == 0;
        deliveryActive = pendingOrders > 0;
        deliveryVersion++;
        UpdateTimerText();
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
        lastOrderWasLate = timeExpired;
        lastOrderCost = deliveryCost;
        lastOrderCO2 = orderCO2;
        lastOrderProfit = orderProfit;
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

    // O painel e apenas informativo: nunca captura cliques nem pausa o jogo.
    void ConfigureResultPanel()
    {
        if (deliveryResultPanel == null) return;
        Image background = deliveryResultPanel.GetComponent<Image>();
        if (background == null) background = deliveryResultPanel.AddComponent<Image>();
        background.sprite = null;
        background.color = new Color(0.12f, 0.08f, 0.24f, 1f);
        background.raycastTarget = false;
        CanvasGroup group = deliveryResultPanel.GetComponent<CanvasGroup>();
        if (group == null) group = deliveryResultPanel.AddComponent<CanvasGroup>();
        group.alpha = 1f;
        group.interactable = false;
        group.blocksRaycasts = false;
        if (deliveryResultText != null)
        {
            deliveryResultText.raycastTarget = false;
            deliveryResultText.color = Color.white;
            deliveryResultText.richText = true;
            deliveryResultText.alignment = TextAlignmentOptions.TopLeft;
            deliveryResultText.enableAutoSizing = true;
            deliveryResultText.fontSizeMin = 14f;
            deliveryResultText.fontSizeMax = 18f;
        }
    }

    void ShowDeliveryResult(float deliveryCost, float orderCO2, float orderProfit)
    {
        if (deliveryResultText == null) return;
        if (deliveryActive)
        {
            string remaining = pendingOrders == 1 ? "Resta 1 pedido" : "Restam " + pendingOrders + " pedidos";
            deliveryResultText.text = "<b><color=#B2D925>PEDIDO ENTREGUE!</color></b> — " + remaining
                + "\n" + (timeExpired ? (lastOrderWasLate ? "Entregue com atraso | Prazo da carga esgotado" : "Pedido entregue no prazo | Prazo da carga esgotado")
                    : "Prazo restante da carga: " + Mathf.CeilToInt(currentDeliveryTime) + "s")
                + "\nCusto do trecho: R$ " + deliveryCost.ToString("0.00")
                + " | CO₂: " + orderCO2.ToString("0") + " g"
                + "\nLucro deste pedido: R$ " + orderProfit.ToString("0.00");
            if (!string.IsNullOrEmpty(lastEnvironmentalResult))
                deliveryResultText.text += "\n" + lastEnvironmentalResult;
        }
        else
        {
            deliveryResultText.text = "<b><color=#B2D925>CARGA CONCLUÍDA!</color></b> — " + ordersInBatch
                + (ordersInBatch == 1 ? " pedido entregue" : " pedidos entregues")
                + "\n" + (batchLateOrders == 0 ? "Entregue dentro do prazo"
                    : "Pedidos com atraso: " + batchLateOrders + "/" + ordersInBatch)
                + "\nCusto total: R$ " + batchCost.ToString("0.00")
                + " | CO₂ total: " + batchCO2.ToString("0") + " g"
                + "\nLucro total da carga: R$ " + batchProfit.ToString("0.00")
                + "\nVolte ao Centro para pegar novos pedidos.";
        }
        if (deliveryResultPanel != null) deliveryResultPanel.SetActive(true);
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
                + " | CO₂: " + batchCO2.ToString("0") + " g"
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
        yield return new WaitForSeconds(Mathf.Max(1f, deliveryActive ? newDeliveryDelay : cargoSummaryDuration));
        // Uma espera antiga nao pode esconder o resultado de outra entrega.
        if (version != deliveryVersion || IsPhaseCompleted()) yield break;
        waitingForNextDelivery = false;
        if (!deliveryActive && timeUpMessage != null) timeUpMessage.SetActive(false);
        if (deliveryResultPanel != null) deliveryResultPanel.SetActive(false);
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
