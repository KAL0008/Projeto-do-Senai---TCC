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

    [Header("Resultado da Entrega")]
    public GameObject deliveryResultPanel;
    public TMP_Text deliveryResultText;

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
    [Min(1)] public int deliveriesToFinish = 10;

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

    void Awake()
    {
        // Ler a escolha antes de o GridManager gerar o mapa em Start.
        FaseAtual = PhaseProgress.SelectedPhase;
        deliveriesToFinish = Mathf.Max(1, deliveriesToFinish);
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
        RefreshTakeOrderButton();
    }

    void ShowInstructions()
    {
        phaseStarted = false;
        deliveryActive = false;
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
                + "\n\nSua meta: concluir " + GetDeliveriesToFinish() + " entregas."
                + "\n\n1. No Centro, clique em PEGAR PEDIDO para receber uma entrega."
                + "\n2. Clique no destino, confira a rota e clique em INICIAR ROTA."
                + "\n3. Entregue antes do prazo e procure reduzir custos e CO2."
                + "\n4. Após entregar, retorne ao Centro e clique em PEGAR PEDIDO novamente."
                + "\n\nObserve o trânsito, os bloqueios e a condição do veículo."
                + "\n\nCada pedido tem um prazo sorteado. O cronômetro começa em PEGAR PEDIDO.";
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
        if (!CanTakeOrder() || !gridManager.TryPrepareOrder()) return;
        deliveryActive = true;
        deliveryVersion++;
        int minimum = Mathf.Clamp(minimumDeliveryTime, 1, 86400);
        int maximum = Mathf.Clamp(maximumDeliveryTime, minimum, 86400);
        deliveryTime = Random.Range(minimum, maximum + 1);
        currentDeliveryTime = deliveryTime;
        deliveryCompleted = false;
        timeExpired = false;
        waitingForNextDelivery = false;
        if (timeUpMessage != null) timeUpMessage.SetActive(false);
        if (deliveryResultPanel != null) deliveryResultPanel.SetActive(false);
        if (co2Manager != null) co2Manager.StartNewDelivery();
        UpdateTimerText();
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
        deliveryCompleted = true;
        deliveryActive = false;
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
        ShowDeliveryResult(deliveryCost);
        Debug.Log("ENTREGA CONCLUÍDA! Fase " + FaseAtual + ": " + completedDeliveries);
        RefreshTakeOrderButton();
        if (IsPhaseCompleted())
        {
            PhaseProgress.CompletePhase(FaseAtual);
            ShowPhaseResult();
        }
    }

    void ShowDeliveryResult(float deliveryCost)
    {
        if (deliveryResultText == null) return;
        float deliveryCO2 = co2Manager != null ? co2Manager.GetDeliveryCO2() : 0f;
        float deliveryProfit = moneyManager != null ? moneyManager.GetLastDeliveryProfit() : 0f;
        string environmentalResult = co2Manager != null ? co2Manager.GetEnvironmentalResult() : "";
        string timeResult = timeExpired
            ? "Prazo: ESGOTADO"
            : "Tempo restante: " + Mathf.CeilToInt(currentDeliveryTime) + "s";
        deliveryResultText.text = "ENTREGA CONCLUÍDA!\n\n" + timeResult
            + "\nCusto: R$ " + deliveryCost.ToString("0.00")
            + "\nCO2: " + deliveryCO2.ToString("0") + " g"
            + "\nLucro: R$ " + deliveryProfit.ToString("0.00")
            + "\n\n" + environmentalResult;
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
                : "FASE " + FaseAtual + " CONCLUÍDA!\n\nEntregas: " + completedDeliveries
                    + "/" + GetDeliveriesToFinish()
                    + "\n\nAvance para a fase " + (FaseAtual + 1) + " para expandir o mapa.";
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
        if (deliveriesText != null)
            deliveriesText.text = "Entregas: " + completedDeliveries + "/" + GetDeliveriesToFinish();
        if (phaseText != null) phaseText.text = "Fase: " + FaseAtual + "/" + TotalPhases;
    }

    public IEnumerator WaitForNextDelivery()
    {
        if (!phaseStarted || IsPhaseCompleted()) yield break;
        int version = deliveryVersion;
        waitingForNextDelivery = true;
        yield return new WaitForSeconds(Mathf.Max(0f, newDeliveryDelay));
        // Uma espera antiga nao pode esconder o resultado de outra entrega.
        if (version != deliveryVersion || IsPhaseCompleted()) yield break;
        if (timeUpMessage != null) timeUpMessage.SetActive(false);
        if (deliveryResultPanel != null) deliveryResultPanel.SetActive(false);
    }

    public void SetDeliveryTime(float newTime) { deliveryTime = Mathf.Max(1f, newTime); }
    public bool IsDeliveryCompleted() { return deliveryCompleted; }
    public bool IsTimeExpired() { return timeExpired; }
    public bool IsWaitingForNextDelivery() { return waitingForNextDelivery; }
    public bool IsPhaseCompleted() { return completedDeliveries >= GetDeliveriesToFinish(); }
    public bool IsGameFinished() { return FaseAtual == TotalPhases && IsPhaseCompleted(); }
    public float GetCurrentDeliveryTime() { return currentDeliveryTime; }
    public int GetCompletedDeliveries() { return completedDeliveries; }
    public int GetDeliveriesToFinish() { return Mathf.Max(1, deliveriesToFinish); }
    public int GetTotalCompletedDeliveries() { return totalCompletedDeliveries; }
}
