using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Adicione ao PainelCentro. Os managers continuam em objetos ativos separados.
public class CenterPanelView : MonoBehaviour
{
    [Header("Managers existentes")]
    public VehicleManager vehicleManager;
    public DeliveryManager deliveryManager;
    public GridManager gridManager;

    [Header("Saldo")]
    public TMP_Text sourceBalanceText;
    public TMP_Text centerBalanceText;

    [Header("Rodape")]
    public TMP_Text orderHintText;
    public Button optionsButton;
    public ScrollRect vehicleDetailsScroll;

    // Textos definidos no codigo; nao aparecem no Inspector.
    private const string pendingOrdersHint = "Conclua os pedidos atuais antes de retirar outra carga.";
    private const string takeOrderHint = "Retire uma carga para iniciar as entregas.";

    private const string vehicleButtonTemplate = "{nome}{emUso}";
    private const string inUseSuffixTemplate = " - {emUso}";
    private const string lockedVehicleTemplate = "Não adquirida | R$ {preco}";

    private const string balanceTemplate = "{saldo}";

    [Header("Imagem na ficha")]
    public RectTransform vehiclePreviewArea;

    [Header("Cores das bordas")]
    public Color activeBorder = UrbanLinkPalette.Lime;
    public Color normalBorder = UrbanLinkPalette.WithAlpha(UrbanLinkPalette.Purple, 100 / 255f);

    private TMP_Text bicycleLabel, vanLabel, electricLabel;
    private Outline bicycleBorder, vanBorder, electricBorder;
    private VehicleArtwork previewArtwork;
    private bool ready;
    private bool openCurrentVehicle;

    void OnEnable()
    {
        openCurrentVehicle = true;
        HideFooterBalance();
    }

    void HideFooterBalance()
    {
        // Mantém o texto como fonte dos valores, sem exibi-lo nas outras abas.
        if (sourceBalanceText != null && sourceBalanceText != centerBalanceText
            && sourceBalanceText.transform.IsChildOf(transform)
            && sourceBalanceText.gameObject.activeSelf)
            sourceBalanceText.gameObject.SetActive(false);
    }

    void Start()
    {
        if (optionsButton != null) optionsButton.onClick.AddListener(GameOptions.Open);
        if (vehicleManager == null || deliveryManager == null || gridManager == null)
        {
            Debug.LogError("Configure os tres managers no CenterPanelView.", this);
            enabled = false;
            return;
        }

        SetupCard(vehicleManager.bicycleButton,
            out bicycleLabel, out bicycleBorder);
        SetupCard(vehicleManager.vanButton,
            out vanLabel, out vanBorder);
        SetupCard(vehicleManager.electricVanButton,
            out electricLabel, out electricBorder);

        if (vehiclePreviewArea != null)
        {
            vehiclePreviewArea.anchorMin=new Vector2(.11f,.42f);vehiclePreviewArea.anchorMax=new Vector2(.89f,.80f);
            vehiclePreviewArea.offsetMin=vehiclePreviewArea.offsetMax=Vector2.zero;vehiclePreviewArea.localScale=Vector3.one;
            Image background = vehiclePreviewArea.GetComponent<Image>();
            if (background != null)
            {
                background.color = Color.clear;
                background.raycastTarget = false;
            }
            previewArtwork = CreateArtwork(vehiclePreviewArea, "DesenhoVeiculo");
        }

        if (vehicleManager.bicycleButton != null)
            vehicleManager.bicycleButton.onClick.AddListener(PreviewBicycle);
        if (vehicleManager.vanButton != null)
            vehicleManager.vanButton.onClick.AddListener(PreviewVan);
        if (vehicleManager.electricVanButton != null)
            vehicleManager.electricVanButton.onClick.AddListener(PreviewElectric);
        if (centerBalanceText != null) centerBalanceText.gameObject.SetActive(true);
        ready = true;
    }

    void SetupCard(Button button,
        out TMP_Text label, out Outline border)
    {
        label = null;
        border = null;
        if (button == null) return;
        label = button.GetComponentInChildren<TMP_Text>(true);
        if (label != null) label.raycastTarget = false;
        border = button.GetComponent<Outline>();
        if (border == null) border = button.gameObject.AddComponent<Outline>();
        border.effectDistance = new Vector2(2f, -2f);
        border.useGraphicAlpha = true;

    }

    VehicleArtwork CreateArtwork(Transform parent, string objectName)
    {
        Transform existing = parent.Find(objectName);
        VehicleArtwork art = existing != null ? existing.GetComponent<VehicleArtwork>() : null;
        if (art == null)
        {
            GameObject visual = new GameObject(objectName, typeof(RectTransform),
                typeof(CanvasRenderer), typeof(VehicleArtwork));
            visual.transform.SetParent(parent, false);
            art = visual.GetComponent<VehicleArtwork>();
        }
        RectTransform rect = art.rectTransform;
        rect.localScale = Vector3.one;
        rect.localRotation = Quaternion.identity;
        rect.pivot = new Vector2(.5f, .5f);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        art.raycastTarget = false;
        art.SetShowroomView(true);
        return art;
    }

    void LateUpdate()
    {
        if (!ready) return;
        if(previewArtwork!=null)
        {
            var shown=vehicleManager.TryGetPreviewVehicle(out var candidate)?candidate:vehicleManager.currentVehicle;
            previewArtwork.SetVehicle(shown);
        }
        if (openCurrentVehicle && deliveryManager.HasPhaseStarted()
            && gridManager.IsAtDistributionCenter())
        {
            openCurrentVehicle = false;
            switch (vehicleManager.currentVehicle)
            {
                case VehicleManager.VehicleType.Bicycle:
                    vehicleManager.SelectBicycle(); PreviewBicycle(); break;
                case VehicleManager.VehicleType.Van:
                    vehicleManager.SelectVan(); PreviewVan(); break;
                case VehicleManager.VehicleType.ElectricVan:
                    vehicleManager.ElectricVanButtonPressed(); PreviewElectric(); break;
            }
        }

        SetCard(bicycleLabel, bicycleBorder, VehicleManager.VehicleType.Bicycle);
        SetCard(vanLabel, vanBorder, VehicleManager.VehicleType.Van);
        SetCard(electricLabel, electricBorder, VehicleManager.VehicleType.ElectricVan);

        if (sourceBalanceText != null && centerBalanceText != null
            && sourceBalanceText != centerBalanceText)
        {
            SetText(centerBalanceText, (balanceTemplate ?? "").Replace("{saldo}", sourceBalanceText.text));
            HideFooterBalance();
        }

        if (orderHintText != null)
        {
            string hint = deliveryManager.HasActiveDelivery()
                ? pendingOrdersHint
                : takeOrderHint;
            SetText(orderHintText, hint);
        }
    }

    void SetCard(TMP_Text label, Outline border, VehicleManager.VehicleType type)
    {
        bool active = vehicleManager.currentVehicle == type;
        bool locked = !vehicleManager.IsVehicleUnlocked(type);
        string suffix = active && !string.IsNullOrEmpty(vehicleManager.inUseText)
            ? (inUseSuffixTemplate ?? "").Replace("{emUso}", vehicleManager.inUseText) : "";
        string text = (vehicleButtonTemplate ?? "")
            .Replace("{nome}", vehicleManager.GetVehicleName(type))
            .Replace("{emUso}", suffix);
        if (locked && !string.IsNullOrEmpty(lockedVehicleTemplate))
            text += "\n" + lockedVehicleTemplate.Replace("{preco}",
                vehicleManager.GetPurchasePrice(type).ToString("0.00"));
        if (label != null) SetText(label, text);
        if (border != null)
        {
            bool preview = vehicleManager.TryGetPreviewVehicle(out var shown) && shown == type;
            Color target = preview ? activeBorder : normalBorder;
            if (border.effectColor != target) border.effectColor = target;
        }
    }

    void SetText(TMP_Text text, string value)
    {
        if (text.text != value) text.text = value;
    }

    void PreviewBicycle() { ShowPreview(VehicleManager.VehicleType.Bicycle); }
    void PreviewVan() { ShowPreview(VehicleManager.VehicleType.Van); }
    void PreviewElectric() { ShowPreview(VehicleManager.VehicleType.ElectricVan); }

    void ShowPreview(VehicleManager.VehicleType type)
    {
        if (previewArtwork != null) previewArtwork.SetVehicle(type);
        if (vehicleDetailsScroll != null)
        {
            Canvas.ForceUpdateCanvases();
            vehicleDetailsScroll.StopMovement();
            vehicleDetailsScroll.verticalNormalizedPosition = 1;
        }
    }

    void OnDestroy()
    {
        if (optionsButton != null) optionsButton.onClick.RemoveListener(GameOptions.Open);
        if (!ready || vehicleManager == null) return;
        if (vehicleManager.bicycleButton != null)
            vehicleManager.bicycleButton.onClick.RemoveListener(PreviewBicycle);
        if (vehicleManager.vanButton != null)
            vehicleManager.vanButton.onClick.RemoveListener(PreviewVan);
        if (vehicleManager.electricVanButton != null)
            vehicleManager.electricVanButton.onClick.RemoveListener(PreviewElectric);
    }
}
