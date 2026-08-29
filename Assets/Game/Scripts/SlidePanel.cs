using UnityEngine;
using System.Collections;

public class SlidePanel : MonoBehaviour
{
    public RectTransform panel;
    public float hiddenX = -560f;   // posição fora da tela
    public float shownX = 0f;       // posição visível
    public float duration = 0.3f;

    [Header("Seta")]
    public RectTransform arrow;         // referência da seta
    public float closedRotationZ = 0f;  // rotação quando o painel está fechado
    public float openRotationZ = 180f;  // rotação quando o painel está aberto

    private bool isOpen = true;

    public void Toggle()
    {
        StopAllCoroutines();
        float targetX = isOpen ? hiddenX : shownX;
        float targetRotationZ = isOpen ? closedRotationZ : openRotationZ;

        if (arrow != null)
        {
            arrow.localEulerAngles = new Vector3(0f, 0f, targetRotationZ);
        }

        StartCoroutine(Slide(targetX));
        isOpen = !isOpen;
    }

    IEnumerator Slide(float targetX)
    {
        float startX = panel.anchoredPosition.x;
        float t = 0;

        while (t < duration)
        {
            t += Time.deltaTime;
            float lerpT = t / duration;

            float x = Mathf.Lerp(startX, targetX, lerpT);
            panel.anchoredPosition = new Vector2(x, panel.anchoredPosition.y);

            yield return null;
        }

        panel.anchoredPosition = new Vector2(targetX, panel.anchoredPosition.y);
    }
}