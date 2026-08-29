using UnityEngine;
using UnityEngine.EventSystems;
using TMPro;

/// <summary>
/// Versão simples do hover do menu: só move o botão no eixo X e troca a cor do texto.
/// Coloque este script no mesmo objeto que tem o RectTransform a ser movido.
/// </summary>
public class MenuButtonHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [Header("Referências")]
    [SerializeField] private TMP_Text label;
    [SerializeField] private RectTransform content;

    [Header("Cores do texto")]
    [SerializeField] private Color normalColor = UrbanLinkPalette.TextMid;
    [SerializeField] private Color hoverColor = UrbanLinkPalette.TextHi;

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
        content.anchoredPosition = Vector2.Lerp(content.anchoredPosition, target, Time.deltaTime * transitionSpeed);
    }
}