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

    [Header("Limites de condição")]
    [Range(1, 100)]
    public int recommendedMaintenanceLimit = 50;

    [Range(1, 100)]
    public int criticalConditionLimit = 20;

    private int bicycleCondition = 100;
    private int vanCondition = 100;
    private int electricVanCondition = 100;

    private bool isAtWorkshop = false;

    void Start()
    {
        if (maintenanceButton != null)
        {
            maintenanceButton.onClick.AddListener(
                PerformMaintenance
            );

            maintenanceButton.gameObject.SetActive(
                false
            );
        }

        UpdateInterface();
    }

    public void AddWear()
    {
        if (vehicleManager == null)
        {
            return;
        }

        int wear =
            GetWearPerCell();

        switch (vehicleManager.currentVehicle)
        {
            case VehicleManager.VehicleType.Bicycle:

                bicycleCondition -= wear;

                bicycleCondition =
                    Mathf.Clamp(
                        bicycleCondition,
                        0,
                        100
                    );

                break;

            case VehicleManager.VehicleType.Van:

                vanCondition -= wear;

                vanCondition =
                    Mathf.Clamp(
                        vanCondition,
                        0,
                        100
                    );

                break;

            case VehicleManager.VehicleType.ElectricVan:

                electricVanCondition -= wear;

                electricVanCondition =
                    Mathf.Clamp(
                        electricVanCondition,
                        0,
                        100
                    );

                break;
        }

        UpdateInterface();

        Debug.Log(
            "Desgaste aplicado: -" +
            wear +
            "% | Condição atual: " +
            GetCurrentCondition() +
            "%"
        );
    }

    public int GetWearPerCell()
    {
        if (vehicleManager == null)
        {
            return 0;
        }

        switch (vehicleManager.currentVehicle)
        {
            case VehicleManager.VehicleType.Bicycle:
                return bicycleWearPerCell;

            case VehicleManager.VehicleType.Van:
                return vanWearPerCell;

            case VehicleManager.VehicleType.ElectricVan:
                return electricVanWearPerCell;
        }

        return 0;
    }

    public int CalculateRouteWear(
        int numberOfCells
    )
    {
        return
            numberOfCells *
            GetWearPerCell();
    }

    public bool CanCompleteRoute(
        int numberOfCells
    )
    {
        int requiredCondition =
            CalculateRouteWear(
                numberOfCells
            );

        return
            requiredCondition <=
            GetCurrentCondition();
    }

    public int GetCurrentCondition()
    {
        if (vehicleManager == null)
        {
            return 0;
        }

        switch (vehicleManager.currentVehicle)
        {
            case VehicleManager.VehicleType.Bicycle:
                return bicycleCondition;

            case VehicleManager.VehicleType.Van:
                return vanCondition;

            case VehicleManager.VehicleType.ElectricVan:
                return electricVanCondition;
        }

        return 0;
    }

    public float GetMaximumMaintenanceCost()
    {
        if (vehicleManager == null)
        {
            return 0f;
        }

        switch (vehicleManager.currentVehicle)
        {
            case VehicleManager.VehicleType.Bicycle:
                return bicycleMaintenanceCost;

            case VehicleManager.VehicleType.Van:
                return vanMaintenanceCost;

            case VehicleManager.VehicleType.ElectricVan:
                return electricVanMaintenanceCost;
        }

        return 0f;
    }

    public float GetCurrentMaintenanceCost()
    {
        int condition =
            GetCurrentCondition();

        if (condition >= 100)
        {
            return 0f;
        }

        float maximumCost =
            GetMaximumMaintenanceCost();

        float damagedPercentage =
            (100f - condition) /
            100f;

        float cost =
            maximumCost *
            damagedPercentage;

        return Mathf.Ceil(cost);
    }

    public void SetAtWorkshop(
        bool value
    )
    {
        isAtWorkshop = value;

        UpdateInterface();
    }

    public bool IsAtWorkshop()
    {
        return isAtWorkshop;
    }

    public void PerformMaintenance()
    {
        if (!isAtWorkshop)
        {
            return;
        }

        if (
            vehicleManager == null ||
            moneyManager == null
        )
        {
            return;
        }

        if (GetCurrentCondition() >= 100)
        {
            return;
        }

        float cost =
            GetCurrentMaintenanceCost();

        if (!moneyManager.SpendMoney(cost))
        {
            Debug.Log(
                "Saldo insuficiente para manutenção."
            );

            UpdateInterface();

            return;
        }

        if (costManager != null)
        {
            costManager.AddMaintenanceCost(
                cost
            );
        }

        switch (vehicleManager.currentVehicle)
        {
            case VehicleManager.VehicleType.Bicycle:

                bicycleCondition = 100;
                break;

            case VehicleManager.VehicleType.Van:

                vanCondition = 100;
                break;

            case VehicleManager.VehicleType.ElectricVan:

                electricVanCondition = 100;
                break;
        }

        UpdateInterface();

        Debug.Log(
            "MANUTENÇÃO REALIZADA! " +
            vehicleManager.GetVehicleName() +
            " restaurado para 100%" +
            " | Custo: R$ " +
            cost.ToString("0.00")
        );
    }

    public void VehicleChanged()
    {
        UpdateInterface();
    }

    public void MoneyChanged()
    {
        UpdateInterface();
    }

    void UpdateInterface()
    {
        int condition =
            GetCurrentCondition();

        float cost =
            GetCurrentMaintenanceCost();

        bool hasEnoughMoney =
            moneyManager != null &&
            moneyManager.HasEnoughMoney(cost);

        UpdateConditionText(
            condition
        );

        if (maintenanceButtonText != null)
        {
            if (
                isAtWorkshop &&
                condition < 100 &&
                !hasEnoughMoney
            )
            {
                maintenanceButtonText.text =
                    "MANUTENÇÃO\nR$ " +
                    cost.ToString("0") +
                    "\nSALDO INSUFICIENTE";
            }
            else
            {
                maintenanceButtonText.text =
                    "MANUTENÇÃO\nR$ " +
                    cost.ToString("0");
            }
        }

        if (maintenanceButton != null)
        {
            maintenanceButton.gameObject.SetActive(
                isAtWorkshop
            );

            maintenanceButton.interactable =
                isAtWorkshop &&
                condition < 100 &&
                hasEnoughMoney;
        }
    }

    void UpdateConditionText(
        int condition
    )
    {
        if (conditionText == null)
        {
            return;
        }

        if (condition <= 0)
        {
            conditionText.text =
                "Condição: 0%\n" +
                "VEÍCULO INDISPONÍVEL";

            conditionText.color =
                Color.red;

            return;
        }

        if (
            condition <=
            criticalConditionLimit
        )
        {
            conditionText.text =
                "Condição: " +
                condition +
                "%\n" +
                "ESTADO CRÍTICO";

            conditionText.color =
                Color.red;

            return;
        }

        if (
            condition <=
            recommendedMaintenanceLimit
        )
        {
            conditionText.text =
                "Condição: " +
                condition +
                "%\n" +
                "MANUTENÇÃO RECOMENDADA";

            conditionText.color =
                Color.yellow;

            return;
        }

        conditionText.text =
            "Condição: " +
            condition +
            "%\n" +
            "NORMAL";

        conditionText.color =
            Color.green;
    }
}