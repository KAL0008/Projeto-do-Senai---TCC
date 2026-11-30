using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasRenderer))]
public sealed class GameplayNoticeIllustration : Image
{
    public enum NoticeKind { Rain, Fine }

    NoticeKind kind;
    string noticeKey;
    float age;

    public void Configure(NoticeKind value, string key, bool visible)
    {
        if (kind != value || noticeKey != key || visible && !enabled)
            age = 0;
        kind = value;
        noticeKey = key;

        if (visible)
        {
            sprite = SpriteArt.Get(kind == NoticeKind.Rain ? "notice-rain-outlined" : "notice-fine-outlined");
            preserveAspect = true;
            color = Color.white;
        }

        enabled = visible;
        raycastTarget = false;
        if (!visible)
            rectTransform.localScale = Vector3.one;
    }

    void Update()
    {
        if (Time.timeScale <= 0)
            return;
        age += Time.unscaledDeltaTime;
        float scale = !GamePreferences.ReducedEffects && age < .65f
            ? 1 + .12f * Mathf.Sin(age / .65f * Mathf.PI)
            : 1;
        rectTransform.localScale = Vector3.one * scale;
    }
}
