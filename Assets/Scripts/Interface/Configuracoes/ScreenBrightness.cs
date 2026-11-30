using UnityEngine;
using UnityEngine.UI;

internal static class ScreenBrightness
{
    static Image overlay;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    internal static void Apply()
    {
        float delta = GamePreferences.Brightness - 1f;
        if (Mathf.Abs(delta) < .001f)
        {
            if (overlay != null) overlay.gameObject.SetActive(false);
            return;
        }
        if (overlay == null)
        {
            var root = new GameObject("BrilhoDaTela", typeof(RectTransform), typeof(Canvas));
            Object.DontDestroyOnLoad(root);
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = short.MaxValue;
            var layer = new GameObject("Ajuste", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            layer.transform.SetParent(root.transform, false);
            overlay = layer.GetComponent<Image>();
            overlay.raycastTarget = false;
            overlay.rectTransform.anchorMin = Vector2.zero;
            overlay.rectTransform.anchorMax = Vector2.one;
            overlay.rectTransform.offsetMin = overlay.rectTransform.offsetMax = Vector2.zero;
        }
        overlay.color = UrbanLinkPalette.WithAlpha(delta < 0 ? Color.black : Color.white,
            Mathf.Abs(delta) * (delta < 0 ? 1f : .65f));
        overlay.gameObject.SetActive(true);
    }
}
