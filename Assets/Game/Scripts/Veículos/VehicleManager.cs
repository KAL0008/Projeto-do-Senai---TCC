using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class VehicleManager : MonoBehaviour
{
    public enum VehicleType
    {
        Bicycle,
        Van,
        ElectricVan
    }

    [Header("Interface")]
    public TMP_Text vehicleText;

    public Button bicycleButton;
    public Button vanButton;
    public Button electricVanButton;

    public TMP_Text electricVanButtonText;

    [Header("Managers")]
    public MoneyManager moneyManager;
    public MaintenanceManager maintenanceManager;
    public InvestmentManager investmentManager;

    [Header("Sprites")]
    public Sprite bicycleSprite;
    public Sprite vanSprite;
    public Sprite electricVanSprite;

    [Header("Veículo atual")]
    public VehicleType currentVehicle =
        VehicleType.Bicycle;

    [Header("Bicicleta")]
    public float bicycleSpeed = 300f;
    public float bicycleCO2 = 0f;
    public float bicycleCost = 1f;

    [Header("Van")]
    public float vanSpeed = 400f;
    public float vanCO2 = 8f;
    public float vanCost = 4f;

    [Header("Van Elétrica")]
    public float electricVanSpeed = 350f;
    public float electricVanCO2 = 2f;
    public float electricVanCost = 2f;

    [Header("Upgrade - Van Elétrica")]
    public float electricVanPurchasePrice = 250f;

    private bool electricVanUnlocked = false;
    private bool isAtDistributionCenter = false;

    private GridManager gridManager;
    private Image vehicleImage;

    void Start()
    {
        gridManager =
            FindFirstObjectByType<GridManager>();

        if (!electricVanUnlocked &&
            currentVehicle == VehicleType.ElectricVan)
        {
            currentVehicle =
                VehicleType.Bicycle;
        }

        if (bicycleButton != null)
        {
            bicycleButton.onClick.AddListener(
                SelectBicycle
            );
        }

        if (vanButton != null)
        {
            vanButton.onClick.AddListener(
                SelectVan
            );
        }

        if (electricVanButton != null)
        {
            electricVanButton.onClick.AddListener(
                ElectricVanButtonPressed
            );
        }

        UpdateVehicleText();
        UpdateVehicleSprite();
        UpdateVehicleSelectionVisibility();
        UpdateButtons();
        UpdateElectricVanButtonText();

        if (maintenanceManager != null)
        {
            maintenanceManager.VehicleChanged();
        }
    }

    public void SetVehicleImage(
        Image newVehicleImage
    )
    {
        vehicleImage =
            newVehicleImage;

        UpdateVehicleSprite();
    }

    public void SetAtDistributionCenter(
        bool value
    )
    {
        isAtDistributionCenter =
            value;

        UpdateVehicleSelectionVisibility();
        UpdateButtons();
        UpdateElectricVanButtonText();
    }

    public void MoneyChanged()
    {
        UpdateButtons();
        UpdateElectricVanButtonText();
    }

    public void SelectBicycle()
    {
        SelectVehicle(
            VehicleType.Bicycle
        );
    }

    public void SelectVan()
    {
        SelectVehicle(
            VehicleType.Van
        );
    }

    public void ElectricVanButtonPressed()
    {
        if (
            gridManager != null &&
            gridManager.IsMoving()
        )
        {
            return;
        }

        if (!electricVanUnlocked)
        {
            if (!isAtDistributionCenter)
            {
                Debug.Log(
                    "Vá ao Centro de Distribuição para comprar a Van Elétrica."
                );

                return;
            }

            BuyElectricVan();
            return;
        }

        SelectVehicle(
            VehicleType.ElectricVan
        );
    }

    void BuyElectricVan()
    {
        if (!isAtDistributionCenter)
        {
            return;
        }

        if (moneyManager == null)
        {
            Debug.LogError(
                "MoneyManager não configurado."
            );

            return;
        }

        if (
            !moneyManager.HasEnoughMoney(
                electricVanPurchasePrice
            )
        )
        {
            Debug.Log(
                "Saldo insuficiente para comprar a Van Elétrica."
            );

            UpdateButtons();
            UpdateElectricVanButtonText();

            return;
        }

        if (
            !moneyManager.SpendMoney(
                electricVanPurchasePrice
            )
        )
        {
            return;
        }

        if (investmentManager != null)
        {
            investmentManager.AddInvestment(
                electricVanPurchasePrice
            );
        }

        electricVanUnlocked =
            true;

        Debug.Log(
            "VAN ELÉTRICA DESBLOQUEADA!"
        );

        SelectVehicle(
            VehicleType.ElectricVan
        );

        UpdateElectricVanButtonText();
        UpdateButtons();
    }

    void SelectVehicle(
        VehicleType newVehicle
    )
    {
        if (!isAtDistributionCenter)
        {
            Debug.Log(
                "A troca de veículo só pode ser feita no Centro de Distribuição."
            );

            return;
        }

        if (
            gridManager != null &&
            gridManager.IsMoving()
        )
        {
            return;
        }

        if (
            newVehicle ==
                VehicleType.ElectricVan &&
            !electricVanUnlocked
        )
        {
            return;
        }

        currentVehicle =
            newVehicle;

        UpdateVehicleText();
        UpdateVehicleSprite();
        UpdateButtons();

        if (maintenanceManager != null)
        {
            maintenanceManager.VehicleChanged();
        }

        if (gridManager != null)
        {
            gridManager.VehicleChanged();
        }

        Debug.Log(
            "Veículo selecionado: " +
            GetVehicleName()
        );
    }

    void UpdateVehicleSprite()
    {
        if (vehicleImage == null)
        {
            return;
        }

        switch (currentVehicle)
        {
            case VehicleType.Bicycle:

                if (bicycleSprite != null)
                {
                    vehicleImage.sprite =
                        bicycleSprite;
                }

                break;

            case VehicleType.Van:

                if (vanSprite != null)
                {
                    vehicleImage.sprite =
                        vanSprite;
                }

                break;

            case VehicleType.ElectricVan:

                if (electricVanSprite != null)
                {
                    vehicleImage.sprite =
                        electricVanSprite;
                }

                break;
        }

        vehicleImage.SetNativeSize();
    }

    void UpdateVehicleSelectionVisibility()
    {
        if (bicycleButton != null)
        {
            bicycleButton.gameObject.SetActive(
                isAtDistributionCenter
            );
        }

        if (vanButton != null)
        {
            vanButton.gameObject.SetActive(
                isAtDistributionCenter
            );
        }

        if (electricVanButton != null)
        {
            electricVanButton.gameObject.SetActive(
                isAtDistributionCenter
            );
        }
    }

    void UpdateButtons()
    {
        if (bicycleButton != null)
        {
            bicycleButton.interactable =
                currentVehicle !=
                VehicleType.Bicycle;
        }

        if (vanButton != null)
        {
            vanButton.interactable =
                currentVehicle !=
                VehicleType.Van;
        }

        if (electricVanButton != null)
        {
            if (electricVanUnlocked)
            {
                electricVanButton.interactable =
                    currentVehicle !=
                    VehicleType.ElectricVan;
            }
            else
            {
                bool hasEnoughMoney =
                    moneyManager != null &&
                    moneyManager.HasEnoughMoney(
                        electricVanPurchasePrice
                    );

                electricVanButton.interactable =
                    isAtDistributionCenter &&
                    hasEnoughMoney;
            }
        }
    }

    void UpdateElectricVanButtonText()
    {
        if (electricVanButtonText == null)
        {
            return;
        }

        if (electricVanUnlocked)
        {
            electricVanButtonText.text =
                "Van Elétrica";

            return;
        }

        if (!isAtDistributionCenter)
        {
            electricVanButtonText.text =
                "Van Elétrica\nVÁ AO CENTRO";

            return;
        }

        bool hasEnoughMoney =
            moneyManager != null &&
            moneyManager.HasEnoughMoney(
                electricVanPurchasePrice
            );

        if (hasEnoughMoney)
        {
            electricVanButtonText.text =
                "Van Elétrica\nR$ " +
                electricVanPurchasePrice.ToString("0");
        }
        else
        {
            electricVanButtonText.text =
                "Van Elétrica\nR$ " +
                electricVanPurchasePrice.ToString("0") +
                "\nSALDO INSUFICIENTE";
        }
    }

    public float GetSpeed()
    {
        switch (currentVehicle)
        {
            case VehicleType.Bicycle:
                return bicycleSpeed;

            case VehicleType.Van:
                return vanSpeed;

            case VehicleType.ElectricVan:
                return electricVanSpeed;
        }

        return bicycleSpeed;
    }

    public float GetCO2PerCell()
    {
        switch (currentVehicle)
        {
            case VehicleType.Bicycle:
                return bicycleCO2;

            case VehicleType.Van:
                return vanCO2;

            case VehicleType.ElectricVan:
                return electricVanCO2;
        }

        return bicycleCO2;
    }

    public float GetCostPerCell()
    {
        switch (currentVehicle)
        {
            case VehicleType.Bicycle:
                return bicycleCost;

            case VehicleType.Van:
                return vanCost;

            case VehicleType.ElectricVan:
                return electricVanCost;
        }

        return bicycleCost;
    }

    public string GetVehicleName()
    {
        switch (currentVehicle)
        {
            case VehicleType.Bicycle:
                return "Bicicleta";

            case VehicleType.Van:
                return "Van";

            case VehicleType.ElectricVan:
                return "Van Elétrica";
        }

        return "Bicicleta";
    }

    public bool IsElectricVanUnlocked()
    {
        return electricVanUnlocked;
    }

    void UpdateVehicleText()
    {
        if (vehicleText != null)
        {
            vehicleText.text =
                "Veículo: " +
                GetVehicleName();
        }
    }
}
