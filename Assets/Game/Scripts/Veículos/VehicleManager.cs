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

    [Header("Ficha do veiculo")]
    public GameObject vehicleDetailsPanel;
    public TMP_Text vehicleDetailsText;
    public Button vehicleActionButton;
    public TMP_Text vehicleActionButtonText;
    private VehicleType previewVehicle;
    private bool hasVehiclePreview;

    [Header("Managers")]
    public MoneyManager moneyManager;
    public MaintenanceManager maintenanceManager;
    public InvestmentManager investmentManager;

    [Header("Visual no mapa")]
    [Range(0.5f, 1f)] public float vehicleVisualScale = 0.85f;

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
    private VehicleArtwork vehicleArtwork;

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

        if (vehicleDetailsPanel != null) vehicleDetailsPanel.SetActive(false);
        if (vehicleActionButton != null)
            vehicleActionButton.onClick.AddListener(ConfirmVehicleChoice);

        UpdateVehicleText();
        UpdateVehicleVisual();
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

        UpdateVehicleVisual();
    }

    public void SetAtDistributionCenter(
        bool value
    )
    {
        isAtDistributionCenter = value;
        if (!value)
        {
            hasVehiclePreview = false;
            if (vehicleDetailsPanel != null) vehicleDetailsPanel.SetActive(false);
        }

        UpdateVehicleSelectionVisibility();
        UpdateButtons();
        UpdateElectricVanButtonText();
    }

    public void MoneyChanged()
    {
        UpdateButtons();
        UpdateElectricVanButtonText();
    }

    // Os botoes da lista abrem a ficha; a compra/troca exige o botao da ficha.
    public void SelectBicycle() { PreviewVehicle(VehicleType.Bicycle); }
    public void SelectVan() { PreviewVehicle(VehicleType.Van); }
    public void ElectricVanButtonPressed() { PreviewVehicle(VehicleType.ElectricVan); }

    void PreviewVehicle(VehicleType type)
    {
        if (!isAtDistributionCenter || (gridManager != null && gridManager.IsMoving())) return;
        previewVehicle = type;
        hasVehiclePreview = true;
        if (vehicleDetailsPanel != null) vehicleDetailsPanel.SetActive(true);
        RefreshVehicleDetails();
    }

    public void ConfirmVehicleChoice()
    {
        if (!hasVehiclePreview || !isAtDistributionCenter
            || (gridManager != null && gridManager.IsMoving())) return;
        if (previewVehicle == VehicleType.ElectricVan && !electricVanUnlocked)
            BuyElectricVan();
        else if (previewVehicle != currentVehicle)
            SelectVehicle(previewVehicle);
        RefreshVehicleDetails();
    }

    void RefreshVehicleDetails()
    {
        if (!hasVehiclePreview) return;
        bool bicycle = previewVehicle == VehicleType.Bicycle;
        bool electric = previewVehicle == VehicleType.ElectricVan;
        string name = bicycle ? "BICICLETA" : electric ? "VAN ELETRICA" : "VAN";
        float speed = bicycle ? bicycleSpeed : electric ? electricVanSpeed : vanSpeed;
        float co2 = bicycle ? bicycleCO2 : electric ? electricVanCO2 : vanCO2;
        float cost = bicycle ? bicycleCost : electric ? electricVanCost : vanCost;
        float cellDistance = gridManager != null ? gridManager.cellSize : 70f;
        float cellsPerSecond = speed / Mathf.Max(.01f, cellDistance);
        bool locked = electric && !electricVanUnlocked;
        bool active = !locked && currentVehicle == previewVehicle;
        bool affordable = moneyManager != null && moneyManager.HasEnoughMoney(electricVanPurchasePrice);
        string status = locked ? "Compra: R$ " + electricVanPurchasePrice.ToString("0.00")
            : active ? "" : "Disponivel";
        if (locked && !affordable) status += "\nSaldo insuficiente";
        if (vehicleDetailsText != null)
        {
            vehicleDetailsText.text = name + (active ? " (Em uso)" : "")
                + "\n\nVelocidade base: " + cellsPerSecond.ToString("0.0") + " celulas/s"
                + "\nEmissao de CO2: " + co2.ToString("0.##") + " g/celula"
                + "\nCusto: R$ " + cost.ToString("0.00") + "/celula"
                + (string.IsNullOrEmpty(status) ? "" : "\n\n" + status)
                + "\n\nChuva e transito podem reduzir a velocidade.";
        }
        if (vehicleActionButtonText != null)
            vehicleActionButtonText.text = locked ? "Comprar e usar" : "Usar veiculo";
        if (vehicleActionButton != null)
        {
            vehicleActionButton.gameObject.SetActive(!active);
            vehicleActionButton.interactable = isAtDistributionCenter && !active
                && (!locked || affordable) && (gridManager == null || !gridManager.IsMoving());
        }
    }

    void OnDestroy()
    {
        if (bicycleButton != null) bicycleButton.onClick.RemoveListener(SelectBicycle);
        if (vanButton != null) vanButton.onClick.RemoveListener(SelectVan);
        if (electricVanButton != null) electricVanButton.onClick.RemoveListener(ElectricVanButtonPressed);
        if (vehicleActionButton != null) vehicleActionButton.onClick.RemoveListener(ConfirmVehicleChoice);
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
        UpdateVehicleVisual();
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

    void UpdateVehicleVisual()
    {
        if (vehicleImage == null) return;
        if (gridManager == null) gridManager = FindFirstObjectByType<GridManager>();
        vehicleImage.sprite = null;
        vehicleImage.color = Color.clear;
        vehicleImage.raycastTarget = false;

        RectTransform root = vehicleImage.rectTransform;
        root.anchorMin = root.anchorMax = new Vector2(.5f, .5f);
        root.pivot = new Vector2(.5f, .5f);
        root.localScale = Vector3.one;
        root.localRotation = Quaternion.identity;
        float size = gridManager != null ? gridManager.cellSize : 70f;
        root.sizeDelta = Vector2.one * size * Mathf.Clamp(vehicleVisualScale, .5f, 1f);

        vehicleArtwork = vehicleImage.GetComponentInChildren<VehicleArtwork>(true);
        if (vehicleArtwork == null)
        {
            GameObject visual = new GameObject("VisualVeiculo", typeof(RectTransform),
                typeof(CanvasRenderer), typeof(VehicleArtwork));
            visual.transform.SetParent(root, false);
            RectTransform rect = visual.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            rect.pivot = new Vector2(.5f, .5f);
            vehicleArtwork = visual.GetComponent<VehicleArtwork>();
        }
        vehicleArtwork.SetVehicle(currentVehicle);
    }

    // Gira apenas o desenho; a posicao segue sendo controlada pelo GridManager.
    public void FaceDirection(Vector2 direction)
    {
        if (vehicleArtwork == null || direction.sqrMagnitude < .0001f) return;
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f;
        vehicleArtwork.rectTransform.localRotation = Quaternion.Euler(0, 0, angle);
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
        bool canInspect = isAtDistributionCenter && (gridManager == null || !gridManager.IsMoving());
        if (bicycleButton != null) bicycleButton.interactable = canInspect;
        if (vanButton != null) vanButton.interactable = canInspect;
        if (electricVanButton != null) electricVanButton.interactable = canInspect;
        RefreshVehicleDetails();
    }

    void UpdateElectricVanButtonText()
    {
        if (electricVanButtonText != null) electricVanButtonText.text = "Van Eletrica";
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
