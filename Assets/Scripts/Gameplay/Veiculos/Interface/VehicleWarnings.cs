using TMPro;
using UnityEngine;

[DisallowMultipleComponent]
public class VehicleWarnings : MonoBehaviour
{
    public DeliveryManager deliveryManager;
    public VehicleManager vehicleManager;
    public FuelManager fuelManager;
    public MaintenanceManager maintenanceManager;
    public MoneyManager moneyManager;
    public GameObject warningPanel;
    public TMP_Text warningText;
    public UnityEngine.UI.Image warningIcon;
    public GameObject trafficSummary;
    public GameObject prototypeLabel;

    private VehicleManager.VehicleType previousVehicle;
    private float previousFuel = float.NaN;
    private int previousWear = -1;
    private float previousBalance = -1f;
    private string message = "";
    private bool showing;
    private bool balanceNoticePending;
    private float balanceNoticeRemaining;
    private bool balanceWasNegative;
    private int announcedFuel, announcedWear;
    private VehicleManager.VehicleType announcedVehicle;

    void Start()
    {
        if(warningPanel==null)return;
        var canvas=warningPanel.GetComponentInParent<Canvas>();
        if(canvas==null)return;
        var rect=(RectTransform)warningPanel.transform;
        rect.SetParent(canvas.rootCanvas.transform,false);
        rect.anchorMin=new Vector2(.29f,.81f);rect.anchorMax=new Vector2(.71f,.90f);
        rect.offsetMin=rect.offsetMax=Vector2.zero;
    }

    void LateUpdate()
    {
        if (deliveryManager == null || vehicleManager == null || warningPanel == null || warningText == null)
        {
            SetVisible(false);
            return;
        }

        warningText.raycastTarget = false;
        warningText.enableAutoSizing = true;
        warningText.fontSizeMin = 16;
        warningText.fontSizeMax = 20;
        warningText.alignment=TextAlignmentOptions.MidlineLeft;
        var textRect=warningText.rectTransform;
        textRect.anchorMin=new Vector2(.13f,.12f);textRect.anchorMax=new Vector2(.96f,.88f);
        textRect.offsetMin=textRect.offsetMax=Vector2.zero;
        var type = vehicleManager.currentVehicle;
        float fuel = fuelManager != null ? fuelManager.GetPercentage(type) : 100f;
        int wear = maintenanceManager != null ? maintenanceManager.GetWearPercentage(type) : 0;
        float balance = moneyManager != null ? moneyManager.GetCurrentMoney() : 0f;
        bool negative = balance < 0f;
        if (negative && !balanceWasNegative) balanceNoticePending = true;
        if (!negative) { balanceNoticePending = false; balanceNoticeRemaining = 0f; }
        balanceWasNegative = negative;
        if (type != previousVehicle || fuel != previousFuel || wear != previousWear || balance != previousBalance)
        {
            previousVehicle = type;
            previousFuel = fuel;
            previousWear = wear;
            previousBalance = balance;
            message = VehicleWarningMessages.Build(fuelManager != null && fuelManager.ConsumesFuel(type),
                type == VehicleManager.VehicleType.ElectricVan, fuel, wear);
        }

        bool playing = deliveryManager.HasPhaseStarted() && !deliveryManager.IsPhaseCompleted() && !TrainingSession.Active;
        bool instructions = deliveryManager.instructionsPanel != null && deliveryManager.instructionsPanel.activeInHierarchy;
        bool center = deliveryManager.centerPanel != null && deliveryManager.centerPanel.activeInHierarchy;
        bool recovery = deliveryManager.gridManager != null && deliveryManager.gridManager.RecoveryActive;
        bool available = playing && !GameOptions.BlocksInput && !instructions && !center && !recovery && !deliveryManager.IsPenaltyNotice
            && !GameplayPause.BlocksInput;
        if (balanceNoticePending && available && message.Length == 0 && !deliveryManager.IsDeliveryNotice)
        {
            balanceNoticePending = false;
            balanceNoticeRemaining = 4f;
        }
        bool showBalance = available && message.Length == 0 && balanceNoticeRemaining > 0f
            && !deliveryManager.IsDeliveryNotice;
        if (showBalance) balanceNoticeRemaining -= Time.unscaledDeltaTime;
        if (!playing && deliveryManager.IsPhaseCompleted()) balanceNoticeRemaining = 0f;
        warningText.text = showBalance
            ? "<color=#FFD17A><b>Saldo negativo · " + CenterDashboardView.Currency(balance)
                + "</b></color>\nContinue as entregas para recuperar o saldo."
            : message;
        SetVisible(available && (message.Length > 0 || showBalance));
        int fuelSeverity = fuelManager != null && fuelManager.ConsumesFuel(type) ? VehicleWarningMessages.FuelSeverity(fuel) : 0;
        int wearSeverity = VehicleWarningMessages.WearSeverity(wear);
        if (warningIcon != null && UrbanVisualTheme.Current != null)
        {
            var theme = UrbanVisualTheme.Current;
            warningIcon.sprite = fuelSeverity > 0 && wearSeverity == 0
                ? (type == VehicleManager.VehicleType.ElectricVan ? theme.batteryIcon : theme.fuelIcon)
                : wearSeverity > 0 && fuelSeverity == 0 ? theme.maintenanceIcon : theme.warningIcon;
            if(fuelSeverity==0&&wearSeverity==0)
            {
                warningIcon.sprite=CenterIcon.GetColoredArtwork(showBalance ? CenterIcon.Kind.Wallet : CenterIcon.Kind.Warning)
                    ?? theme.warningIcon;
                warningIcon.material=null;
                warningIcon.color=Color.white;
            }
            else {warningIcon.material=null;warningIcon.color=Color.white;}
            warningIcon.preserveAspect=true;warningIcon.raycastTarget=false;
            var iconRect=warningIcon.rectTransform;iconRect.anchorMin=new Vector2(.035f,.22f);iconRect.anchorMax=new Vector2(.105f,.78f);
            iconRect.offsetMin=iconRect.offsetMax=Vector2.zero;
            warningIcon.enabled = warningIcon.sprite != null;
        }
        if (announcedVehicle != type) { announcedFuel = announcedWear = 0; announcedVehicle = type; }
        // Ao sair da faixa de risco, rearma; não repete a cada célula.
        announcedFuel = Mathf.Min(announcedFuel, fuelSeverity);
        announcedWear = Mathf.Min(announcedWear, wearSeverity);
        if (showing && (fuelSeverity > announcedFuel || wearSeverity > announcedWear))
        {
            GameAudio.Play(Mathf.Max(fuelSeverity, wearSeverity) == 2 ? GameSound.Critical : GameSound.Warning);
            announcedFuel = fuelSeverity; announcedWear = wearSeverity;
        }
    }

    void SetVisible(bool visible)
    {
        if (warningPanel != null && warningPanel.activeSelf != visible) warningPanel.SetActive(visible);
        // Os alertas usam somente o espaço secundário abaixo do botão de trânsito.
        if (visible == showing) return;
        showing = visible;
        if (trafficSummary != null) trafficSummary.SetActive(false);
        if (prototypeLabel != null) prototypeLabel.SetActive(false);
    }

    void OnDisable() { SetVisible(false); }
}
