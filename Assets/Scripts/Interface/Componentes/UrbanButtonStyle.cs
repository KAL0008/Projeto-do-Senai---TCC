using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Shared by serialized buttons and windows created during play. Never styles map cells.
[RequireComponent(typeof(Button))]
[DisallowMultipleComponent]
public sealed class UrbanButtonStyle : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
    IPointerDownHandler, IPointerUpHandler, ISubmitHandler
{
    public static readonly Color Surface = UrbanLinkPalette.Purple;
    public static readonly Color Ink = UrbanLinkPalette.DarkPurple;
    public static readonly Color Text = UrbanLinkPalette.SoftWhite;
    public static readonly Color Muted = UrbanLinkPalette.WithAlpha(UrbanLinkPalette.SoftWhite, .75f);
    [InspectorName("Usar aparência do Inspector")]
    [Tooltip("Usa o Image, o TextMeshPro e a transição do Button deste objeto.")]
    [SerializeField] bool useInspectorAppearance;

    void Reset() => useInspectorAppearance = true;
    Button button;
    TMP_Text label;
    Image response;
    Vector3 labelScale;
    bool hovered, held;
    bool authoredPanel;
    Color authoredText;
    // Tabs change their label colour together with their selected background.
    public void SetLabelColor(Color value) { authoredText = value; }
    bool keepLabelStill;
    public void KeepLabelStill() => keepLabelStill = true;
    public void PreserveSurfaceArtwork()
    {
        useInspectorAppearance=true;
        if(label!=null)label.color=UrbanLinkPalette.SoftWhite;
        if(response!=null)response.gameObject.SetActive(false);
    }
    float submitUntil;
    void Awake()
    {
        if (GetComponent<OrderPaperCard>() != null || GetComponent<GridCell>() != null) { enabled = false; return; }
        button = GetComponent<Button>(); label = GetComponentInChildren<TMP_Text>(true);
        var surface=button.targetGraphic as Image;
        if(surface!=null&&surface.GetType()==typeof(Image)&&surface.sprite?.name!="interface-hud"&&surface.GetComponent<UrbanButtonBackground>()==null)
            surface.gameObject.AddComponent<UrbanButtonBackground>();
        if (useInspectorAppearance) return;
        authoredPanel = GetComponentInParent<EditablePanelView>() != null || GetComponentInParent<CenterDashboardView>() != null;
        authoredText = label != null ? label.color : Text;
        Apply(button);
        if (label != null) labelScale = label.rectTransform.localScale;
        var image = button.targetGraphic as Image;
        if (image != null)
        {
            response = new GameObject("RespostaDoBotão", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            response.transform.SetParent(image.transform, false);
            response.gameObject.layer = image.gameObject.layer;
            response.transform.SetAsFirstSibling();
            response.rectTransform.anchorMin = Vector2.zero;
            response.rectTransform.anchorMax = Vector2.one;
            response.rectTransform.offsetMin = response.rectTransform.offsetMax = Vector2.zero;
            response.sprite = image.sprite; response.type = image.type;
            response.color = Color.clear; response.raycastTarget = false;
        }
    }
    void LateUpdate()
    {
        if (useInspectorAppearance || button == null || label == null || button.targetGraphic == null) return;
        Color background = button.targetGraphic.color;
        bool bright = background.g > .6f && background.r > .4f;
        Color target = authoredPanel ? authoredText : bright ? Ink : Text;
        bool available = button.IsInteractable();
        if (!available) { target = bright ? Ink : Muted; held = hovered = false; submitUntil = 0; }
        if (label.color != target) label.color = target;
        bool pressed = available && (held || Time.unscaledTime < submitUntil);
        float blend = GamePreferences.ReducedEffects ? 1f : 1f - Mathf.Exp(-24f * Time.unscaledDeltaTime);
        if (response != null)
        {
            Color tint = bright ? Ink : Text;
            tint.a = !available ? 0 : pressed ? .16f : hovered ? .07f : 0;
            response.color = Color.Lerp(response.color, tint, blend);
        }
        if (label.transform != transform)
        {
            Vector3 scale = labelScale * (pressed && !keepLabelStill && !GamePreferences.ReducedEffects ? .97f : 1f);
            label.rectTransform.localScale = Vector3.Lerp(label.rectTransform.localScale, scale, blend);
        }
    }
    public void OnPointerEnter(PointerEventData data) { hovered = true; }
    public void OnPointerExit(PointerEventData data) { hovered = held = false; }
    public void OnPointerDown(PointerEventData data) { if (data.button == PointerEventData.InputButton.Left && button != null && button.IsInteractable()) held = true; }
    public void OnPointerUp(PointerEventData data) { if (data.button == PointerEventData.InputButton.Left) held = false; }
    public void OnSubmit(BaseEventData data) { if (button != null && button.IsInteractable()) submitUntil = Time.unscaledTime + .14f; }
    void OnDisable()
    {
        if (useInspectorAppearance) return;
        hovered = held = false; submitUntil = 0;
        if (response != null) response.color = Color.clear;
        if (label != null && label.transform != transform) label.rectTransform.localScale = labelScale;
    }
    public static void Apply(Button button)
    {
        if (button == null || button.GetComponent<GridCell>() != null || button.GetComponent<OrderPaperCard>() != null) return;
        if (button.TryGetComponent<UrbanButtonStyle>(out var style) && style.useInspectorAppearance) return;
        // Painéis de cena conservam fonte, cores, sprite e alinhamento definidos no Inspector.
        if (button.GetComponentInParent<EditablePanelView>() != null || button.GetComponentInParent<CenterDashboardView>() != null)
        {
            if (button.GetComponent<UrbanButtonStyle>() == null) button.gameObject.AddComponent<UrbanButtonStyle>();
            return;
        }
        var image = button.targetGraphic as Image;
        if (image != null)
        {
            var theme = UrbanVisualTheme.Current;
            if (theme != null && theme.buttonSurface != null)
            {
                image.sprite = theme.buttonSurface;
                image.type = Image.Type.Sliced;
            }
            bool primary = image.color.g > .65f && image.color.r > .4f;
            image.color = primary ? UrbanLinkPalette.Lime : Surface;
        }
        var colors = UrbanLinkPalette.ButtonStates(button.colors);
        colors.fadeDuration = .1f;
        button.colors = colors;
        button.transition = Selectable.Transition.ColorTint;
        var label = button.GetComponentInChildren<TMP_Text>(true);
        if (label != null)
        {
            UrbanTypography.Apply(label, UrbanTypography.Role.Subtitle);
            label.alignment = TextAlignmentOptions.Center;
            label.characterSpacing = 0;
            label.enableAutoSizing = true;
            bool phaseCard = label.name.StartsWith("TextoFase");
            label.fontSizeMin = phaseCard ? 24 : 16;
            label.fontSizeMax = phaseCard ? 48 : 22;
            label.raycastTarget = false;
        }
        if (button.GetComponent<UrbanButtonStyle>() == null) button.gameObject.AddComponent<UrbanButtonStyle>();
    }
}

