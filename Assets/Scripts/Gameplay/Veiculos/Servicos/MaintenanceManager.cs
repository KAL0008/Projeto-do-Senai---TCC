using System;
using UnityEngine;
using TMPro;

public class MaintenanceManager : MonoBehaviour
{
    [Header("Interface")]
    public TMP_Text conditionText;

    [Header("Managers")]
    public VehicleManager vehicleManager;
    public MoneyManager moneyManager;
    public CostManager costManager;
    public GridManager gridManager;

    [Header("Desgaste por célula")]
    public int bicycleWearPerCell = 1;
    public int vanWearPerCell = 2;
    public int electricVanWearPerCell = 1;

    [Header("Custo máximo da manutenção")]
    public float bicycleMaintenanceCost = 35f;
    public float vanMaintenanceCost = 60f;
    public float electricVanMaintenanceCost = 50f;

    private int bicycleCondition = 100;
    private int vanCondition = 100;
    private int electricVanCondition = 100;
    private bool isAtWorkshop;

    public event Action ConditionChanged;
    public static bool WearEnabledForPhase(int phase,bool training=false,bool freePlay=false)=>training||freePlay||phase>=3;
    public bool WearEnabled=>gridManager==null||gridManager.deliveryManager==null||WearEnabledForPhase(gridManager.FaseAtual,TrainingSession.Active,gridManager.deliveryManager.IsFreePlay);

    void Awake()
    {
        if (vehicleManager == null) vehicleManager = FindAnyObjectByType<VehicleManager>();
        if (moneyManager == null) moneyManager = FindAnyObjectByType<MoneyManager>();
        if (costManager == null) costManager = FindAnyObjectByType<CostManager>();
        if (gridManager == null) gridManager = FindAnyObjectByType<GridManager>();
    }

    void Start()
    {
        UpdateInterface();
    }

    public void AddWear()
    {
        if (vehicleManager == null) return;
        int wear = GetWearPerCell();
        if(wear<=0)return;
        SetCondition(vehicleManager.currentVehicle, GetCurrentCondition() - wear);
        UpdateInterface();
        ConditionChanged?.Invoke();
        Debug.Log("Desgaste aplicado: -" + wear + "% | Condição atual: " + GetCurrentCondition() + "%");
    }

    public void AddCollisionWear(int percentage)
    {
        if(vehicleManager==null||percentage<=0)return;
        SetCondition(vehicleManager.currentVehicle,GetCurrentCondition()-percentage);
        UpdateInterface();
        ConditionChanged?.Invoke();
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
        if (vehicleManager == null || !WearEnabled) return 0;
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

    public bool ShouldShowMaintenanceShortcut()
    {
        return isAtWorkshop && gridManager != null && !gridManager.IsMoving()
            && vehicleManager != null && moneyManager != null
            && GetCurrentCondition() < 100;
    }

    public bool CanPerformMaintenanceNow()
    {
        return ShouldShowMaintenanceShortcut()
            && moneyManager.HasEnoughMoney(GetCurrentMaintenanceCost());
    }

    public string GetMaintenanceShortcutText()
    {
        if (!ShouldShowMaintenanceShortcut()) return "";
        float cost = GetCurrentMaintenanceCost();
        return moneyManager.HasEnoughMoney(cost)
            ? "M — Manutenção · R$ " + cost.ToString("0.00")
            : "M — Manutenção · R$ " + cost.ToString("0.00") + " · Saldo insuficiente";
    }

    public void PerformMaintenance()
    {
        if (!CanPerformMaintenanceNow()) return;
        int previousWear = GetWearPercentage(vehicleManager.currentVehicle);
        float cost = GetCurrentMaintenanceCost();
        if (!moneyManager.SpendMoney(cost))
        {
            Debug.Log("Saldo insuficiente para manutenção.");
            UpdateInterface();
            return;
        }
        if (costManager != null) costManager.AddMaintenanceCost(cost);
        GameAudio.Play(GameSound.Service);
        SetCondition(vehicleManager.currentVehicle, 100);
        UpdateInterface();
        ConditionChanged?.Invoke();
        if (gridManager != null) gridManager.RefreshSelectedRoute();
        if (gridManager != null && gridManager.deliveryManager != null)
            gridManager.deliveryManager.ShowServiceNotice("Manutenção concluída",
                "Desgaste: 0% (antes " + previousWear + "%)", cost);
        TrainingSession.Signal("maintenance.completed");
        Debug.Log("MANUTENÇÃO REALIZADA! " + vehicleManager.GetVehicleName()
            + " restaurado para 100% | Custo: R$ " + cost.ToString("0.00"));
    }

    public void VehicleChanged() { UpdateInterface(); }
    public void RestoreAfterRecovery()
    {
        if (gridManager == null || !gridManager.RecoveryActive || vehicleManager == null) return;
        SetCondition(vehicleManager.currentVehicle, 100);
        UpdateInterface();
        ConditionChanged?.Invoke();
    }
    public void MoneyChanged() { UpdateInterface(); }

    void UpdateInterface()
    {
        int condition = GetCurrentCondition();
        UpdateWearText(condition);
    }

    void UpdateWearText(int condition)
    {
        if (conditionText == null) return;
        int wear = 100 - Mathf.Clamp(condition, 0, 100);
        conditionText.text = "Desgaste: " + wear + "%";
        if (wear >= 100)
            conditionText.text += " · parado";

        conditionText.color = wear < 30 ? new Color32(178, 217, 37, 255)
            : wear < 60 ? new Color32(255, 213, 79, 255)
            : wear < 80 ? new Color32(255, 159, 67, 255)
            : new Color32(255, 92, 92, 255);
    }
}
