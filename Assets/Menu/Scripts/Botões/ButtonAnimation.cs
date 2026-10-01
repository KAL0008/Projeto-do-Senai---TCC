using UnityEngine;
using UnityEngine.EventSystems;
using TMPro;

/// <summary>
/// Move o conteúdo no eixo X e troca a cor do texto ao passar o mouse.
/// </summary>
public class ButtonAnimation : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [Header("Referências")]
    [SerializeField] private TMP_Text label;
    [SerializeField] private RectTransform content;

    [Header("Cores do texto")]
    [SerializeField] private Color normalColor = new Color32(249, 251, 254, 255);
    [SerializeField] private Color hoverColor = new Color32(254, 249, 240, 255);

    [Header("Movimento")]
    [SerializeField] private float hoverOffsetX = 4f;
    [SerializeField] private float transitionSpeed = 10f;

    private Vector2 _restPos;
    private Vector2 _hoverPos;
    private bool _hovering;

    private void Awake()
    {
        _restPos = content.anchoredPosition;
        _hoverPos = _restPos + new Vector2(hoverOffsetX, 0f);
        label.color = normalColor;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        _hovering = true;
        label.color = hoverColor;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        _hovering = false;
        label.color = normalColor;
    }

    private void Update()
    {
        Vector2 target = _hovering ? _hoverPos : _restPos;

        content.anchoredPosition = Vector2.Lerp(
            content.anchoredPosition,
            target,
            Time.deltaTime * transitionSpeed
        );
    }
}