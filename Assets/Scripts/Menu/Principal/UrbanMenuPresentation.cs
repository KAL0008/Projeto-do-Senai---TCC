using UnityEngine;
using UnityEngine.UI;

// Animação local do conteúdo do menu.
public sealed class UrbanMenuPresentation : MonoBehaviour
{
    public CanvasGroup content;
    [SerializeField] Image backdrop;
    float enteredAt;

    void OnEnable()
    {
        enteredAt = Time.unscaledTime;
        if (backdrop != null) backdrop.color = new Color32(232, 221, 249, 255);
    }

    void Update()
    {
        float age = Time.unscaledTime - enteredAt;
        bool reduced = GamePreferences.ReducedEffects;
        if (content != null)
            content.alpha = reduced ? 1 : Mathf.SmoothStep(0, 1, age / .44f);
        if (backdrop != null)
            backdrop.rectTransform.localScale = Vector3.one * (reduced ? 1f : 1.035f - .022f * Mathf.SmoothStep(0, 1, age / 2.6f));
    }
}
