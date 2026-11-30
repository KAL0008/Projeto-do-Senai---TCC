using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[DisallowMultipleComponent]
public class VehicleRecoveryManager : MonoBehaviour
{
    public enum RecoveryState { Idle, AwaitingConfirmation, Rescuing, Completed }
    public GridManager gridManager;
    public DeliveryManager deliveryManager;
    public VehicleManager vehicleManager;
    public FuelManager fuelManager;
    public MaintenanceManager maintenanceManager;
    public MoneyManager moneyManager;
    public CostManager costManager;
    public GameObject recoveryPanel;
    public TMP_Text titleText;
    public TMP_Text descriptionText;
    public TMP_Text actionText;
    public Button actionButton;
    public VehicleRecoveryVisuals visuals;
    [Min(0f)] public float towPrice = 30f;
    [Min(1f)] public float recoverySeconds = 12f;
    [Min(1f)] public float localServiceSeconds = 4f;

    public RecoveryState State { get; private set; }
    public bool IsBlocking => State != RecoveryState.Idle;
    public float QuotedCost { get; private set; }
    public float SecondsRemaining { get; private set; }
    private bool workshop, localService;
    private float transportCost, fuelCost, maintenanceCost;
    private float renderedBalance = float.NaN;
    private int renderedSeconds = -1;
    private float totalRecoverySeconds;
    private bool requestedAssistance;
    private Button cancelAssistanceButton;
    private Vector2 originalActionMin, originalActionMax;

    void Awake()
    {
        if (recoveryPanel != null) recoveryPanel.SetActive(false);
        if (actionButton != null)
        {
            var rect = (RectTransform)actionButton.transform;
            originalActionMin = rect.anchorMin; originalActionMax = rect.anchorMax;
            float middle = (originalActionMin.x + originalActionMax.x) * .5f;
            cancelAssistanceButton = GameOptions.MakeButton(rect.parent, "Voltar", middle + .015f,
                originalActionMin.y, originalActionMax.x, originalActionMax.y, CancelRequestedAssistance);
            cancelAssistanceButton.gameObject.SetActive(false);
        }
    }
    void OnEnable() { if (actionButton != null) actionButton.onClick.AddListener(HandleAction); }
    void OnDisable()
    {
        if (actionButton != null) actionButton.onClick.RemoveListener(HandleAction);
        // Se o componente for desligado após a cobrança, conclui o serviço já contratado.
        if (State == RecoveryState.Rescuing && gridManager != null) CompleteRecovery();
        ResetPanel();
    }

    void Update()
    {
        if (deliveryManager == null || gridManager == null) return;
        if (!deliveryManager.HasPhaseStarted() || deliveryManager.IsPhaseCompleted() || !gridManager.HasMap)
        {
            if (IsBlocking) ResetPanel();
            return;
        }
        if (State == RecoveryState.Idle) TryOpenRecovery();
        else if (State == RecoveryState.AwaitingConfirmation)
        {
            if (!NeedsService()) ResetPanel();
            else if (renderedBalance != moneyManager.GetCurrentMoney()) RenderQuote();
        }
        else if (State == RecoveryState.Rescuing)
        {
            SecondsRemaining = Mathf.Max(0f, SecondsRemaining - Time.deltaTime);
            if (visuals != null) visuals.RenderProgress(1f - SecondsRemaining / totalRecoverySeconds);
            int seconds = Mathf.CeilToInt(SecondsRemaining);
            if (seconds != renderedSeconds)
            {
                renderedSeconds = seconds;
                descriptionText.text = (localService ? "Atendimento no local" : "Transporte para " + Destination)
                    + "\n\n<b>" + seconds + " segundos restantes</b>"
                    + "\n\nA carga está preservada. O prazo continua contando."
                    + "\n\nInclui reposição de energia e manutenção do veículo.";
            }
            if (SecondsRemaining <= 0f) CompleteRecovery();
        }
    }

    string Destination => workshop ? "a Oficina" : "o Posto";

    public bool TryOpenRecovery()
    {
        return OpenRecovery(false, false);
    }

    public bool TryOpenRouteAssistance()
    {
        if (gridManager == null || !gridManager.CanRequestRouteAssistance) return false;
        return OpenRecovery(true, gridManager.SelectedRouteNeedsMaintenance);
    }

    bool NeedsService()
    {
        return gridManager.IsVehicleDisabled || requestedAssistance && (workshop
            ? maintenanceManager.GetCurrentCondition() < 100
            : fuelManager.GetPercentage(vehicleManager.currentVehicle) < 100f);
    }

    bool OpenRecovery(bool requested, bool needsMaintenance)
    {
        if (State != RecoveryState.Idle || gridManager == null || deliveryManager == null
            || vehicleManager == null || fuelManager == null || maintenanceManager == null
            || moneyManager == null || costManager == null || recoveryPanel == null || actionButton == null
            || titleText == null || descriptionText == null || actionText == null
            || !deliveryManager.HasPhaseStarted() || deliveryManager.IsPhaseCompleted()
            || Time.timeScale <= 0f || gridManager.IsMoving() || (!gridManager.IsVehicleDisabled && !requested)
            || (deliveryManager.instructionsPanel != null && deliveryManager.instructionsPanel.activeInHierarchy)) return false;

        workshop = maintenanceManager.GetCurrentCondition() <= 0 || requested && needsMaintenance;
        if (!gridManager.HasRecoveryDestination(workshop)) return false;
        localService = workshop ? gridManager.IsAtWorkshop()
            : gridManager.IsAtFuelStation() || gridManager.IsAtDistributionCenter();
        transportCost = localService ? 0f : Mathf.Max(0f, towPrice);
        fuelCost = fuelManager.GetRefillCost();
        maintenanceCost = maintenanceManager.GetCurrentMaintenanceCost();
        QuotedCost = transportCost + fuelCost + maintenanceCost;
        if (!gridManager.TryLockForRecovery(requested)) return false;
        requestedAssistance = requested;
        ConfigureCancel(requested);
        if (deliveryManager.centerPanel != null) deliveryManager.centerPanel.SetActive(false);
        State = RecoveryState.AwaitingConfirmation;
        recoveryPanel.SetActive(true);
        recoveryPanel.transform.SetAsLastSibling();
        RenderQuote();
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(actionButton.gameObject);
        return true;
    }

    void RenderQuote()
    {
        renderedBalance = moneyManager.GetCurrentMoney();
        bool fuelMissing = !fuelManager.CanTravel(1);
        string reason = requestedAssistance ? "Reserva insuficiente para a rota selecionada."
            : workshop && fuelMissing ? "Energia insuficiente e desgaste em 100%."
            : workshop ? "O desgaste chegou a 100%." : "Energia insuficiente para seguir viagem.";
        titleText.text = requestedAssistance ? "Assistência de rota" : "Veículo imobilizado";
        titleText.color = requestedAssistance ? new Color32(255, 209, 122, 255) : new Color32(255, 133, 133, 255);
        descriptionText.text = reason + "\n"
            + (localService ? "Você já está em um ponto de atendimento. Sem taxa de reboque." : "Destino: " + Destination + ".")
            + "\n\nReboque: R$ " + transportCost.ToString("0.00")
            + "  •  Energia: R$ " + fuelCost.ToString("0.00")
            + "\nManutenção: R$ " + maintenanceCost.ToString("0.00")
            + "  •  <b>Total: R$ " + QuotedCost.ToString("0.00") + "</b>"
            + "\n\nVeículo pronto para rodar em " + (localService ? localServiceSeconds : recoverySeconds).ToString("0") + "s."
            + "\nA carga será preservada. O prazo continua contando."
            + "\n\n" + RecoveryPayment.Describe(QuotedCost, renderedBalance);
        actionText.text = localService ? "Confirmar atendimento" : "Confirmar reboque";
        actionButton.interactable = true;
    }

    void ConfigureCancel(bool visible)
    {
        if (cancelAssistanceButton == null) return;
        cancelAssistanceButton.gameObject.SetActive(visible);
        var rect = (RectTransform)actionButton.transform;
        rect.anchorMin = originalActionMin;
        rect.anchorMax = visible ? new Vector2((originalActionMin.x + originalActionMax.x) * .5f - .015f, originalActionMax.y) : originalActionMax;
    }

    public void CancelRequestedAssistance()
    {
        if (requestedAssistance && State == RecoveryState.AwaitingConfirmation) ResetPanel();
    }

    void HandleAction()
    {
        if (State == RecoveryState.AwaitingConfirmation) ConfirmRecovery();
        else if (State == RecoveryState.Completed) CloseResult();
    }

    public void ConfirmRecovery()
    {
        if (State != RecoveryState.AwaitingConfirmation || !gridManager.RecoveryActive || Time.timeScale <= 0f) return;
        if (!NeedsService()) { ResetPanel(); return; }
        ConfigureCancel(false);
        State = RecoveryState.Rescuing; // Bloqueia clique duplo antes de cobrar.
        GameAudio.Play(GameSound.Rescue);
        moneyManager.PayRecovery(QuotedCost);
        costManager.AddRecoveryCost(QuotedCost);
        deliveryManager.BeginDeliveryRoute();
        SecondsRemaining = Mathf.Max(1f, localService ? localServiceSeconds : recoverySeconds);
        totalRecoverySeconds = SecondsRemaining;
        renderedSeconds = -1;
        titleText.text = localService ? "Atendimento em andamento" : "Reboque a caminho";
        titleText.color = UrbanLinkPalette.SoftWhite;
        actionText.text = "Aguarde o atendimento…";
        actionButton.interactable = false;
        if (visuals != null && visuals.Begin(gridManager, workshop, localService)) recoveryPanel.SetActive(false);
    }

    void CompleteRecovery()
    {
        if (State != RecoveryState.Rescuing) return;
        bool arrived = localService || gridManager.MoveToRecoveryService(workshop);
        if (!arrived)
        {
            Debug.LogWarning("Destino do resgate indisponível; atendimento de emergência concluído no local.");
        }
        fuelManager.RestoreAfterRecovery();
        maintenanceManager.RestoreAfterRecovery();
        if (visuals != null) visuals.End();
        recoveryPanel.SetActive(true);
        recoveryPanel.transform.SetAsLastSibling();
        SecondsRemaining = 0f;
        State = RecoveryState.Completed;
        GameAudio.Play(GameSound.Service);
        titleText.text = "Veículo recuperado";
        titleText.color = UrbanLinkPalette.Lime;
        descriptionText.text = (localService || !arrived ? "Atendimento concluído no local." : "Você chegou " + (workshop ? "à Oficina." : "ao Posto."))
            + "\n\n<b>Manutenção concluída."
            + (fuelManager.ConsumesFuel(vehicleManager.currentVehicle) ? "\nEnergia reposta em 100%." : "") + "</b>"
            + "\n\nA carga e os destinos foram preservados."
            + "\nSelecione uma nova rota para continuar."
            + "\n\nSaldo atual: <b>R$ " + moneyManager.GetCurrentMoney().ToString("N2", System.Globalization.CultureInfo.GetCultureInfo("pt-BR")) + "</b>."
            + (moneyManager.GetCurrentMoney() < 0f ? "\nSeu saldo ficou negativo. Continue as entregas para recuperá-lo." : "");
        actionText.text = "Voltar ao mapa";
        actionButton.interactable = true;
    }

    public void CloseResult() { if (State == RecoveryState.Completed) ResetPanel(); }

    void ResetPanel()
    {
        ConfigureCancel(false);
        requestedAssistance = false;
        if (visuals != null) visuals.End();
        if (recoveryPanel != null) recoveryPanel.SetActive(false);
        if (State != RecoveryState.Idle && gridManager != null) gridManager.ReleaseRecovery();
        State = RecoveryState.Idle;
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
    }
}
