using UnityEngine;
using UnityEngine.UI;

public class MapArrivalFeedback : Image
{
    float elapsed;
    const float Duration = 1.25f;
    bool reduced;
    SpriteParts parts;

    public bool IsDelivery { get; private set; }
    public bool IsVisible => gameObject.activeSelf && elapsed < Duration;

    protected override void Awake()
    {
        base.Awake();
        // The root image is always transparent; assign it once rather than dirtying
        // the UI Graphic on every animation frame.
        sprite = SpriteArt.Get("clear");
        raycastTarget = false;
    }

    public void Show(bool delivered)
    {
        IsDelivery = delivered;
        elapsed = 0f;
        reduced = GamePreferences.ReducedEffects;
        raycastTarget = false;
        gameObject.SetActive(true);
    }

    void Update()
    {
        elapsed += Time.unscaledDeltaTime;
        if (elapsed >= Duration) gameObject.SetActive(false);
    }

    void LateUpdate()
    {
        if (!IsVisible)
        {
            HideParts();
            return;
        }

        var theme = UrbanVisualTheme.Current;
        if (theme == null)
        {
            HideParts();
            return;
        }

        parts ??= new SpriteParts(rectTransform);
        parts.Begin();

        float progress = elapsed / Duration;
        float opacity = reduced ? 1f : 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.65f, 1f, progress));
        float pop = reduced ? 1f : Mathf.Lerp(.88f, 1f, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(progress / .18f)));
        float side = Mathf.Min(rectTransform.rect.width, rectTransform.rect.height);
        Vector2 offset = IsDelivery ? new Vector2(.52f, .35f) : new Vector2(0f, .55f);
        Vector2 center = rectTransform.rect.center + offset * side;
        float extent = side * .42f * pop;
        Sprite icon = IsDelivery ? theme.arrivalCheck : theme.arrivalParking;

        parts.Put(icon, new Rect(center - Vector2.one * extent * .5f, Vector2.one * extent),
            new Color(1f, 1f, 1f, opacity));
        parts.End();
    }

    void HideParts()
    {
        if (parts == null) return;
        parts.Begin();
        parts.End();
    }
}
