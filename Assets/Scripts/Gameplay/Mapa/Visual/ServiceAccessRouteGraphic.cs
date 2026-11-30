using UnityEngine;
using UnityEngine.UI;

public sealed class ServiceAccessRouteGraphic : Image
{
    Rect lot;
    float cellWidth;
    SpriteParts parts;

    public void ConfigureSelection(Rect bounds, bool visible, float size)
    {
        lot = bounds;
        cellWidth = size;
        enabled = visible;
    }

    void LateUpdate()
    {
        sprite = SpriteArt.Get("clear");
        parts ??= new SpriteParts(rectTransform);
        parts.Begin();
        float inset = cellWidth * .035f;
        parts.Frame(Rect.MinMaxRect(lot.xMin + inset, lot.yMin + inset, lot.xMax - inset, lot.yMax - inset),
            cellWidth * .025f, Color.white);
        parts.End();
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        if (parts == null) return;
        parts.Begin();
        parts.End();
    }
}
