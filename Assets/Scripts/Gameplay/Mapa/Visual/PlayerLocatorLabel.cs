using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DefaultExecutionOrder(760)]
public sealed class PlayerLocatorLabel : MonoBehaviour
{
    RectTransform plate;
    TMP_Text label;
    Canvas canvas;
    float lastScale;
    GridManager grid;CanvasGroup visibility;
    readonly Vector3[] corners=new Vector3[4];

    public void Configure(TMP_Text text)
    {
        plate = (RectTransform)transform;
        label = text;
        canvas = GetComponentInParent<Canvas>();
        grid=FindAnyObjectByType<GridManager>();visibility=GetComponent<CanvasGroup>()??gameObject.AddComponent<CanvasGroup>();
        GetComponent<Image>().color = UrbanLinkPalette.DarkPurple;
        label.enableAutoSizing = false;
        label.textWrappingMode = TextWrappingModes.NoWrap;
    }

    void LateUpdate()
    {
        if (plate == null || label == null) return;
        var parent = plate.parent;
        var camera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
        var origin = RectTransformUtility.WorldToScreenPoint(camera, parent.position);
        var unit = RectTransformUtility.WorldToScreenPoint(camera, parent.TransformPoint(Vector3.up));
        float scale = Mathf.Max(.01f, Vector2.Distance(origin, unit));
        if (Mathf.Abs(scale - lastScale) >= .001f)
        {
            lastScale = scale;
            plate.sizeDelta = new Vector2(62, 23) / scale;
            label.fontSize = 14 / scale;
            label.rectTransform.offsetMin = new Vector2(5, 1) / scale;
            label.rectTransform.offsetMax = new Vector2(-5, -1) / scale;
        }
        plate.anchorMin=plate.anchorMax=new Vector2(.5f,1);
        plate.pivot=new Vector2(.5f,0);plate.anchoredPosition=new Vector2(0,5)/scale;
        if(Covered(camera))
        {
            plate.anchorMin=plate.anchorMax=new Vector2(.5f,0);
            plate.pivot=new Vector2(.5f,1);plate.anchoredPosition=new Vector2(0,-5)/scale;
        }
        if(visibility!=null)visibility.alpha=grid!=null&&(grid.GetComponent<CenterArrivalSequence>()?.OwnsParking??false)||Covered(camera)?0:1;
    }
    bool Covered(Camera camera)
    {
        if (grid != null && OverlapsBadge(grid.DistributionCenter)) return true;
        var navigation=grid!=null?grid.Navigation:null;if(navigation==null)return false;
        plate.GetWorldCorners(corners);
        foreach(var point in corners)if(navigation.PointCoveredByInterface(RectTransformUtility.WorldToScreenPoint(camera,point)))return true;
        return navigation.PointCoveredByInterface(RectTransformUtility.WorldToScreenPoint(camera,plate.TransformPoint(plate.rect.center)));
    }

    bool OverlapsBadge(GridCell cell)
    {
        var badge = cell != null ? cell.VisibleServiceBadge : null;
        if (badge == null) return false;
        var bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(plate, badge);
        return plate.rect.Overlaps(Rect.MinMaxRect(bounds.min.x - 3, bounds.min.y - 3,
            bounds.max.x + 3, bounds.max.y + 3));
    }
}
