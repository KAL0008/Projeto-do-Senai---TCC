using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class DeliveryLoadingView : MonoBehaviour
{
    [SerializeField] CanvasGroup content, header, city, route, caption;
    [SerializeField] Image backdrop;
    [SerializeField] TMP_Text percentage, status, phase;
    [SerializeField] RectTransform mascot;
    [SerializeField] LoadingRouteGraphic routeGraphic;
    [SerializeField] LoadingCourierGraphic courier;
    [SerializeField] LoadingParallaxLayer[] layers;
    [SerializeField, Min(0)] float minimumLoadingSeconds = .65f;
    [SerializeField, Min(2)] float messageSeconds = 3.8f;
    [SerializeField] string[] messages =
    {
        "Tudo pronto para mais uma entrega?",
        "Dê uma olhada no trânsito antes de sair.",
        "Uma carga bem planejada poupa tempo na rua.",
        "Lembre-se de reservar energia para voltar ao Centro."
    };

    float targetProgress, displayedProgress, progressVelocity, age, completionAge;
    int lastPercentage;
    Vector2 mascotOrigin, captionOrigin;
    string loadingMessage;
    bool finishing, activating;
    public float MinimumLoadingSeconds => minimumLoadingSeconds;
    public float DisplayedProgress => displayedProgress;
    public bool IsDeliveryComplete => displayedProgress >= 1 &&
        (GamePreferences.ReducedEffects || completionAge >= .28f);

    void Awake()
    {
        mascotOrigin = mascot.anchoredPosition;
        captionOrigin = ((RectTransform)caption.transform).anchoredPosition;
    }

    public void Begin(string sceneName)
    {
        gameObject.SetActive(true);
        targetProgress = displayedProgress = progressVelocity = age = completionAge = 0;
        lastPercentage = -1;
        finishing = activating = false;
        SetOpacity(1);
        loadingMessage = System.IO.Path.GetFileNameWithoutExtension(sceneName) switch
        {
            "Tutorial" => "Preparando o treinamento…",
            "Game" when PhaseProgress.FreePlaySelected => "Preparando o modo livre…",
            "Game" => "Preparando a fase " + PhaseProgress.SelectedPhase.ToString("00") + "…",
            "SelecionarFases" => "Abrindo a central de operações…",
            _ => "Voltando ao menu…"
        };
        phase.text = loadingMessage;
        Canvas.ForceUpdateCanvases();
        foreach (var layer in layers)
            if (layer != null) layer.ResetPosition();
        courier.ResetAnimation();
        Refresh();
    }

    public void PrepareActivation()
    {
        activating = true;
        phase.text = "Finalizando a operação…";
    }

    public void SetProgress(float value)
    {
        if (float.IsNaN(value) || float.IsInfinity(value)) return;
        targetProgress = Mathf.Max(targetProgress, Mathf.Clamp01(value));
        if (GamePreferences.ReducedEffects)
        {
            displayedProgress = targetProgress;
            Refresh();
        }
    }

    void Update()
    {
        if (finishing) return;
        float dt = Time.unscaledDeltaTime;
        age += dt;
        displayedProgress = GamePreferences.ReducedEffects ? targetProgress :
            Mathf.Clamp(Mathf.SmoothDamp(displayedProgress, targetProgress, ref progressVelocity,
                .12f, Mathf.Infinity, dt), displayedProgress, targetProgress);
        if (targetProgress - displayedProgress < .001f) displayedProgress = targetProgress;
        if (displayedProgress >= 1) completionAge += dt;
        Refresh();
    }

    void Refresh()
    {
        bool reduced = GamePreferences.ReducedEffects;
        bool completed = displayedProgress >= 1;
        float entrance = reduced ? 1 : Mathf.SmoothStep(0, 1, age / .32f);
        header.alpha = entrance;
        city.alpha = reduced ? 1 : Mathf.SmoothStep(.55f, 1, age / .28f);
        route.alpha = entrance;

        int value = Mathf.FloorToInt(displayedProgress * 100);
        if (lastPercentage != value)
        {
            lastPercentage = value;
            percentage.SetText("{0:0}%", value);
            if (completed) phase.text = "Operação pronta";
            else if (!activating) phase.text = loadingMessage;
        }
        routeGraphic.SetProgress(displayedProgress);
        courier.SetCompleted(completed);
        courier.SetTravelProgress(displayedProgress);

        float celebration = completed && !reduced
            ? Mathf.Sin(Mathf.PI * Mathf.Clamp01(completionAge / .28f)) * 11 : 0;
        float bob = reduced ? 0 : Mathf.Sin(age * 2.5f) * 3;
        mascot.anchoredPosition = mascotOrigin + Vector2.up * (bob + celebration - (1 - entrance) * 12);
        ((RectTransform)caption.transform).anchoredPosition = captionOrigin - Vector2.right * ((1 - entrance) * 12);

        float duration = Mathf.Max(2, messageSeconds);
        float part = Mathf.Repeat(age, duration);
        int index = messages != null && messages.Length > 0 ? (int)(age / duration) % messages.Length : -1;
        status.text = completed ? "Partiu entregar!" : index >= 0 ? messages[index] : "Vamos preparar a próxima entrega.";
        caption.alpha = completed || reduced ? 1 :
            Mathf.Min(entrance, Mathf.Clamp01(Mathf.Min(part, duration - part) / .23f));
    }

    public IEnumerator Finish()
    {
        finishing = true;
        if (!GamePreferences.ReducedEffects)
        {
            float elapsed = 0;
            while (elapsed < .20f)
            {
                elapsed += Time.unscaledDeltaTime;
                SetOpacity(1 - Mathf.SmoothStep(0, 1, elapsed / .20f));
                yield return null;
            }
        }
        SetOpacity(0);
    }

    void SetOpacity(float alpha)
    {
        content.alpha = alpha;
        var color = backdrop.color;
        color.a = alpha;
        backdrop.color = color;
    }
}
