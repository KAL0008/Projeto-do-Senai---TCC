using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class OrderPaperCard : MonoBehaviour,
    IPointerEnterHandler,
    IPointerExitHandler,
    IPointerClickHandler,
    ISubmitHandler
{
    [Header("Visual do papel")]
    [SerializeField] private RectTransform paperTransform;
    [SerializeField] private Image paperImage;
    [SerializeField] private Outline selectionOutline;

    [Header("Animação")]
    [SerializeField, Min(0f)] private float hoverLift = 24f;
    [SerializeField, Min(0f)] private float selectedLift = 12f;
    [SerializeField, Min(1f)] private float hoverScale = 1.04f;
    [SerializeField, Min(1f)] private float selectedScale = 1.025f;
    [SerializeField, Min(0.1f)] private float animationSpeed = 14f;

    [Header("Destaque")]
    [SerializeField] private Color selectedPaperColor = new Color(0.88f, 0.96f, 0.72f, 1f);
    [SerializeField] private Color selectedOutlineColor = new Color(0.70f, 0.86f, 0.15f, 1f);

    private Button cardButton;
    private DeliveryManager deliveryManager;
    private int offerIndex;
    private Vector2 restingPosition;
    private Vector3 restingScale;
    private Color restingColor = Color.white;
    private Color restingOutlineColor = Color.white;
    private Vector2 restingOutlineDistance;
    private bool restingOutlineEnabled;
    private bool pointerOver;
    private bool selected;

    void Awake()
    {
        if (paperTransform == null)
            paperTransform = transform as RectTransform;

        if (paperImage == null)
            paperImage = GetComponent<Image>();

        if (selectionOutline == null)
            selectionOutline = GetComponent<Outline>();

        cardButton = GetComponent<Button>();

        if (paperTransform != null)
        {
            restingPosition = paperTransform.anchoredPosition;
            restingScale = paperTransform.localScale;
        }

        if (paperImage != null)
            restingColor = paperImage.color;

        if (selectionOutline != null)
        {
            restingOutlineColor = selectionOutline.effectColor;
            restingOutlineDistance = selectionOutline.effectDistance;
            restingOutlineEnabled = selectionOutline.enabled;
        }

        ApplySelectedStyle();
    }

    void LateUpdate()
    {
        if (paperTransform == null)
            return;

        float lift = pointerOver
            ? hoverLift
            : selected ? selectedLift : 0f;

        float scale = pointerOver
            ? hoverScale
            : selected ? selectedScale : 1f;

        Vector2 targetPosition = restingPosition + Vector2.up * lift;
        Vector3 targetScale = restingScale * scale;
        float blend = 1f - Mathf.Exp(-animationSpeed * Time.unscaledDeltaTime);
        if (GamePreferences.ReducedEffects)
        {
            targetPosition = restingPosition;
            targetScale = restingScale;
            blend = 1f;
        }

        paperTransform.anchoredPosition = Vector2.Lerp(
            paperTransform.anchoredPosition,
            targetPosition,
            blend
        );

        paperTransform.localScale = Vector3.Lerp(
            paperTransform.localScale,
            targetScale,
            blend
        );
    }

    public void Configure(DeliveryManager manager, int index)
    {
        deliveryManager = manager;
        offerIndex = index;
    }

    public void SetAvailable(bool available)
    {
        if (gameObject.activeSelf != available)
            gameObject.SetActive(available);

        if (cardButton != null)
            cardButton.interactable = available;

        if (!available)
            pointerOver = false;
    }

    public void SetSelected(bool value)
    {
        if (selected == value)
            return;

        selected = value;
        ApplySelectedStyle();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (cardButton != null && cardButton.interactable)
            pointerOver = true;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        pointerOver = false;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left) return;
        Submit();
    }

    public void OnSubmit(BaseEventData eventData) { Submit(); }

    void Submit()
    {
        if (cardButton == null || !cardButton.IsInteractable() || deliveryManager == null)
            return;

        deliveryManager.SelectOrderOffer(offerIndex);
    }

    void OnDisable()
    {
        pointerOver = false;
    }

    void ApplySelectedStyle()
    {
        if (paperImage != null)
            paperImage.color = selected ? selectedPaperColor : restingColor;

        if (selectionOutline != null)
        {
            selectionOutline.enabled = selected || restingOutlineEnabled;
            selectionOutline.effectColor = selected
                ? selectedOutlineColor
                : restingOutlineColor;
            selectionOutline.effectDistance = selected
                ? new Vector2(3f, 3f)
                : restingOutlineDistance;
        }
    }
}
