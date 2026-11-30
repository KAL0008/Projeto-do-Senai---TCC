using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class FuelManager : MonoBehaviour
{
    [Header("Managers")]
    public VehicleManager vehicleManager;
    public MoneyManager moneyManager;
    public CostManager costManager;
    public GridManager gridManager;
    public DeliveryManager deliveryManager;

    [Header("Interface")]
    public TMP_Text fuelText;

    [Header("Barra no centro")]
    public GameObject centerFuelPanel;
    public Button centerRefuelButton;
    public Image centerFuelFill;
    public TMP_Text centerFuelPercentageText;
    public TMP_Text centerFuelStatusText;

    [Header("Consumo percentual por celula")]
    [Min(0.01f)] public float vanConsumption = 1f;
    [Min(0.01f)] public float electricConsumption = 0.75f;

    [Header("Preco para completar de 0 a 100 por cento")]
    [Min(0f)] public float vanFullRefillPrice = 60f;
    [Min(0f)] public float electricFullRefillPrice = 30f;

    private float vanFuel = 100f;
    private float electricCharge = 100f;
    private float lastRefillAt = float.NegativeInfinity;
    private VehicleManager.VehicleType lastRefillVehicle;
    private string lastRefillSummary = "";
    public event Action FuelChanged;

    void OnEnable() { if (centerRefuelButton != null) centerRefuelButton.onClick.AddListener(Refuel); }
    void OnDisable() { if (centerRefuelButton != null) centerRefuelButton.onClick.RemoveListener(Refuel); }

    void Awake()
    {
        if (vehicleManager == null) vehicleManager = FindAnyObjectByType<VehicleManager>();
        if (moneyManager == null) moneyManager = FindAnyObjectByType<MoneyManager>();
        if (costManager == null) costManager = FindAnyObjectByType<CostManager>();
        if (gridManager == null) gridManager = FindAnyObjectByType<GridManager>();
        if (deliveryManager == null) deliveryManager = FindAnyObjectByType<DeliveryManager>();
    }

    void Start()
    {
        RefreshInterface();
    }

    void LateUpdate() { RefreshInterface(); }

    public bool ConsumesFuel(VehicleManager.VehicleType type)
    {
        return type != VehicleManager.VehicleType.Bicycle;
    }

    public float GetPercentage(VehicleManager.VehicleType type)
    {
        return type == VehicleManager.VehicleType.Van ? vanFuel
            : type == VehicleManager.VehicleType.ElectricVan ? electricCharge : 100f;
    }

    public float GetConsumption(VehicleManager.VehicleType type)
    {
        return type == VehicleManager.VehicleType.Van ? Mathf.Max(.01f, vanConsumption)
            : type == VehicleManager.VehicleType.ElectricVan ? Mathf.Max(.01f, electricConsumption) : 0f;
    }

    public bool CanTravel(int cells)
    {
        if (vehicleManager == null) return false;
        var type = vehicleManager.currentVehicle;
        return GetPercentage(type) + .0001f >= Mathf.Max(0, cells) * GetConsumption(type);
    }

    public bool ConsumeCell()
    {
        if (!CanTravel(1)) return false;
        var type = vehicleManager.currentVehicle;
        if (!ConsumesFuel(type)) return true;
        float remaining = Mathf.Max(0f, GetPercentage(type) - GetConsumption(type));
        if (type == VehicleManager.VehicleType.Van) vanFuel = remaining;
        else electricCharge = remaining;
        FuelChanged?.Invoke();
        RefreshInterface();
        return true;
    }

    public Color GetLevelColor(VehicleManager.VehicleType type)
    {
        float amount = GetPercentage(type);
        return amount <= 20f ? new Color32(255, 92, 92, 255)
            : amount <= 40f ? new Color32(255, 213, 79, 255)
            : new Color32(178, 217, 37, 255);
    }

    public string GetLabel(VehicleManager.VehicleType type)
    {
        return type == VehicleManager.VehicleType.ElectricVan ? "Bateria" : "Combustível";
    }

    public string GetDisplayText(VehicleManager.VehicleType type)
    {
        if (!ConsumesFuel(type)) return "";
        return GetLabel(type) + ": " + GetPercentage(type).ToString("0.#") + "%";
    }

    public float GetRefillCost()
    {
        if (vehicleManager == null) return 0f;
        var type = vehicleManager.currentVehicle;
        if (!ConsumesFuel(type)) return 0f;
        float price = type == VehicleManager.VehicleType.Van ? vanFullRefillPrice : electricFullRefillPrice;
        return Mathf.Ceil(Mathf.Max(0f, price) * (100f - GetPercentage(type))) / 100f;
    }

    bool CanUseService()
    {
        return gridManager != null && !gridManager.IsMoving()
            && deliveryManager != null && deliveryManager.HasPhaseStarted()
            && !deliveryManager.IsPhaseCompleted()
            && (gridManager.IsAtFuelStation() || gridManager.IsAtDistributionCenter());
    }

    public bool ShouldShowRefuelShortcut()
    {
        if (vehicleManager == null || !CanUseService()) return false;
        VehicleManager.VehicleType type = vehicleManager.currentVehicle;
        if (!ConsumesFuel(type) || GetPercentage(type) >= 100f) return false;
        if (gridManager.IsAtDistributionCenter() && !vehicleManager.IsViewingCurrentVehicle())
            return false;
        return true;
    }

    public bool CanRefuelNow()
    {
        return ShouldShowRefuelShortcut() && moneyManager != null
            && moneyManager.HasEnoughMoney(GetRefillCost());
    }

    public string GetRefuelShortcutText()
    {
        if (!ShouldShowRefuelShortcut()) return "";
        string action = vehicleManager.currentVehicle == VehicleManager.VehicleType.ElectricVan
            ? "F — Recarregar" : "F — Abastecer";
        string cost = " · R$ " + GetRefillCost().ToString("0.00");
        if (moneyManager == null || !moneyManager.HasEnoughMoney(GetRefillCost()))
            cost += " · Saldo insuficiente";
        return action + cost;
    }

    public void Refuel()
    {
        if (!CanRefuelNow()) return;
        var type = vehicleManager.currentVehicle;
        float before = GetPercentage(type);
        float cost = GetRefillCost();
        if (!moneyManager.SpendMoney(cost)) return;
        if (type == VehicleManager.VehicleType.Van) vanFuel = 100f;
        else electricCharge = 100f;
        if (costManager != null) costManager.AddFuelCost(cost);
        GameAudio.Play(GameSound.Service);
        FuelChanged?.Invoke();
        gridManager.RefreshSelectedRoute();
        bool electric = type == VehicleManager.VehicleType.ElectricVan;
        string title = electric ? "Recarga concluída" : "Abastecimento concluído";
        lastRefillAt = Time.unscaledTime;
        lastRefillVehicle = type;
        lastRefillSummary = title + " • Pago: R$ "
            + cost.ToString("N2", System.Globalization.CultureInfo.GetCultureInfo("pt-BR"));
        if (deliveryManager != null)
            deliveryManager.ShowServiceNotice(title, GetLabel(type) + ": 100% (antes " + before.ToString("0.#") + "%)", cost);
        RefreshInterface();
    }

    // Apenas o atendimento de emergência já confirmado e pago pode usar esta reposição.
    public void RestoreAfterRecovery()
    {
        if (gridManager == null || !gridManager.RecoveryActive || vehicleManager == null) return;
        var type = vehicleManager.currentVehicle;
        if (type == VehicleManager.VehicleType.Van) vanFuel = 100f;
        else if (type == VehicleManager.VehicleType.ElectricVan) electricCharge = 100f;
        FuelChanged?.Invoke();
        RefreshInterface();
    }

    void RefreshInterface()
    {
        bool usesFuel = vehicleManager != null && ConsumesFuel(vehicleManager.currentVehicle);
        if (fuelText != null)
        {
            // Desativa apenas o componente TMP, sem desativar o painel que o contem.
            fuelText.enabled = usesFuel;
            if (usesFuel)
            {
                string text = GetDisplayText(vehicleManager.currentVehicle);
                if (fuelText.text != text) fuelText.text = text;
                fuelText.color = GetLevelColor(vehicleManager.currentVehicle);
            }
        }
        bool centerVisible = usesFuel && CanUseService()
            && gridManager.IsAtDistributionCenter()
            && vehicleManager.IsViewingCurrentVehicle();
        RefreshCenterBar(centerVisible);
    }

    void RefreshCenterBar(bool canRefuelHere)
    {
        VehicleManager.VehicleType preview = VehicleManager.VehicleType.Bicycle;
        bool show = vehicleManager != null && gridManager != null
            && gridManager.IsAtDistributionCenter()
            && vehicleManager.TryGetPreviewVehicle(out preview)
            && vehicleManager.IsVehicleUnlocked(preview)
            && ConsumesFuel(preview);
        if (centerFuelPanel != null && centerFuelPanel.activeSelf != show)
            centerFuelPanel.SetActive(show);
        if (centerRefuelButton != null)
        {
            bool showAction = show && canRefuelHere && ShouldShowRefuelShortcut();
            bool completed = show && canRefuelHere && preview == lastRefillVehicle
                && GetPercentage(preview) >= 100f && Time.unscaledTime - lastRefillAt < 4f;
            centerRefuelButton.gameObject.SetActive(showAction || completed);
            centerRefuelButton.interactable = showAction && CanRefuelNow();
            if (showAction || completed)
            {
                var label = centerRefuelButton.GetComponentInChildren<TMP_Text>(true);
                if (label != null)
                {
                    label.text = completed ? lastRefillSummary : GetRefuelShortcutText();
                    label.color = completed ? UrbanButtonStyle.Muted : new Color32(30, 21, 49, 255);
                    var style = centerRefuelButton.GetComponent<UrbanButtonStyle>();
                    if (style != null) style.SetLabelColor(label.color);
                }
                if (centerRefuelButton.targetGraphic != null)
                    centerRefuelButton.targetGraphic.color = completed ? UrbanButtonStyle.Surface : new Color32(178, 217, 37, 255);
            }
        }
        if (!show) return;

        Color tint = GetLevelColor(preview);
        if (centerFuelFill != null)
        {
            // A largura muda dentro do fundo fixo, sem depender de sprite Filled.
            RectTransform fill = centerFuelFill.rectTransform;
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = new Vector2(Mathf.Clamp01(GetPercentage(preview) / 100f), 1f);
            fill.offsetMin = Vector2.zero;
            fill.offsetMax = Vector2.zero;
            centerFuelFill.type = Image.Type.Simple;
            centerFuelFill.color = tint;
            centerFuelFill.raycastTarget = false;
        }
        if (centerFuelPercentageText != null)
        {
            centerFuelPercentageText.text = GetDisplayText(preview);
            centerFuelPercentageText.color = tint;
            centerFuelPercentageText.raycastTarget = false;
        }
        if (centerFuelStatusText != null)
        {
            centerFuelStatusText.raycastTarget = false;
            float previewFuel = GetPercentage(preview);
            bool previewFull = previewFuel >= 100f;
            float previewPrice = preview == VehicleManager.VehicleType.Van
                ? vanFullRefillPrice : electricFullRefillPrice;
            float previewCost = Mathf.Ceil(Mathf.Max(0f, previewPrice)
                * (100f - previewFuel)) / 100f;
            bool previewAffordable = moneyManager != null
                && moneyManager.HasEnoughMoney(previewCost);
            centerFuelStatusText.text = !canRefuelHere ? ""
                : previewFull
                    ? (preview == VehicleManager.VehicleType.ElectricVan ? "Bateria cheia" : "Tanque cheio")
                    : !previewAffordable ? "Saldo insuficiente" : "";
        }
    }

}
