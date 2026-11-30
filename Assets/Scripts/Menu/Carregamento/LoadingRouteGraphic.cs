using UnityEngine;
using UnityEngine.UI;

public sealed class LoadingRouteGraphic : Image
{
    [SerializeField] Sprite illustration;
    [SerializeField] Image progressFill;

    protected override void Awake()
    {
        base.Awake();
        sprite = illustration;
        raycastTarget = false;
    }

    public void SetProgress(float value)
    {
        if (progressFill == null) return;
        progressFill.color = UrbanLinkPalette.Lime;
        progressFill.fillAmount = Mathf.Clamp01(value);
    }
}
