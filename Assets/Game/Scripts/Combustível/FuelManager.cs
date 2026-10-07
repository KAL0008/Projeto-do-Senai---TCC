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
    public Button refuelButton;
    public TMP_Text refuelButtonText;
    public Button centerRefuelButton;
    public TMP_Text centerRefuelButtonText;

    [Header("Barra no centro")]
    public GameObject centerFuelPanel;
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
    public event Action FuelChanged;

    void Awake()
    {
        if (vehicleManager == null) vehicleManager = FindFirstObjectByType<VehicleManager>();
        if (moneyManager == null) moneyManager = FindFirstObjectByType<MoneyManager>();
        if (costManager == null) costManager = FindFirstObjectByType<CostManager>();
        if (gridManager == null) gridManager = FindFirstObjectByType<GridManager>();
        if (deliveryManager == null) deliveryManager = FindFirstObjectByType<DeliveryManager>();
    }

    void Start()
    {
        if (refuelButton != null) refuelButton.onClick.AddListener(Refuel);
        if (centerRefuelButton != null && centerRefuelButton != refuelButton)
            centerRefuelButton.onClick.AddListener(Refuel);
        RefreshInterface();
    }

    void LateUpdate() { RefreshInterface(); }

    void OnDestroy()
    {
        if (refuelButton != null) refuelButton.onClick.RemoveListener(Refuel);
        if (centerRefuelButton != null && centerRefuelButton != refuelButton)
            centerRefuelButton.onClick.RemoveListener(Refuel);
    }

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

    public void Refuel()
    {
        if (vehicleManager == null || moneyManager == null || !CanUseService()) return;
        var type = vehicleManager.currentVehicle;
        if (!ConsumesFuel(type) || GetPercentage(type) >= 100f) return;
        float cost = GetRefillCost();
        if (!moneyManager.SpendMoney(cost)) return;
        if (type == VehicleManager.VehicleType.Van) vanFuel = 100f;
        else electricCharge = 100f;
        if (costManager != null) costManager.AddFuelCost(cost);
        FuelChanged?.Invoke();
        gridManager.RefreshSelectedRoute();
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
        bool visible = usesFuel && CanUseService();
        float cost = GetRefillCost();
        bool full = !usesFuel || GetPercentage(vehicleManager.currentVehicle) >= 100f;
        bool affordable = moneyManager != null && moneyManager.HasEnoughMoney(cost);
        string label = "";
        if (usesFuel)
        {
            bool electric = vehicleManager.currentVehicle == VehicleManager.VehicleType.ElectricVan;
            label = full ? (electric ? "BATERIA CHEIA" : "TANQUE CHEIO")
                : (electric ? "RECARREGAR" : "ABASTECER") + "\nR$ " + cost.ToString("0.00")
                    + (affordable ? "" : "\nSALDO INSUFICIENTE");
        }
        // Fora do painel do Centro, o botao pertence somente ao posto.
        bool stationVisible = visible && gridManager.IsAtFuelStation()
            && !gridManager.IsAtDistributionCenter();
        UpdateButton(refuelButton, refuelButtonText, stationVisible, !full && affordable, label);
        bool centerVisible = visible && gridManager.IsAtDistributionCenter()
            && vehicleManager.IsViewingCurrentVehicle();
        if (centerRefuelButton != null && centerRefuelButton != refuelButton)
        {
            string action = usesFuel && vehicleManager.currentVehicle == VehicleManager.VehicleType.ElectricVan
                ? "Recarregar" : "Abastecer";
            UpdateButton(centerRefuelButton, centerRefuelButtonText,
                centerVisible && !full, affordable,
                action + " — R$ " + cost.ToString("0.00"));
        }
        RefreshCenterBar(centerVisible, full, affordable);
    }

    void RefreshCenterBar(bool canRefuelHere, bool full, bool affordable)
    {
        VehicleManager.VehicleType preview = VehicleManager.VehicleType.Bicycle;
        bool show = vehicleManager != null && gridManager != null
            && gridManager.IsAtDistributionCenter()
            && vehicleManager.TryGetPreviewVehicle(out preview)
            && ConsumesFuel(preview);
        if (centerFuelPanel != null && centerFuelPanel.activeSelf != show)
            centerFuelPanel.SetActive(show);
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
            centerFuelStatusText.text = !canRefuelHere ? ""
                : full ? (preview == VehicleManager.VehicleType.ElectricVan ? "Bateria cheia" : "Tanque cheio")
                : !affordable ? "Saldo insuficiente" : "";
        }
    }

    void UpdateButton(Button button, TMP_Text label, bool visible, bool enabled, string text)
    {
        if (button != null)
        {
            if (button.gameObject.activeSelf != visible) button.gameObject.SetActive(visible);
            button.interactable = visible && enabled;
        }
        if (label != null && label.text != text) label.text = text;
    }
}
