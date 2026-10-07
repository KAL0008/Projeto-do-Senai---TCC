using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class MaintenanceManager : MonoBehaviour
{
    [Header("Interface")]
    public TMP_Text conditionText;
    public Button maintenanceButton;
    public TMP_Text maintenanceButtonText;

    [Header("Managers")]
    public VehicleManager vehicleManager;
    public MoneyManager moneyManager;
    public CostManager costManager;

    [Header("Desgaste por célula")]
    public int bicycleWearPerCell = 1;
    public int vanWearPerCell = 2;
    public int electricVanWearPerCell = 1;

    [Header("Custo máximo da manutenção")]
    public float bicycleMaintenanceCost = 50f;
    public float vanMaintenanceCost = 120f;
    public float electricVanMaintenanceCost = 100f;

    private int bicycleCondition = 100;
    private int vanCondition = 100;
    private int electricVanCondition = 100;
    private bool isAtWorkshop;

    public event Action ConditionChanged;

    void Start()
    {
        if (maintenanceButton != null)
        {
            maintenanceButton.onClick.AddListener(PerformMaintenance);
            maintenanceButton.gameObject.SetActive(false);
        }
        UpdateInterface();
    }

    void OnDestroy()
    {
        if (maintenanceButton != null)
            maintenanceButton.onClick.RemoveListener(PerformMaintenance);
    }

    public void AddWear()
    {
        if (vehicleManager == null) return;
        int wear = GetWearPerCell();
        SetCondition(vehicleManager.currentVehicle, GetCurrentCondition() - wear);
        UpdateInterface();
        ConditionChanged?.Invoke();
        Debug.Log("Desgaste aplicado: -" + wear + "% | Condição atual: " + GetCurrentCondition() + "%");
    }

    private void SetCondition(VehicleManager.VehicleType type, int condition)
    {
        condition = Mathf.Clamp(condition, 0, 100);
        switch (type)
        {
            case VehicleManager.VehicleType.Bicycle: bicycleCondition = condition; break;
            case VehicleManager.VehicleType.Van: vanCondition = condition; break;
            case VehicleManager.VehicleType.ElectricVan: electricVanCondition = condition; break;
        }
    }

    public int GetCondition(VehicleManager.VehicleType type)
    {
        switch (type)
        {
            case VehicleManager.VehicleType.Bicycle: return bicycleCondition;
            case VehicleManager.VehicleType.Van: return vanCondition;
            case VehicleManager.VehicleType.ElectricVan: return electricVanCondition;
            default: return 0;
        }
    }

    public int GetWearPercentage(VehicleManager.VehicleType type)
    {
        return 100 - GetCondition(type);
    }

    public int GetCurrentCondition()
    {
        return vehicleManager != null ? GetCondition(vehicleManager.currentVehicle) : 0;
    }

    public int GetWearPerCell()
    {
        if (vehicleManager == null) return 0;
        switch (vehicleManager.currentVehicle)
        {
            case VehicleManager.VehicleType.Bicycle: return bicycleWearPerCell;
            case VehicleManager.VehicleType.Van: return vanWearPerCell;
            case VehicleManager.VehicleType.ElectricVan: return electricVanWearPerCell;
            default: return 0;
        }
    }

    public int CalculateRouteWear(int numberOfCells)
    {
        return numberOfCells * GetWearPerCell();
    }

    public bool CanCompleteRoute(int numberOfCells)
    {
        return CalculateRouteWear(numberOfCells) <= GetCurrentCondition();
    }

    public float GetMaximumMaintenanceCost()
    {
        if (vehicleManager == null) return 0f;
        switch (vehicleManager.currentVehicle)
        {
            case VehicleManager.VehicleType.Bicycle: return bicycleMaintenanceCost;
            case VehicleManager.VehicleType.Van: return vanMaintenanceCost;
            case VehicleManager.VehicleType.ElectricVan: return electricVanMaintenanceCost;
            default: return 0f;
        }
    }

    public float GetCurrentMaintenanceCost()
    {
        int condition = GetCurrentCondition();
        if (condition >= 100) return 0f;
        return Mathf.Ceil(GetMaximumMaintenanceCost() * (100f - condition) / 100f);
    }

    public void SetAtWorkshop(bool value)
    {
        isAtWorkshop = value;
        UpdateInterface();
    }

    public bool IsAtWorkshop() { return isAtWorkshop; }

    public void PerformMaintenance()
    {
        if (!isAtWorkshop || vehicleManager == null || moneyManager == null) return;
        if (GetCurrentCondition() >= 100) return;
        float cost = GetCurrentMaintenanceCost();
        if (!moneyManager.SpendMoney(cost))
        {
            Debug.Log("Saldo insuficiente para manutenção.");
            UpdateInterface();
            return;
        }
        if (costManager != null) costManager.AddMaintenanceCost(cost);
        SetCondition(vehicleManager.currentVehicle, 100);
        UpdateInterface();
        ConditionChanged?.Invoke();
        Debug.Log("MANUTENÇÃO REALIZADA! " + vehicleManager.GetVehicleName()
            + " restaurado para 100% | Custo: R$ " + cost.ToString("0.00"));
    }

    public void VehicleChanged() { UpdateInterface(); }
    public void MoneyChanged() { UpdateInterface(); }

    void UpdateInterface()
    {
        int condition = GetCurrentCondition();
        float cost = GetCurrentMaintenanceCost();
        bool hasEnoughMoney = moneyManager != null && moneyManager.HasEnoughMoney(cost);
        UpdateWearText(condition);
        if (maintenanceButtonText != null)
        {
            maintenanceButtonText.text = "MANUTENÇÃO\nR$ " + cost.ToString("0");
            if (isAtWorkshop && condition < 100 && !hasEnoughMoney)
                maintenanceButtonText.text += "\nSALDO INSUFICIENTE";
        }
        if (maintenanceButton != null)
        {
            maintenanceButton.gameObject.SetActive(isAtWorkshop);
            maintenanceButton.interactable = isAtWorkshop && condition < 100 && hasEnoughMoney;
        }
    }

    void UpdateWearText(int condition)
    {
        if (conditionText == null) return;
        int wear = 100 - Mathf.Clamp(condition, 0, 100);
        conditionText.text = "Desgaste: " + wear + "%";
        if (wear >= 100)
            conditionText.text += "\nVEÍCULO INDISPONÍVEL";

        conditionText.color = wear < 30 ? new Color32(178, 217, 37, 255)
            : wear < 60 ? new Color32(255, 213, 79, 255)
            : wear < 80 ? new Color32(255, 159, 67, 255)
            : new Color32(255, 92, 92, 255);
    }
}
