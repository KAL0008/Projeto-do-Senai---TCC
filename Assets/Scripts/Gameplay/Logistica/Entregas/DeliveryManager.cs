using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Serialization;
using UnityEngine.SceneManagement;
using TMPro;

[RequireComponent(typeof(PhaseLearningManager), typeof(GameplayTutorial))]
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
    private PhaseLearningManager learning;
    private GameplayTutorial tutorial;
    public PhaseLearningManager Learning => learning;

    [Header("Interface")]
    public TMP_Text timerText;
    public TMP_Text deliveriesText;
    public TMP_Text pendingOrdersText;

    [Header("Prévia dos pedidos no Centro")]
    public TMP_Text orderPreviewText;
    [Tooltip("Textos dentro dos três botões/cartões de pedido, na ordem 1, 2 e 3.")]
    public TMP_Text[] orderOptionTexts = new TMP_Text[3];
    [Tooltip("Componentes OrderPaperCard dos três papéis, na mesma ordem das ofertas.")]
    public OrderPaperCard[] orderPaperCards = new OrderPaperCard[3];
    private bool offerReady;
    private int selectedOfferIndex = -1;
    public int SelectedOfferIndex => selectedOfferIndex;
    private readonly OrderOffer[] orderOffers = new OrderOffer[3];

    private sealed class OrderOffer
    {
        public int[] spaces;
        public float time;
    }

    [Header("Histórico de entregas da fase")]
    public GameObject deliveryResultPanel;
    public TMP_Text deliveryResultText;
    public TMP_Text deliveryHistoryHeader;
    public ScrollRect deliveryHistoryScroll;
    public GameObject centerPanel;
    private readonly List<string> deliveryHistory = new List<string>();
    public struct HistoryEntry
    {
        public int number;
        public bool late;
        public float payment, cost, co2, result;
    }
    readonly List<HistoryEntry> historyEntries = new List<HistoryEntry>();
    public System.Collections.Generic.IReadOnlyList<HistoryEntry> HistoryEntries => historyEntries;

    [Header("Aviso curto de pedido entregue")]
    public string OperationNotice { get; private set; } = "";
    public bool IsRouteBlockedNotice { get; private set; }
    public bool IsDeliveryNotice { get; private set; }
    public bool IsServiceNotice { get; private set; }
    public bool IsPenaltyNotice { get; private set; }
    private float noticeRemaining, noticeBegan;
    public float NoticeAge => Time.unscaledTime - noticeBegan;
    public TMP_Text deliveryNoticeText;
    public GameObject deliveryNoticePanel;
    [FormerlySerializedAs("newDeliveryDelay")]
    [Min(0.1f)] public float deliveryNoticeDuration = 3f;

    [Header("Fases")]
    public TMP_Text phaseText;
    public GameObject phaseResultPanel;
    public TMP_Text phaseResultText;
    public TMP_Text phaseComparisonText;
    public TMP_Text phaseResultTitle;
    public Button retryPhaseButton;
    public Button nextPhaseButton;
    public Button returnToMenuButton;
    [Tooltip("Nome exato da cena do menu principal, incluida na build.")]
    public string mainMenuSceneName = "Menu";

    [Header("Instrucoes iniciais")]
    public GameObject instructionsPanel;

    [Header("Delivery")]
    [Min(1)] public int minimumDeliveryTime = 30;
    [Min(1)] public int maximumDeliveryTime = 60;
    public float deliveryTime { get; private set; } = 30f;
    public Button takeOrderButton;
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
        new PhaseDeliverySettings(4, 0f, 1),
        new PhaseDeliverySettings(5, .35f, 2),
        new PhaseDeliverySettings(6, .50f, 3),
        new PhaseDeliverySettings(7, .65f, 4),
        new PhaseDeliverySettings(8, .80f, 5)
    };
    private int pendingOrders;

    public const int TotalPhases = PhaseProgress.TotalPhases;
    public int FaseAtual { get; private set; } = 1;
    public bool UsesIntroInterface => FaseAtual == 1 && !IsFreePlay && !TrainingSession.Active;
    public bool IsFreePlay {get;private set;}
    public FreePlayRun FreePlay {get;private set;}

    private float currentDeliveryTime;
    private bool deliveryCompleted;
    private bool timeExpired;
    private int completedDeliveries;
    private int totalCompletedDeliveries;
    private bool changingPhase;
    private bool phaseStarted;
    private bool deliveryActive;
    private bool deliveryClockStarted;
    private float offeredDeliveryTime;
    public bool IsPlanningDelivery => deliveryActive && !deliveryClockStarted;
    public UrbanEventDirector Events {get;private set;}
    public bool ExtendActiveDeadline(float seconds)
    {
        if(!phaseStarted||!deliveryActive||timeExpired||seconds<=0)return false;
        deliveryTime+=seconds;currentDeliveryTime+=seconds;UpdateTimerText();return true;
    }

    public void RefreshPlanningDeadline()
    {
        if (!IsPlanningDelivery || gridManager == null) return;
        deliveryTime = PhaseDeliveryDifficultyManager.AdjustDeadline(offeredDeliveryTime,
            gridManager.EstimateDeliveryTourSeconds(), pendingOrders, FaseAtual);
        currentDeliveryTime = deliveryTime;
        UpdateTimerText();
    }

    void OnValidate() { ValidatePhaseSettings(); }

    void ValidatePhaseSettings()
    {
        if (phaseSettings == null) phaseSettings = new PhaseDeliverySettings[TotalPhases];
        if (phaseSettings.Length != TotalPhases) System.Array.Resize(ref phaseSettings, TotalPhases);
        int[] goals = { 4, 5, 6, 7, 8 };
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
        int remaining = IsFreePlay?5:GetDeliveriesToFinish() - completedDeliveries;
        if (remaining <= 0) return 0;
        int maximum = Mathf.Min(settings.maximumOrders, remaining);
        if (maximum <= 1 || Random.value >= settings.multipleOrderChance) return 1;
        return Random.Range(2, maximum + 1);
    }

    void Awake()
    {
        // Ler a escolha antes de o GridManager gerar o mapa em Start.
        learning = GetComponent<PhaseLearningManager>();
        tutorial = GetComponent<GameplayTutorial>();
        if (learning == null) learning = gameObject.AddComponent<PhaseLearningManager>();
        IsFreePlay=!TrainingSession.Active&&PhaseProgress.FreePlaySelected;
        FaseAtual = TrainingSession.Active ? 1 : IsFreePlay?5:PhaseProgress.SelectedPhase;
        if(!TrainingSession.Active)Events=GetComponent<UrbanEventDirector>()??gameObject.AddComponent<UrbanEventDirector>();
        if (TrainingSession.Active)
        {
            if (GetComponent<FirstDayTraining>() == null)
                Debug.LogError("Configure FirstDayTraining na cena Tutorial.");
        }
        else if (GetComponent<PhaseCoach>() == null) gameObject.AddComponent<PhaseCoach>();
        if (cargoManager == null) cargoManager = FindAnyObjectByType<CargoManager>();
        ConfigureOrderPaperCards();
        ValidatePhaseSettings();
        ConfigureResultPanel();
        HideDeliveryNotice();
        UpdateTimerText();
        RefreshTakeOrderButton();
        if (deliveryResultPanel != null) deliveryResultPanel.SetActive(false);
        if (phaseResultPanel != null) phaseResultPanel.SetActive(false);
        if (nextPhaseButton != null) nextPhaseButton.gameObject.SetActive(false);
        if (returnToMenuButton != null) returnToMenuButton.gameObject.SetActive(false);
        if (retryPhaseButton != null) retryPhaseButton.gameObject.SetActive(false);
    }

    void Start()
    {
        if (TrainingSession.Active || TrainingSession.ConsumeIntroSkip()) StartGame();
        else ShowInstructions();
    }

    void Update()
    {
        if (noticeRemaining > 0 && !GameOptions.BlocksInput && Time.timeScale > 0
            && (centerPanel == null || !centerPanel.activeInHierarchy))
        {
            noticeRemaining -= Time.unscaledDeltaTime;
            if (noticeRemaining <= 0) { OperationNotice = ""; IsDeliveryNotice = IsServiceNotice = IsRouteBlockedNotice = IsPenaltyNotice = false; }
        }
        if(IsFreePlay&&FreePlay!=null)FreePlay.UpdateNotice();
        UpdateDeliveryTimer();
        EnsureOrderOffer();
        RefreshOrderPreview();
        RefreshTakeOrderButton();
        CloseHistoryWhenUnavailable();
    }

    void LateUpdate()
    {
        if (phaseResultPanel == null || !phaseResultPanel.activeInHierarchy || phaseResultText == null) return;
        var canvas = phaseResultText.canvas;
        if (canvas == null) return;
        float scale = Mathf.Clamp(((RectTransform)canvas.rootCanvas.transform).rect.height / 1080f, .5f, 2f);
        foreach (var text in new[] { phaseResultText, phaseComparisonText })
        {
            if (text == null) continue;
            // O conteúdo rola no relatório; mantém a leitura em vez de reduzir o texto inteiro.
            text.enableAutoSizing = false;
            text.fontSize = 26f * scale;
        }
    }

    void ShowInstructions()
    {
        deliveryHistory.Clear();
        historyEntries.Clear();
        RefreshHistoryText();
        CloseDeliveryHistory();
        HideDeliveryNotice();
        ClearOrderOffers();
        phaseStarted = false;
        deliveryActive = false;
        deliveryClockStarted = false;
        pendingOrders = 0;
        if (cargoManager != null) cargoManager.ClearCargo();
        UpdateDeliveriesText();
        currentDeliveryTime = 0f;
        deliveryCompleted = false;
        timeExpired = false;
        UpdateTimerText();
        tutorial.ShowIntro();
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
        UpdateDeliveriesText();
        if(IsFreePlay)FreePlay=new FreePlayRun(this);
        if (learning != null) learning.BeginPhase(this);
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
        if (TrainingSession.Active && completedDeliveries > 0) return false;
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
        int minimum = Mathf.Clamp(minimumDeliveryTime, 1, 86400);
        int maximum = Mathf.Clamp(maximumDeliveryTime, minimum, 86400);
        for (int i = 0; i < orderOffers.Length; i++)
        {
            if (TrainingSession.Active && i > 0) { orderOffers[i] = null; continue; }
            // Sempre manter uma alternativa pequena, inclusive depois de comprar uma van.
            // Permite continuar com a bicicleta quando o saldo ou a autonomia são baixos.
            int count = cargoManager.PlanOrders(TrainingSession.Active ? 2 : i == 0 ? 1 : DrawOrderCount(), FaseAtual,
                i == 0 ? VehicleManager.VehicleType.Bicycle : planningVehicle);
            if (count <= 0)
            {
                cargoManager.ClearPlannedOrders();
                return;
            }
            orderOffers[i] = new OrderOffer
            {
                spaces = cargoManager.GetPlannedOrdersSnapshot(),
                time = TrainingSession.Active ? 180f : Random.Range(minimum, maximum + 1)
                    + Mathf.Max(0f, extraSecondsPerOrder) * (count - 1)
            };
        }
        cargoManager.ClearPlannedOrders();
        selectedOfferIndex = -1;
        offerReady = true;
    }

    public bool CanAcceptOrderOffer()
    {
        if (TrainingSession.Active && !FirstDayTraining.AllowsAccepting) return false;
        return CanTakeOrder() && offerReady && moneyManager != null
            && cargoManager.vehicleManager != null
            && selectedOfferIndex >= 0 && selectedOfferIndex < orderOffers.Length
            && orderOffers[selectedOfferIndex] != null
            && cargoManager.CanCarryPlannedOrders(cargoManager.vehicleManager.currentVehicle);
    }

    void RefreshOrderPreview()
    {
        bool optionsVisible = CanTakeOrder() && offerReady;
        for (int i = 0; i < orderOffers.Length; i++)
        {
            if (orderPaperCards != null && i < orderPaperCards.Length
                && orderPaperCards[i] != null)
                orderPaperCards[i].SetAvailable(optionsVisible && orderOffers[i] != null);

            if (orderOptionTexts == null || i >= orderOptionTexts.Length
                || orderOptionTexts[i] == null) continue;
            if (!orderOptionTexts[i].richText)
                orderOptionTexts[i].richText = true;
            string offerText = optionsVisible && orderOffers[i] != null
                ? BuildOfferText(orderOffers[i], i)
                : "PEDIDO " + (i + 1);
            if (orderOptionTexts[i].text != offerText)
                orderOptionTexts[i].text = offerText;
        }

        if (orderPreviewText == null) return;
        string status = deliveryActive
            ? "CARGA EM ANDAMENTO\nEntregue os " + pendingOrders + " pedido(s) restantes."
            : !phaseStarted || IsPhaseCompleted()
                ? "PEDIDOS\nInicie a fase para consultar as ofertas."
                : !CanTakeOrder()
                    ? "PEDIDOS\nVá ao Centro de distribuição para escolher uma carga."
                    : !offerReady
                        ? "Gerando ofertas de carga..."
                        : selectedOfferIndex < 0
                            ? "Escolha uma das três cargas e clique em ACEITAR CARGA."
                            : CanAcceptOrderOffer()
                                ? "CARGA " + (selectedOfferIndex + 1) + " SELECIONADA\n" + cargoManager.PlannedOrderCount + " pedido(s) • " + cargoManager.PlannedSpaceCount + "/" + CargoManager.GetCapacity(cargoManager.vehicleManager.currentVehicle) + " espaços. Confirme em ACEITAR CARGA."
                                : "CARGA " + (selectedOfferIndex + 1) + " SELECIONADA\nUse um veículo compatível antes de aceitar.";
        if (orderPreviewText.text != status) orderPreviewText.text = status;
    }

    public struct OfferPresentation
    {
        public float payment;
        public int seconds, spaces;
        public string description;
        public bool needsVan, compatible;
    }
    public bool TryGetOfferPresentation(int index, out OfferPresentation result)
    {
        result=default;
        if(index<0||index>=orderOffers.Length||orderOffers[index]==null||!offerReady)return false;
        var offer=orderOffers[index];int small=0,bulky=0;
        foreach(int size in offer.spaces){result.spaces+=size;if(size==3)bulky++;else small++;}
        result.payment=moneyManager.GetDeliveryPayment()*offer.spaces.Length;
        result.seconds=Mathf.CeilToInt(offer.time);
        result.description=small>0?small+(small==1?" pedido pequeno":" pedidos pequenos"):"";
        if(bulky>0)result.description+=(small>0?" + ":"")+bulky+(bulky==1?" pedido volumoso":" pedidos volumosos");
        result.needsVan=bulky>0||result.spaces>CargoManager.GetCapacity(VehicleManager.VehicleType.Bicycle);
        var vehicle=cargoManager.vehicleManager.currentVehicle;
        result.compatible=result.spaces<=CargoManager.GetCapacity(vehicle)&&(vehicle!=VehicleManager.VehicleType.Bicycle||bulky==0);
        return true;
    }

    string BuildOfferText(OrderOffer offer, int index)
    {
        int small = 0;
        int bulky = 0;
        int spaces = 0;
        foreach (int itemSpaces in offer.spaces)
        {
            spaces += itemSpaces;
            if (itemSpaces == 3) bulky++;
            else small++;
        }
        bool needsVan = bulky > 0 || spaces > CargoManager.GetCapacity(VehicleManager.VehicleType.Bicycle);
        VehicleManager.VehicleType vehicle = cargoManager.vehicleManager.currentVehicle;
        bool compatible = spaces <= CargoManager.GetCapacity(vehicle)
            && (vehicle != VehicleManager.VehicleType.Bicycle || bulky == 0);

        string orderDescription = "";
        if (small > 0)
        {
            orderDescription = small == 1
                ? "1 pedido pequeno"
                : small + " pedidos pequenos";
        }

        if (bulky > 0)
        {
            string bulkyDescription = bulky == 1
                ? "1 pedido volumoso"
                : bulky + " pedidos volumosos";

            if (!string.IsNullOrEmpty(orderDescription))
                orderDescription += "\n";

            orderDescription += bulkyDescription;
        }

        string payment = (moneyManager.GetDeliveryPayment() * offer.spaces.Length)
            .ToString("0.00");
        string deadline = Mathf.CeilToInt(offer.time) + " s";
        string vehicleRequirement = needsVan ? "Van" : "Qualquer veículo";
        string compatibility = compatible
            ? "Veículo compatível"
            : "Precisa de veículo maior";
        string selected = selectedOfferIndex == index
            ? "\n<size=95%><b><color=#486200>SELECIONADO</color></b></size>"
            : "";

        return "<size=115%><b>CARGA " + (index + 1).ToString("00") + "</b></size>"
            + "\n<size=160%><b>R$ " + payment + "</b></size>"
            + "\n<size=120%><b>Prazo mínimo: " + deadline + "</b></size>"
            + "\n<size=88%>" + orderDescription
            + "\n" + spaces + (spaces == 1 ? " espaço" : " espaços")
            + " · " + vehicleRequirement + "</size>"
            + "\n<size=95%><b><color=" + (compatible ? "#486200" : "#9B482D") + ">" + compatibility
            + "</color></b></size>"
            + selected;
    }

    void ConfigureOrderPaperCards()
    {
        if (orderPaperCards == null) return;
        for (int i = 0; i < Mathf.Min(3, orderPaperCards.Length); i++)
        {
            if (orderPaperCards[i] == null) continue;
            orderPaperCards[i].Configure(this, i);
        }
    }

    public void SelectOrderOffer(int index)
    {
        if (TrainingSession.Active && (index != 0 || !FirstDayTraining.AllowsSelectingCargo)) return;
        if (!CanTakeOrder() || !offerReady || index < 0 || index >= orderOffers.Length
            || orderOffers[index] == null) return;
        if (!cargoManager.SetPlannedOrders(orderOffers[index].spaces)) return;
        if (selectedOfferIndex != index) GameAudio.Play(GameSound.Select);
        selectedOfferIndex = index;
        TrainingSession.Signal("cargo.selected");
        UpdateSelectedPaperVisuals();
        RefreshOrderPreview();
        RefreshTakeOrderButton();
    }

    void ClearOrderOffers()
    {
        offerReady = false;
        selectedOfferIndex = -1;
        for (int i = 0; i < orderOffers.Length; i++) orderOffers[i] = null;
        UpdateSelectedPaperVisuals();
        if (cargoManager != null) cargoManager.ClearPlannedOrders();
    }

    void UpdateSelectedPaperVisuals()
    {
        if (orderPaperCards == null) return;
        for (int i = 0; i < Mathf.Min(orderOffers.Length, orderPaperCards.Length); i++)
        {
            if (orderPaperCards[i] != null)
                orderPaperCards[i].SetSelected(i == selectedOfferIndex);
        }
    }

    public void TakeOrder()
    {
        if (TrainingSession.Active && !FirstDayTraining.AllowsAccepting) return;
        // A primeira consulta apenas prepara a oferta; nunca aceita uma carga invisível.
        if (!offerReady)
        {
            EnsureOrderOffer();
            RefreshOrderPreview();
            return;
        }
        if (!CanAcceptOrderOffer()) return;
        OrderOffer selectedOffer = orderOffers[selectedOfferIndex];
        int requestedOrders = cargoManager.PlannedOrderCount;
        if (!gridManager.TryPrepareOrder(requestedOrders)) return;
        cargoManager.AssignDestinations(gridManager.GetPendingDestinations());
        pendingOrders = gridManager.PendingOrderCount;
        HideDeliveryNotice();
        deliveryActive = true;
        deliveryClockStarted = false;
        offeredDeliveryTime = selectedOffer.time;
        Events?.CargoAccepted();
        RefreshPlanningDeadline();
        ClearOrderOffers();
        currentDeliveryTime = deliveryTime;
        deliveryCompleted = false;
        timeExpired = false;
        if (deliveryResultPanel != null) deliveryResultPanel.SetActive(false);
        if (co2Manager != null) co2Manager.StartNewDelivery();
        UpdateTimerText();
        UpdateDeliveriesText();
        RefreshTakeOrderButton();
        gridManager.LogisticsPlan?.CargoAccepted();
        TrainingSession.Signal("cargo.accepted");
        if (!TrainingSession.Active && !IsFreePlay && FaseAtual == 1 && completedDeliveries == 0 &&
            gridManager.ApplyDeliveryTour(gridManager.routeInfoManager.TourPriorities, true, out _, notify: false))
        {
            ShowOperationNotice("Rota sugerida pronta. Confira o tempo e o custo em Rota e confirme o plano para sair.");
            return;
        }
        ShowOperationNotice("Carga aceita • " + pendingOrders + " destino(s). Organize, desenhe ou gere o percurso e confirme o plano para liberar a saída.");
    }

    void UpdateDeliveryTimer()
    {
        
        if (!phaseStarted || !deliveryActive || !deliveryClockStarted || deliveryCompleted || timeExpired || IsPhaseCompleted() || changingPhase
            || (gridManager != null && gridManager.GameplaySuspended)) return;
        currentDeliveryTime = Mathf.Max(0f, currentDeliveryTime - Time.deltaTime);
        if (currentDeliveryTime <= 0f)
        {
            timeExpired = true;
            Debug.Log("PRAZO ESGOTADO!");
        }
        UpdateTimerText();
    }

    // Uma única partida do relógio por carga; não reinicia entre os destinos.
    public void BeginDeliveryRoute()
    {
        if(gridManager!=null&&gridManager.LogisticsPlan!=null&&!gridManager.LogisticsPlan.AllowMovement(false))return;
        if (!phaseStarted || !deliveryActive || deliveryClockStarted || changingPhase || IsPhaseCompleted()) return;
        deliveryClockStarted = true;
        UpdateTimerText();
    }

    void UpdateTimerText()
    {
        if (timerText == null) return;
        timerText.gameObject.SetActive(true);
        timerText.text = deliveryActive
            ? timeExpired ? "<color=#FFD54F>Entrega em atraso</color>" : IsPlanningDelivery ? "Prazo: " + Mathf.CeilToInt(currentDeliveryTime) + "s • na saída"
                : "Prazo: " + Mathf.CeilToInt(currentDeliveryTime) + "s"
            : "Sem carga ativa";
    }

    public void CompleteDelivery(GridCell destination = null)
    {
        if (!phaseStarted || !deliveryActive || deliveryCompleted || IsPhaseCompleted() || changingPhase) return;
        if (pendingOrders <= 0 || gridManager == null
            || gridManager.PendingOrderCount != pendingOrders - 1) return;
        // O GridManager remove o endereco antes desta chamada: impede pagamento duplicado.
        pendingOrders--;
        GameAudio.Play(!IsFreePlay&&completedDeliveries + 1 >= GetDeliveriesToFinish() ? GameSound.PhaseComplete : GameSound.Delivery);
        if (cargoManager != null) cargoManager.Deliver(destination);
        gridManager.LogisticsPlan?.Delivered(destination,timeExpired);
        deliveryCompleted = pendingOrders == 0;
        deliveryActive = pendingOrders > 0;
        if (!deliveryActive) TrainingSession.Signal("cargo.delivered.all");
        else TrainingSession.Signal("cargo.delivered.partial");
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
        float eventBonus=Events!=null?Events.ResolveDelivery(!timeExpired):0;
        if (moneyManager != null) moneyManager.CompleteDelivery(deliveryCost,eventBonus);
        float orderCO2 = co2Manager != null ? co2Manager.GetDeliveryCO2() : 0f;
        float orderProfit = moneyManager != null ? moneyManager.GetLastDeliveryProfit() : 0f;
        if (learning != null)
            learning.RecordDelivery(timeExpired, moneyManager != null ? moneyManager.LastDeliveryPayment : 0f);
        if(!deliveryActive)Events?.EndCargo();
        RecordDeliveryResult(deliveryCost, orderCO2, orderProfit);
        if (!IsPhaseCompleted()) ShowDeliveryNotice();
        Debug.Log("ENTREGA CONCLUÍDA! Fase " + FaseAtual + ": " + completedDeliveries);
        if(IsFreePlay&&FreePlay!=null){FreePlay.RecordDelivery(timeExpired);if(learning!=null)learning.RefreshSessionHUD();}
        RefreshTakeOrderButton();
        if (IsPhaseCompleted() && !TrainingSession.Active)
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
        }
    }

    void ConfigureResultPanel()
    {
        if (deliveryResultPanel != null)
        {
            CanvasGroup group = deliveryResultPanel.GetComponent<CanvasGroup>();
            if (group == null) group = deliveryResultPanel.AddComponent<CanvasGroup>();
            group.alpha = 1f;
            group.interactable = true;
            group.blocksRaycasts = true;
        }
        if (deliveryResultText != null) deliveryResultText.raycastTarget = false;
        if (deliveryNoticeText != null) deliveryNoticeText.raycastTarget = false;
    }

    bool CanViewHistory()
    {
        return phaseStarted && !changingPhase && !IsPhaseCompleted()
            && gridManager != null && !gridManager.IsMoving()
            && gridManager.IsAtDistributionCenter()
            && centerPanel != null && centerPanel.activeInHierarchy;
    }

    void CloseHistoryWhenUnavailable()
    {
        if (!CanViewHistory())
            CloseDeliveryHistory();
    }

    public void CloseDeliveryHistory()
    {
        if (deliveryResultPanel != null && deliveryResultPanel.activeSelf)
            deliveryResultPanel.SetActive(false);
    }

    void RecordDeliveryResult(float cost, float co2, float profit)
    {
        historyEntries.Add(new HistoryEntry { number=completedDeliveries, late=timeExpired,
            payment=moneyManager!=null?moneyManager.LastDeliveryPayment:0, cost=cost, co2=co2, result=profit });
        if (IsFreePlay && historyEntries.Count > 80) historyEntries.RemoveAt(0);
        string record = "<b>Pedido " + completedDeliveries.ToString("00") + "</b>   "
            + (timeExpired ? "<color=#FFD18A>COM ATRASO</color>" : "<color=#B2D925>NO PRAZO</color>")
            + "\n<size=85%>Percurso: R$ " + cost.ToString("0.00")
            + "   •   CO₂ do trecho: " + co2.ToString("0.#") + " g"
            + "   •   Pagamento - percurso: R$ " + profit.ToString("0.00")
            +(moneyManager!=null&&moneyManager.LastDeliveryBonus>0?"   •   Bônus: +R$ "+moneyManager.LastDeliveryBonus.ToString("0.00"):"")+"</size>";
        deliveryHistory.Add(record);
        if(IsFreePlay&&deliveryHistory.Count>80)deliveryHistory.RemoveAt(0);
        RefreshHistoryText();
    }

    void RefreshHistoryText()
    {
        if (deliveryResultText == null) return;
        if (deliveryHistoryHeader != null)
            deliveryHistoryHeader.text = "Histórico de entregas <color=#B2D925>• " + (IsFreePlay?"Modo livre":"Fase "+FaseAtual) + "</color>"
                + "\n<size=55%>" + deliveryHistory.Count + (deliveryHistory.Count == 1 ? " pedido entregue" : " pedidos entregues")
                + (IsFreePlay?" recentes da sessão • Limite: 80 registros</size>":" nesta fase • Mais recentes primeiro</size>");
        StringBuilder text = new StringBuilder(deliveryHistoryHeader == null ? "HISTÓRICO DE ENTREGAS — FASE " + FaseAtual + "\n\n" : "");
        text.Append("<size=85%>Valores por pedido: pagamento menos percurso.\nRetornos e serviços entram no custo da fase; compras são investimento.</size>\n\n");
        if (FaseAtual >= 4) text.Append("<size=85%>CO₂ do histórico: trecho até cada entrega. A média da fase inclui retornos e serviços.</size>\n\n");
        if (deliveryHistory.Count == 0)
            text.Append("<b>Nenhuma entrega por enquanto.</b>\n\nConclua um pedido para registrar prazo, custo, CO₂ e resultado aqui.\nA lista é reiniciada ao começar outra fase ou repetir a atual.");
        for (int i = deliveryHistory.Count - 1; i >= 0; i--)
            text.Append(i == deliveryHistory.Count - 1 ? "" : "\n\n").Append(deliveryHistory[i]);
        deliveryResultText.text = text.ToString();
        if (deliveryHistoryScroll != null) { deliveryHistoryScroll.StopMovement(); deliveryHistoryScroll.verticalNormalizedPosition = 1f; }
    }

    public void ShowOperationNotice(string message)
    {
        if (TrainingSession.Active) return;
        HideDeliveryNotice();
        OperationNotice = message;
        noticeBegan = Time.unscaledTime;
        noticeRemaining = Mathf.Max(3f, deliveryNoticeDuration);
    }

    public void ShowRouteBlockedNotice(string message)
    {
        if (TrainingSession.Active) return;
        ShowOperationNotice(message);
        IsRouteBlockedNotice = true;
    }

    public void ShowPenaltyNotice(string message)
    {
        if (TrainingSession.Active) return;
        ShowOperationNotice(message);
        IsPenaltyNotice = true;
    }

    void ShowDeliveryNotice()
    {
        string status = timeExpired ? "<color=#FFD18A>Com atraso</color>" : "No prazo · Sobram " + Mathf.CeilToInt(currentDeliveryTime) + " s";
        string payment = moneyManager != null ? " · Pagamento: " + CenterDashboardView.Currency(moneyManager.LastDeliveryPayment)
            +(moneyManager.LastDeliveryBonus>0?" (bônus +"+CenterDashboardView.Currency(moneyManager.LastDeliveryBonus)+")":"") : "";
        ShowOperationNotice("<b>Entrega " + completedDeliveries + " concluída</b>" + payment
            + " · " + status + "\n"
            + (pendingOrders > 0 ? (pendingOrders == 1 ? "Resta 1 destino. " : "Restam " + pendingOrders + " destinos. ") + "Siga a linha verde até a próxima parada."
                : "Carga concluída. Siga a linha verde de volta ao Centro."));
        IsDeliveryNotice = true;
    }

    public void ShowServiceNotice(string title, string result, float paid)
    {
        if (TrainingSession.Active || !phaseStarted || IsPhaseCompleted()) return;
        ShowOperationNotice("<b>" + title + "</b> • " + result + "\nPago: R$ "
            + paid.ToString("N2", System.Globalization.CultureInfo.GetCultureInfo("pt-BR"))
            + ". Confira a rota antes de sair.");
        IsServiceNotice = true;
    }

    void HideDeliveryNotice()
    {
        OperationNotice = ""; noticeRemaining = 0; IsDeliveryNotice = IsServiceNotice = false;
        IsRouteBlockedNotice = IsPenaltyNotice = false;
        if (deliveryNoticeText != null) deliveryNoticeText.gameObject.SetActive(false);
        if (deliveryNoticePanel != null) deliveryNoticePanel.SetActive(false);
    }

    void ShowPhaseResult()
    {
        HideDeliveryNotice();
        if (deliveryResultPanel != null) deliveryResultPanel.SetActive(false);
        bool finished = IsGameFinished();
        if (phaseResultTitle != null) phaseResultTitle.text = "FASE " + FaseAtual + " CONCLUÍDA"
            + (finished ? " • URBANLINK FLOW" : " • RELATÓRIO DA OPERAÇÃO");
        string report = learning != null ? learning.FinishPhase() : "Relatório indisponível.";
        if (phaseResultTitle != null && learning != null)
            phaseResultTitle.text = "FASE " + FaseAtual
                + (learning.AreObjectivesMet ? " • OBJETIVOS CUMPRIDOS" : " • ENTREGAS CONCLUÍDAS");
        if (phaseResultText != null) phaseResultText.text = report;
        if (phaseComparisonText != null) phaseComparisonText.text = learning != null ? learning.GetComparisonReport() : "";
        if (retryPhaseButton != null) { retryPhaseButton.gameObject.SetActive(true); retryPhaseButton.interactable = true; }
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
            Canvas.ForceUpdateCanvases();
            foreach (TMP_Text text in new[] { phaseResultText, phaseComparisonText })
            {
                if (text == null) continue;
                ScrollRect scroll = text.GetComponentInParent<ScrollRect>();
                if (scroll == null) continue;
                LayoutRebuilder.ForceRebuildLayoutImmediate(scroll.content);
                scroll.StopMovement();
                scroll.verticalNormalizedPosition = 1f;
            }
        }
    }

    public void RetryCurrentPhase()
    {
        if (changingPhase || !IsPhaseCompleted() || gridManager == null || gridManager.IsMoving()) return;
        var scene = SceneManager.GetActiveScene();
        if (!Application.CanStreamedLevelBeLoaded(scene.path) || !PhaseProgress.SelectPhase(FaseAtual)) return;
        changingPhase = SceneLoading.Load(scene.path);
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
        changingPhase = SceneLoading.Load(mainMenuSceneName);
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
        changingPhase = SceneLoading.Load("SelecionarFases");
    }

    void UpdateDeliveriesText()
    {
        string cargo = "Carga: " + pendingOrders;
        if (deliveriesText != null)
        {
            deliveriesText.text = "Entregas: " + completedDeliveries + (IsFreePlay?"":"/"+GetDeliveriesToFinish());
            if (pendingOrdersText == null) deliveriesText.text += "\n" + cargo;
        }
        if (pendingOrdersText != null) pendingOrdersText.text = cargo;
        if (phaseText != null) phaseText.text = TrainingSession.Active ? "PRIMEIRO DIA • TREINO" : IsFreePlay?"MODO LIVRE":"FASE " + FaseAtual + " / " + TotalPhases;
    }

    public bool IsDeliveryCompleted() { return deliveryCompleted; }
    public bool IsTimeExpired() { return timeExpired; }
    public bool IsPhaseCompleted() { return !TrainingSession.Active && !IsFreePlay && completedDeliveries >= GetDeliveriesToFinish() && !(gridManager!=null&&gridManager.LogisticsPlan!=null&&gridManager.LogisticsPlan.NeedsReturn); }
    public void CompletePhaseAfterOperation()
    {
        if(!IsPhaseCompleted())return;
        PhaseProgress.CompletePhase(FaseAtual);ShowPhaseResult();
    }
    public bool IsGameFinished() { return FaseAtual == TotalPhases && IsPhaseCompleted(); }
    public float GetCurrentDeliveryTime() { return currentDeliveryTime; }
    public int GetCompletedDeliveries() { return completedDeliveries; }
    public int GetDeliveriesToFinish() { return TrainingSession.Active ? 2 : IsFreePlay?(FreePlay!=null?FreePlay.NextTarget:3):CurrentSettings().goal; }
    public int GetPendingOrderCount() { return pendingOrders; }
    public int GetTotalCompletedDeliveries() { return totalCompletedDeliveries; }
}
