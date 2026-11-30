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
    public Button bicycleButton;
    public Button vanButton;
    public Button electricVanButton;

    [Header("Ficha do veiculo")]
    public GameObject vehicleDetailsPanel;
    public TMP_Text vehicleDetailsText;
    public Button vehicleActionButton;
    public TMP_Text vehicleActionButtonText;
    private VehicleType previewVehicle;
    private bool hasVehiclePreview;

    public bool TryGetPreviewVehicle(out VehicleType type)
    {
        type = previewVehicle;
        return hasVehiclePreview;
    }

    public bool IsViewingCurrentVehicle()
    {
        return hasVehiclePreview && previewVehicle == currentVehicle;
    }

    // Textos definidos no codigo; nao aparecem no Inspector.
    private const string bicycleName = "Bicicleta";
    private const string vanName = "Van";
    private const string electricVanName = "Van Elétrica";
    public string inUseText => "Em uso";

    private const string availableText = "Disponível";
    private const string insufficientBalanceText = "Saldo insuficiente";
    private const string useVehicleText = "Usar veículo";
    private const string buyAndUseText = "Comprar e usar";
    private const string purchaseTemplate = "Compra: R$ {preco}";
    private const string speedHintText = "Chuva e trânsito podem reduzir a velocidade.";
    private const string detailsTemplate = "{nome}{emUso}\n\nVelocidade base: {velocidade} trechos/s\nCO₂ no modelo: {co2} g/trecho\nPercurso: R$ {custo}/trecho\n{desgaste}{status}\n\n{aviso}";

    [Header("Managers")]
    public MoneyManager moneyManager;
    public CargoManager cargoManager;
    public MaintenanceManager maintenanceManager;
    public FuelManager fuelManager;
    public InvestmentManager investmentManager;

    [Header("Visual no mapa")]
    [Range(0.5f, 1f)] public float vehicleVisualScale = 0.72f;

    [Header("Veículo atual")]
    public VehicleType currentVehicle =
        VehicleType.Bicycle;

    [Header("Bicicleta")]
    public float bicycleSpeed = 66f;
    public float bicycleCO2 = 0f;
    public float bicycleCost = 1f;

    [Header("Van")]
    public float vanSpeed = 105f;
    public float vanCO2 = 8f;
    public float vanCost = 2.4f;

    [Header("Van Elétrica")]
    public float electricVanSpeed = 98f;
    public float electricVanCO2 = 2f;
    public float electricVanCost = 1.6f;

    [Header("Compra dos veículos")]
    [Min(0f)] public float vanPurchasePrice = 100f;
    [Min(0f)] public float electricVanPurchasePrice = 200f;

    private bool vanUnlocked = false;

    private bool electricVanUnlocked = false;
    private bool isAtDistributionCenter = false;

    private GridManager gridManager;
    private Image vehicleImage;
    private VehicleArtwork vehicleArtwork;

    void Start()
    {
        if (GetComponent<FleetComparison>() == null) gameObject.AddComponent<FleetComparison>();
        if (cargoManager == null) cargoManager = FindAnyObjectByType<CargoManager>();
        if (fuelManager == null) fuelManager = FindAnyObjectByType<FuelManager>();
        if (fuelManager != null) fuelManager.FuelChanged += RefreshVehicleDetails;
        if (maintenanceManager != null)
            maintenanceManager.ConditionChanged += RefreshVehicleDetails;

        gridManager =
            FindAnyObjectByType<GridManager>();

        if (!IsVehicleUnlocked(currentVehicle))
        {
            currentVehicle =
                VehicleType.Bicycle;
        }

        if (bicycleButton != null)
        {
            bicycleButton.onClick.AddListener(
                OnBicycleClicked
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

        UpdateVehicleVisual();
        UpdateVehicleSelectionVisibility();
        UpdateButtons();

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
    }

    public void MoneyChanged()
    {
        UpdateButtons();
    }

    // Os botoes da lista abrem a ficha; a compra/troca exige o botao da ficha.
    public void SelectBicycle() { PreviewVehicle(VehicleType.Bicycle); }
    void OnBicycleClicked()
    {
        SelectBicycle();
        if (isAtDistributionCenter && hasVehiclePreview && previewVehicle == VehicleType.Bicycle &&
            currentVehicle == VehicleType.Bicycle)
            TrainingSession.Signal("vehicle.selected");
    }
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
        if (cargoManager != null && !cargoManager.CanUseVehicle(previewVehicle)) return;
        if (!IsVehicleUnlocked(previewVehicle))
            BuyVehicle(previewVehicle);
        else if (previewVehicle != currentVehicle)
            SelectVehicle(previewVehicle);
        RefreshVehicleDetails();
    }

    void RefreshVehicleDetails()
    {
        if (!hasVehiclePreview) return;
        bool bicycle = previewVehicle == VehicleType.Bicycle;
        bool electric = previewVehicle == VehicleType.ElectricVan;
        string name = GetVehicleName(previewVehicle);
        float speed = bicycle ? bicycleSpeed : electric ? electricVanSpeed : vanSpeed;
        float co2 = bicycle ? bicycleCO2 : electric ? electricVanCO2 : vanCO2;
        float cost = bicycle ? bicycleCost : electric ? electricVanCost : vanCost;
        float cellDistance = gridManager != null ? gridManager.cellSize : 70f;
        float cellsPerSecond = speed / Mathf.Max(.01f, cellDistance);
        bool locked = !IsVehicleUnlocked(previewVehicle);
        float purchasePrice = GetPurchasePrice(previewVehicle);
        bool active = !locked && currentVehicle == previewVehicle;
        bool cargoFits = cargoManager == null || cargoManager.CanUseVehicle(previewVehicle);
        bool affordable = moneyManager != null && moneyManager.HasEnoughMoney(purchasePrice);
        string status = locked
            ? (purchaseTemplate ?? "").Replace("{preco}", purchasePrice.ToString("0.00"))
            : active ? "" : availableText;
        if (locked && !affordable && !string.IsNullOrEmpty(insufficientBalanceText))
            status += (string.IsNullOrEmpty(status) ? "" : "\n") + insufficientBalanceText;
        if (!cargoFits) status += "\nCarga incompatível: conclua mais entregas antes de trocar.";
        if (vehicleDetailsText != null)
        {
            vehicleDetailsText.richText = true;
            vehicleDetailsText.text = (detailsTemplate ?? "")
                .Replace("{nome}", name)
                .Replace("{emUso}", active && !string.IsNullOrEmpty(inUseText) ? " (" + inUseText + ")" : "")
                .Replace("{velocidade}", cellsPerSecond.ToString("0.0"))
                .Replace("{co2}", co2.ToString("0.##"))
                .Replace("{custo}", cost.ToString("0.00"))
                .Replace("{desgaste}", GetPreviewWearText())
                .Replace("{status}", string.IsNullOrEmpty(status) ? "" : "\n\n" + status)
                .Replace("{aviso}", speedHintText ?? "");
            vehicleDetailsText.text += "\nCapacidade: " + CargoManager.GetCapacity(previewVehicle) + " espaços"
                + (bicycle ? " | Apenas pedidos pequenos" : " | Aceita volumosos");
            if (cargoManager != null && cargoManager.cargoText != null)
                cargoManager.cargoText.text = "Carga: " + cargoManager.UsedSpaces + "/"
                    + CargoManager.GetCapacity(previewVehicle) + " espaços";
        }
        if (vehicleActionButtonText != null)
            vehicleActionButtonText.text = locked ? buyAndUseText : useVehicleText;
        if (vehicleActionButton != null)
        {
            vehicleActionButton.gameObject.SetActive(!active);
            vehicleActionButton.interactable = isAtDistributionCenter && !active
                && cargoFits && (!locked || affordable) && (gridManager == null || !gridManager.IsMoving());
        }
    }

    string GetPreviewWearText()
    {
        if (maintenanceManager == null) return "Desgaste: indisponível";
        int wear = maintenanceManager.GetWearPercentage(previewVehicle);
        string color = wear < 30 ? "#B2D925"
            : wear < 60 ? "#FFD54F"
            : wear < 80 ? "#FF9F43" : "#FF5C5C";
        int perCell = previewVehicle == VehicleType.Bicycle ? maintenanceManager.bicycleWearPerCell
            : previewVehicle == VehicleType.Van ? maintenanceManager.vanWearPerCell : maintenanceManager.electricVanWearPerCell;
        return "<color=" + color + ">Desgaste: " + wear + "%</color>"
            + "\nPor trecho: +" + perCell + "% | 0% = novo; 100% = parado.";
    }

    void OnDestroy()
    {
        if (fuelManager != null) fuelManager.FuelChanged -= RefreshVehicleDetails;
        if (maintenanceManager != null)
            maintenanceManager.ConditionChanged -= RefreshVehicleDetails;
        if (bicycleButton != null) bicycleButton.onClick.RemoveListener(OnBicycleClicked);
        if (vanButton != null) vanButton.onClick.RemoveListener(SelectVan);
        if (electricVanButton != null) electricVanButton.onClick.RemoveListener(ElectricVanButtonPressed);
        if (vehicleActionButton != null) vehicleActionButton.onClick.RemoveListener(ConfirmVehicleChoice);
    }

    void BuyVehicle(VehicleType type)
    {
        if (!isAtDistributionCenter || IsVehicleUnlocked(type)
            || (gridManager != null && gridManager.IsMoving())) return;
        if (type != VehicleType.Van && type != VehicleType.ElectricVan) return;
        if (cargoManager != null && !cargoManager.CanUseVehicle(type)) return;
        if (moneyManager == null) return;

        float price = GetPurchasePrice(type);
        if (!moneyManager.SpendMoney(price))
        {
            UpdateButtons();
            return;
        }

        if (type == VehicleType.Van) vanUnlocked = true;
        else electricVanUnlocked = true;

        if (investmentManager != null) investmentManager.AddInvestment(price);
        SelectVehicle(type);
        UpdateButtons();
    }

    public bool IsVehicleUnlocked(VehicleType type)
    {
        switch (type)
        {
            case VehicleType.Bicycle: return true;
            case VehicleType.Van: return vanUnlocked;
            case VehicleType.ElectricVan: return electricVanUnlocked;
            default: return false;
        }
    }

    public float GetPurchasePrice(VehicleType type)
    {
        switch (type)
        {
            case VehicleType.Van: return Mathf.Max(0f, vanPurchasePrice);
            case VehicleType.ElectricVan: return Mathf.Max(0f, electricVanPurchasePrice);
            default: return 0f;
        }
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

        if (!IsVehicleUnlocked(newVehicle))
        {
            return;
        }

        if (cargoManager != null && !cargoManager.CanUseVehicle(newVehicle)) return;

        currentVehicle =
            newVehicle;
        TrainingSession.Signal("vehicle.selected");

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

    public Vector2 MapFootprint
    {
        get
        {
            float scale = Mathf.Clamp(vehicleVisualScale, .5f, 1f);
            return (currentVehicle == VehicleType.Bicycle ? new Vector2(.14f, .37f)
                : new Vector2(.29f, .64f)) * scale;
        }
    }

    void UpdateVehicleVisual()
    {
        if (vehicleImage == null) return;
        if (gridManager == null) gridManager = FindAnyObjectByType<GridManager>();
        vehicleImage.sprite = null;
        vehicleImage.color = Color.clear;
        vehicleImage.raycastTarget = false;

        RectTransform root = vehicleImage.rectTransform;
        root.anchorMin = root.anchorMax = new Vector2(.5f, .5f);
        root.pivot = new Vector2(.5f, .5f);
        root.localScale = Vector3.one;
        root.localRotation = Quaternion.identity;
        float size = gridManager != null ? gridManager.cellSize : 70f;
        root.sizeDelta = MapFootprint * size;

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
        var outline = vehicleArtwork.GetComponent<Outline>();
        if (outline == null) outline = vehicleArtwork.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color32(204,231,158,195); outline.effectDistance = new Vector2(.8f,.8f); outline.useGraphicAlpha = true;
        Shadow shadow = null;
        foreach (var effect in vehicleArtwork.GetComponents<Shadow>()) if (!(effect is Outline)) shadow = effect;
        if (shadow == null) shadow = vehicleArtwork.gameObject.AddComponent<Shadow>();
        shadow.effectColor = new Color32(8,12,21,175); shadow.effectDistance = new Vector2(1.7f,-2f); shadow.useGraphicAlpha = true;
        vehicleArtwork.SetVehicle(currentVehicle);
    }

    public Vector2 TravelVisualOffset => vehicleArtwork != null ? vehicleArtwork.rectTransform.anchoredPosition : Vector2.zero;
    public void SetCenterOpacity(float value)
    {if(vehicleArtwork!=null){var tint=vehicleArtwork.color;tint.a=Mathf.Clamp01(value);vehicleArtwork.color=tint;}}
    public void SetTravelVisual(Vector2 offset, Vector2 direction, bool immediate = false)
    {
        if (vehicleArtwork == null) return;
        vehicleArtwork.rectTransform.anchoredPosition = offset;
        FaceDirection(direction);
        if (immediate && direction.sqrMagnitude > .0001f)
            vehicleArtwork.rectTransform.localRotation = targetHeading;
    }

    // Gira apenas o desenho; a posicao segue sendo controlada pelo GridManager.
    public void FaceDirection(Vector2 direction)
    {
        if (vehicleArtwork == null || direction.sqrMagnitude < .0001f) return;
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f;
        targetHeading = Quaternion.Euler(0, 0, angle);
        if (GamePreferences.ReducedEffects) vehicleArtwork.rectTransform.localRotation = targetHeading;
    }

    private Quaternion targetHeading = Quaternion.identity;
    void LateUpdate()
    {
        if (vehicleArtwork == null || gridManager == null || !gridManager.IsMoving()) return;
        vehicleArtwork.rectTransform.localRotation = GamePreferences.ReducedEffects ? targetHeading
            : Quaternion.Slerp(vehicleArtwork.rectTransform.localRotation, targetHeading, 1f - Mathf.Exp(-9f * Time.deltaTime));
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
        return GetVehicleName(currentVehicle);
    }

    public string GetVehicleName(VehicleType type)
    {
        switch (type)
        {
            case VehicleType.Van: return vanName;
            case VehicleType.ElectricVan: return electricVanName;
            default: return bicycleName;
        }
    }

    public bool IsElectricVanUnlocked()
    {
        return electricVanUnlocked;
    }

}

