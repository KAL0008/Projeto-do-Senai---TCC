using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;
[RequireComponent(typeof(Button))]
public sealed class MenuButtonMotion : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    bool hovered;
    bool pressed;
    Button button;
    UrbanMenuGraphic symbol;
    Color iconColor;
    public float labelSize = 30;
    [SerializeField] bool useInspectorLabel;
    Vector3 restScale;
    void Awake()
    {
        button = GetComponent<Button>();
        restScale = transform.localScale;
        symbol = GetComponentInChildren<UrbanMenuGraphic>();
        if (symbol != null) iconColor = symbol.color;
    }
    void Start()
    {
        var label = GetComponentInChildren<TMP_Text>();
        if (label == null || useInspectorLabel) return;
        label.alignment = TextAlignmentOptions.MidlineLeft;
        label.enableAutoSizing = true;
        label.fontSizeMin = labelSize * .8f;
        label.fontSizeMax = labelSize;
    }
    void Update()
    {
        bool active = button != null && button.IsInteractable();
        if (symbol != null) symbol.color = active ? iconColor : UrbanButtonStyle.Muted;
        float target = active && !GamePreferences.ReducedEffects
            ? pressed ? .984f : hovered ? 1.024f : 1f
            : 1f;
        transform.localScale = Vector3.Lerp(transform.localScale, restScale * target,
            GamePreferences.ReducedEffects ? 1 : 1 - Mathf.Exp(-20 * Time.unscaledDeltaTime));
    }
    public void OnPointerEnter(PointerEventData e) { hovered = true; }
    public void OnPointerExit(PointerEventData e) { hovered = pressed = false; }
    public void OnPointerDown(PointerEventData e) { pressed = e.button == PointerEventData.InputButton.Left; }
    public void OnPointerUp(PointerEventData e) { pressed = false; }
    void OnDisable() { hovered = pressed = false; if (button != null) transform.localScale = restScale; }
}
