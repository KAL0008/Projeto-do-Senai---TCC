using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Moves only the visual map container. Grid coordinates and route distances stay unchanged.
[DisallowMultipleComponent, RequireComponent(typeof(RectTransform))]
public sealed class MapNavigation : MonoBehaviour, IInitializePotentialDragHandler,
    IBeginDragHandler, IDragHandler, IEndDragHandler, IScrollHandler
{
    public GridManager grid;
    public CenterPanelManager center;
    public CanvasGroup controls, navigationHint;
    public Button zoomInButton, zoomOutButton, locateButton, overviewButton;
    [Range(1f, 3f)] public float initialZoom = 1.65f;
    [Range(1.5f, 5f)] public float maximumZoom = 3.2f;
    public float wheelSensitivity = .12f;
    [Tooltip("Preenche a janela com a cidade, mesmo ao afastar o zoom.")]
    public bool coverViewport;
    public RectTransform[] interfaceAreas;
    Vector2 focusedPoint;
    bool focusedOrder;
    readonly Vector3[] interfaceCorners=new Vector3[4];
    RectTransform viewport;
    Vector2 focus, focusVelocity, boundsCenter, boundsSize, viewSize, lastPointer;
    float zoom = 1.65f, fitScale = 1f;
    bool initialized, following = true;
    bool sketchDrag;
    int dragEndedFrame = -10;
    public bool IsDragging { get; private set; }
    public bool SuppressMapClick => IsDragging || Time.frameCount <= dragEndedFrame + 1;
    public float Zoom => zoom;
    public Vector2 Focus => focus;
    public bool IsFollowingVehicle => following;
    public bool CanNavigate => initialized && grid != null && grid.HasMap
        && grid.deliveryManager != null && grid.deliveryManager.HasPhaseStarted()
        && !grid.deliveryManager.IsPhaseCompleted() && !GameOptions.BlocksInput
        && (!TrainingSession.Active || FirstDayTraining.AllowsMapNavigation)
        && (center == null || center.centerPanel == null || !center.centerPanel.activeInHierarchy)
        && (grid.deliveryManager.instructionsPanel == null || !grid.deliveryManager.instructionsPanel.activeInHierarchy);

    void Awake()
    {
        viewport = (RectTransform)transform;
        zoom = initialZoom;
        if (zoomInButton != null) zoomInButton.onClick.AddListener(ZoomIn);
        if (zoomOutButton != null) zoomOutButton.onClick.AddListener(ZoomOut);
        if (locateButton != null) locateButton.onClick.AddListener(LocateVehicle);
        if (overviewButton != null) overviewButton.onClick.AddListener(ShowCity);
    }
    void OnDestroy()
    {
        if (zoomInButton != null) zoomInButton.onClick.RemoveListener(ZoomIn);
        if (zoomOutButton != null) zoomOutButton.onClick.RemoveListener(ZoomOut);
        if (locateButton != null) locateButton.onClick.RemoveListener(LocateVehicle);
        if (overviewButton != null) overviewButton.onClick.RemoveListener(ShowCity);
    }
    void OnDisable() => ResetDrag();
    void OnApplicationFocus(bool focused) { if (!focused) ResetDrag(); }
    void ResetDrag()
    {
        if (sketchDrag && grid != null) grid.RouteSketch?.EndStroke();
        sketchDrag = false;
        IsDragging = false;
    }
    void Update()
    {
        bool available = CanNavigate;
        if (controls != null)
        {
            controls.alpha = available ? 1 : 0;
            controls.interactable = controls.blocksRaycasts = available;
        }
        if(navigationHint!=null){navigationHint.alpha=available?1:0;navigationHint.blocksRaycasts=false;}
        if (!available && IsDragging) ResetDrag();
        if (zoomInButton != null) zoomInButton.interactable = zoom < maximumZoom - .01f;
        if (zoomOutButton != null) zoomOutButton.interactable = zoom > 1.01f;
    }
    public void ResetView()
    {
        ResetDrag();
        initialized = false; following = true; focusedOrder=false; focusedPoint=Vector2.zero;
        zoom = Mathf.Clamp(initialZoom, 1, maximumZoom); focusVelocity = Vector2.zero;
    }
    public void ApplyView(RectTransform content, Vector2 mapCenter, Vector2 mapSize,
        Vector2 visibleSize, float fittedScale, Vector2 vehiclePosition, bool moving)
    {
        boundsCenter = mapCenter; boundsSize = mapSize; viewSize = visibleSize;
        fitScale = Mathf.Max(.0001f, fittedScale);
        if(coverViewport && mapSize.x>0 && mapSize.y>0)
            fitScale=Mathf.Max(fitScale,Mathf.Max(visibleSize.x/mapSize.x,visibleSize.y/mapSize.y));
        if (!initialized) { focus = vehiclePosition; initialized = true; }
        if (following && !IsDragging)
        {
            focus = GamePreferences.ReducedEffects ? vehiclePosition
                : Vector2.SmoothDamp(focus, vehiclePosition, ref focusVelocity, .18f,
                    Mathf.Infinity, Mathf.Min(Time.unscaledDeltaTime, .1f));
        }
        if(focusedOrder)focus=focusedPoint;else ClampFocus();
        float scale = fitScale * zoom;
        if(CanNavigate&&!IsDragging&&(following||focusedOrder))AvoidInterface(following?vehiclePosition:focusedPoint,scale);
        content.localScale = new Vector3(scale, scale, 1);
        content.anchoredPosition = -focus * scale;
    }
    void ClampFocus()
    {
        Vector2 halfView = viewSize / (2 * Mathf.Max(.0001f, fitScale * zoom));
        Vector2 extent = Vector2.Max(Vector2.zero, boundsSize * .5f - halfView);
        focus.x = Mathf.Clamp(focus.x, boundsCenter.x - extent.x, boundsCenter.x + extent.x);
        float top=boundsCenter.y+extent.y;
        // Keep the followed vehicle below the floating HUD; the illustrated grass apron fills the edge.
        if(following&&coverViewport&&UrbanVisualTheme.Current!=null&&UrbanVisualTheme.Current.useCityOverhaul)top+=halfView.y*.56f;
        focus.y = Mathf.Clamp(focus.y, boundsCenter.y - extent.y, top);
    }
    bool OverControls(PointerEventData e)
    {
        var target = e.pointerPressRaycast.gameObject != null ? e.pointerPressRaycast.gameObject
            : e.pointerCurrentRaycast.gameObject;
        return controls != null && target != null && target.transform.IsChildOf(controls.transform);
    }
    bool LocalPoint(Vector2 screen, Camera camera, out Vector2 point)
        => RectTransformUtility.ScreenPointToLocalPointInRectangle(viewport != null ? viewport : (RectTransform)transform,
            screen, camera, out point);
    public void OnInitializePotentialDrag(PointerEventData e)
    {
        e.useDragThreshold = grid == null || !grid.DrawingRoute || e.button != PointerEventData.InputButton.Left;
    }
    public void OnBeginDrag(PointerEventData e)
    {
        if (!CanNavigate || OverControls(e) || e.button == PointerEventData.InputButton.Right && !grid.DrawingRoute) return;
        if (!LocalPoint(e.pressPosition, e.pressEventCamera, out lastPointer)) return;
        focusedOrder=false;
        IsDragging = true; following = false; focusVelocity = Vector2.zero;
        sketchDrag=grid.DrawingRoute&&e.button==PointerEventData.InputButton.Left;
        if(sketchDrag)grid.RouteSketch.BeginStroke(e);
        e.eligibleForClick = false;
    }
    public void OnDrag(PointerEventData e)
    {
        if (!IsDragging || !CanNavigate) return;
        if(sketchDrag){grid.RouteSketch.ContinueStroke(e);return;}
        if (!LocalPoint(e.position, e.pressEventCamera, out var point)) return;
        Vector2 previous = focus;
        focus -= (point - lastPointer) / Mathf.Max(.0001f, fitScale * zoom);
        lastPointer = point; ClampFocus(); e.eligibleForClick = false;
        if ((focus - previous).sqrMagnitude > .01f) TrainingSession.Signal("camera.panned");
    }
    public void OnEndDrag(PointerEventData e)
    {
        if (!IsDragging) return;
        if (sketchDrag && grid.RouteSketch != null)
            grid.RouteSketch.ContinueStroke(e);
        ResetDrag(); dragEndedFrame = Time.frameCount; e.eligibleForClick = false;
    }
    public void OnScroll(PointerEventData e)
    {
        if (!CanNavigate || sketchDrag || OverControls(e) || !LocalPoint(e.position, e.enterEventCamera, out var point)) return;
        SetZoom(zoom * Mathf.Exp(Mathf.Clamp(e.scrollDelta.y, -4, 4) * wheelSensitivity), point);
        e.Use();
    }
    void SetZoom(float value, Vector2 anchor, bool retainOrderFocus = false)
    {
        if (!CanNavigate) return;
        float next = Mathf.Clamp(value, 1, maximumZoom);
        if (Mathf.Approximately(next, zoom)) return;
        Vector2 mapPoint = focus + anchor / (fitScale * zoom);
        zoom = next; focus = mapPoint - anchor / (fitScale * zoom);
        following = false;
        if (!retainOrderFocus) focusedOrder = false;
        focusVelocity = Vector2.zero;
        if (!focusedOrder) ClampFocus();
        TrainingSession.Signal("camera.zoomed");
    }
    public void ZoomIn() => SetZoom(zoom * 1.2f, Vector2.zero, retainOrderFocus: true);
    public void ZoomOut() => SetZoom(zoom / 1.2f, Vector2.zero, retainOrderFocus: true);
    public void LocateVehicle()
    {
        if (!CanNavigate) return;
        focusedOrder=false;
        zoom=Mathf.Max(initialZoom,zoom);
        focus = grid.RecoveryVehiclePosition; focusVelocity = Vector2.zero;
        following = true; ClampFocus();
    }
    public void FollowVehicleMovement()
    {
        if(!CanNavigate||IsDragging)return;
        focusedOrder=false;
        following=true;
    }
    public void ShowCity()
    {
        if (!CanNavigate) return;
        focusedOrder=false;
        zoom = 1; focus = boundsCenter; following = false;
        focusVelocity = Vector2.zero; ClampFocus();
    }
    public void FocusCell(GridCell cell)
    {
        if(!CanNavigate||cell==null)return;
        var marker=cell.DeliveryMarkerVisualBounds;
        focusedPoint=((RectTransform)cell.transform).anchoredPosition+(Vector2)cell.transform.InverseTransformPoint(marker.TransformPoint(marker.rect.center));
        focus=focusedPoint;focusedOrder=true;following=false;zoom=Mathf.Max(initialZoom,zoom);focusVelocity=Vector2.zero;
    }
    bool VisibleArea(RectTransform area)
    {
        if(area==null||!area.gameObject.activeInHierarchy)return false;
        foreach(var group in area.GetComponentsInParent<CanvasGroup>())if(group.alpha<.05f)return false;
        return true;
    }
    public bool PointCoveredByInterface(Vector2 screenPoint)
    {
        if(interfaceAreas==null)return false;
        foreach(var area in interfaceAreas)
        {
            if(!VisibleArea(area))continue;
            var c=area.GetComponentInParent<Canvas>();var camera=c!=null&&c.renderMode!=RenderMode.ScreenSpaceOverlay?c.worldCamera:null;
            if(RectTransformUtility.RectangleContainsScreenPoint(area,screenPoint,camera))return true;
        }
        return false;
    }
    void AvoidInterface(Vector2 target,float scale)
    {
        if(interfaceAreas==null||viewport==null)return;
        Vector2 projected=viewport.rect.center+(target-focus)*scale;
        float margin=Mathf.Max(16,grid.cellSize*scale*.32f);
        var viewCanvas=viewport.GetComponentInParent<Canvas>();var camera=viewCanvas!=null&&viewCanvas.renderMode!=RenderMode.ScreenSpaceOverlay?viewCanvas.worldCamera:null;
        foreach(var area in interfaceAreas)
        {
            if(!VisibleArea(area))continue;
            var c=area.GetComponentInParent<Canvas>();var source=c!=null&&c.renderMode!=RenderMode.ScreenSpaceOverlay?c.worldCamera:null;
            area.GetWorldCorners(interfaceCorners);Vector2 min=new Vector2(float.MaxValue,float.MaxValue),max=-min;
            foreach(var corner in interfaceCorners)
            {
                RectTransformUtility.ScreenPointToLocalPointInRectangle(viewport,RectTransformUtility.WorldToScreenPoint(source,corner),camera,out var point);
                min=Vector2.Min(min,point);max=Vector2.Max(max,point);
            }
            min-=Vector2.one*margin;max+=Vector2.one*margin;
            if(projected.x<min.x||projected.x>max.x||projected.y<min.y||projected.y>max.y)continue;
            Vector2[] shifts={new Vector2(min.x-projected.x-1,0),new Vector2(max.x-projected.x+1,0),new Vector2(0,min.y-projected.y-1),new Vector2(0,max.y-projected.y+1)};
            Vector2 best=Vector2.zero;float length=float.MaxValue;
            foreach(var shift in shifts)
            {
                Vector2 candidate=projected+shift;
                if(!viewport.rect.Contains(candidate))continue;
                if(shift.sqrMagnitude<length){best=shift;length=shift.sqrMagnitude;}
            }
            projected+=best;focus-=best/Mathf.Max(.0001f,scale);
        }
    }

}



