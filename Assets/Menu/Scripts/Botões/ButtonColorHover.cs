using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Altera a cor do componente gráfico ao passar o mouse e restaura a cor original.
/// </summary>
public class ButtonColorHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [Header("Referências")]
    [SerializeField] private Graphic targetGraphic;

    [Header("Cor do Hover")]
    [SerializeField] private Color hoverColor = Color.yellow;

    private Color _originalColor;

    private void Awake()
    {
        if (targetGraphic == null)
        {
            targetGraphic = GetComponent<Graphic>();
        }

        // Salva a cor que já estava configurada na UI
        if (targetGraphic != null)
        {
            _originalColor = targetGraphic.color;
        }
    }

    private void OnEnable()
    {
        ResetColor();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (targetGraphic != null)
        {
            targetGraphic.color = hoverColor;
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        ResetColor();
    }

    private void ResetColor()
    {
        if (targetGraphic != null)
        {
            targetGraphic.color = _originalColor;
        }
    }
}