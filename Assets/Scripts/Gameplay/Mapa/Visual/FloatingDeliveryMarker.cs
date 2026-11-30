using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The house anchors the balloon and determines the delivery lane on the adjacent road.
public sealed class FloatingDeliveryMarker : MonoBehaviour
{
    public GridCell AddressLot { get; private set; }
    public RectTransform Balloon => (RectTransform)transform;
    public RectTransform FocusBounds => focusBounds != null ? focusBounds : Balloon;
    RectTransform focusBounds;
    Image body;
    TMP_Text nextLabel;
    RectTransform nextPlate;
    CanvasGroup nextVisibility;
    readonly Vector3[] plateCorners=new Vector3[4];
    static readonly float[] PlateOffsets={0,.4f,-.4f,.8f,-.8f};
    DeliveryEntranceHighlight entrance;
    GridCell ownerCell;
    GridManager ownerGrid;
    Vector2 restingPosition;
    float cellSize, phase;
    float lastPixelsPerUnit;

    public void Configure(GridCell owner, GridManager grid, TMP_Text number, bool next)
    {
        ownerCell=owner;ownerGrid=grid;
        bool opening = body == null || !gameObject.activeSelf;
        cellSize = ((RectTransform)owner.transform).rect.width;
        if (opening)
        {
            AddressLot = FindAddress(owner, grid);
            if (AddressLot != null) AddressLot.FaceDeliveryRoad(owner);
            restingPosition = AddressLot != null
                ? ((RectTransform)AddressLot.transform).anchoredPosition - ((RectTransform)owner.transform).anchoredPosition
                    + Vector2.up * cellSize * .30f
                : Vector2.up * cellSize;
            phase = owner.row * .43f + owner.column * .71f;
        }
        gameObject.SetActive(true);
        Balloon.anchorMin = Balloon.anchorMax = Vector2.one * .5f;
        Balloon.sizeDelta = Vector2.one * cellSize * (next ? .62f : .56f);
        if (body == null)
        {
            body = Graphic<Image>("Balao");
            body.preserveAspect = true;
            // This image receives the click; Unity forwards it to the owner cell's Button.
            body.raycastTarget = true;
            var plate = Graphic<Image>("FaixaProxima");
            nextPlate = plate.rectTransform;
            nextVisibility=plate.gameObject.AddComponent<CanvasGroup>();
            nextVisibility.interactable=nextVisibility.blocksRaycasts=false;
            nextPlate.anchorMin = nextPlate.anchorMax = new Vector2(.5f, 1f);
            nextPlate.pivot = new Vector2(.5f, 0f);
            plate.color = UrbanLinkPalette.DarkPurple;
            var text = new GameObject("TextoProxima", typeof(RectTransform), typeof(TextMeshProUGUI));
            text.layer = gameObject.layer;
            text.transform.SetParent(nextPlate, false);
            nextLabel = text.GetComponent<TMP_Text>();
            nextLabel.rectTransform.anchorMin = Vector2.zero;
            nextLabel.rectTransform.anchorMax = Vector2.one;
            nextLabel.rectTransform.offsetMin = new Vector2(4f, 0f);
            nextLabel.rectTransform.offsetMax = new Vector2(-4f, 0f);
            if (number != null) nextLabel.font = number.font;
            nextLabel.text = "PRÓXIMA"; nextLabel.color = UrbanLinkPalette.SoftWhite;
            nextLabel.fontStyle = FontStyles.Bold; nextLabel.alignment = TextAlignmentOptions.Center;
            nextLabel.textWrappingMode = TextWrappingModes.NoWrap;
            nextLabel.enableAutoSizing = false;
            nextLabel.raycastTarget = false;
            var focus = new GameObject("AreaDeDestaque", typeof(RectTransform));
            focus.transform.SetParent(transform, false); focus.layer = gameObject.layer;
            focusBounds = focus.GetComponent<RectTransform>();
            var entry=new GameObject("EntradaDaEntrega",typeof(RectTransform),typeof(CanvasRenderer),typeof(DeliveryEntranceHighlight));
            entry.layer=owner.gameObject.layer;entry.transform.SetParent(owner.transform,false);
            entrance=entry.GetComponent<DeliveryEntranceHighlight>();
        }
        var theme = UrbanVisualTheme.Current;
        body.sprite = next && theme.deliveryMarkerActive != null ? theme.deliveryMarkerActive : theme.deliveryMarker;
        nextPlate.gameObject.SetActive(next);
        lastPixelsPerUnit = 0f;
        focusBounds.anchorMin = Vector2.zero;
        focusBounds.anchorMax = Vector2.one;
        focusBounds.offsetMin = focusBounds.offsetMax = Vector2.zero;
        if (number != null)
        {
            if (number.transform.parent != transform) number.transform.SetParent(transform, false);
            FitNumber(number,next);
        }
        if (AddressLot != null)
        {
            Vector2 side = new Vector2(AddressLot.column - ownerCell.column, AddressLot.row - ownerCell.row);
            var rect = entrance.rectTransform;
            rect.anchorMin = rect.anchorMax = Vector2.one * .5f;
            rect.anchoredPosition = side * cellSize * .225f;
            rect.sizeDelta = new Vector2(.66f, .28f) * cellSize;
            rect.localRotation = Quaternion.Euler(0, 0, Mathf.Abs(side.x) > .5f ? 90 : 0);
        }
        entrance.Configure(ownerGrid, ownerCell);
        transform.SetAsLastSibling();
        UpdatePosition();
    }

    public static void FitNumber(TMP_Text number,bool next)
    {
        var rect=number.rectTransform;
        rect.anchorMin=new Vector2(.23f,.55f);
        rect.anchorMax=new Vector2(.77f,.80f);
        rect.offsetMin=rect.offsetMax=Vector2.zero;
        number.fontStyle=FontStyles.Bold;
        number.enableAutoSizing=true;
        number.fontSizeMin=1;
        number.fontSizeMax=Mathf.Min(next?14f:13f,Mathf.Max(1,rect.rect.height*.92f));
        number.textWrappingMode=TextWrappingModes.NoWrap;
        number.overflowMode=TextOverflowModes.Masking;
        number.margin=Vector4.zero;
        number.alignment=TextAlignmentOptions.Center;
        number.outlineWidth=.025f;number.outlineColor=UrbanLinkPalette.DarkPurple;
        number.color=next?Color.white:new Color32(224,218,235,255);
    }

    public void Hide(TMP_Text number)
    {
        if (number != null && number.transform.parent == transform) number.transform.SetParent(transform.parent, false);
        if (entrance != null) entrance.gameObject.SetActive(false);
        AddressLot = null;
        gameObject.SetActive(false);
    }

    void LateUpdate() => UpdatePosition();
    void UpdatePosition()
    {
        float bob = GamePreferences.ReducedEffects ? 0f : Mathf.Sin(Time.time * 1.65f + phase) * cellSize * .035f;
        Balloon.anchoredPosition = restingPosition + Vector2.up * bob;
        if (nextPlate != null && nextPlate.gameObject.activeSelf)
        {
            var canvas = body.canvas;
            var camera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay
                ? canvas.worldCamera : null;
            Vector2 origin = RectTransformUtility.WorldToScreenPoint(camera, Balloon.position);
            Vector2 unit = RectTransformUtility.WorldToScreenPoint(camera, Balloon.TransformPoint(Vector3.up));
            float pixelsPerUnit = Mathf.Max(.01f, Vector2.Distance(origin, unit));
            if (Mathf.Abs(lastPixelsPerUnit - pixelsPerUnit) > .001f)
            {
                lastPixelsPerUnit = pixelsPerUnit;
                nextLabel.fontSize = 16f / pixelsPerUnit;
                nextLabel.outlineWidth=.02f;
                nextLabel.overflowMode=TextOverflowModes.Masking;
                nextLabel.margin=Vector4.zero;
                float padding = 10f / pixelsPerUnit;
                nextLabel.rectTransform.offsetMin = new Vector2(padding, 4f / pixelsPerUnit);
                nextLabel.rectTransform.offsetMax = new Vector2(-padding, -4f / pixelsPerUnit);
                nextPlate.sizeDelta = new Vector2(Mathf.Max(100f / pixelsPerUnit, nextLabel.preferredWidth + padding * 2f), 30f / pixelsPerUnit);
            }
            PlaceNextPlate(camera,pixelsPerUnit);
        }
        if(entrance!=null)
        {
            var selected=ownerGrid!=null?ownerGrid.SelectedDestination:null;
            bool selectedDelivery=selected!=null&&selected.cellType==GridCell.CellType.Destination;
            bool visible = AddressLot != null && ownerCell != null &&
                (selectedDelivery ? selected == ownerCell : ownerCell.IsNextDelivery);
            if(entrance.gameObject.activeSelf!=visible)entrance.gameObject.SetActive(visible);
        }
    }

    void PlaceNextPlate(Camera camera,float scale)
    {
        bool visible=false;
        foreach(float offset in PlateOffsets)
        {
            nextPlate.anchoredPosition=new Vector2(nextPlate.sizeDelta.x*offset,6f/scale);
            if(!NextPlateCovered(camera)){visible=true;break;}
        }
        if(nextVisibility!=null)nextVisibility.alpha=visible?1:0;
    }

    bool NextPlateCovered(Camera camera)
    {
        float width=camera!=null?camera.pixelWidth:Screen.width;
        float height=camera!=null?camera.pixelHeight:Screen.height;
        bool Covered(Vector3 point)
        {
            Vector2 p=RectTransformUtility.WorldToScreenPoint(camera,point);
            return p.x<4||p.y<4||p.x>width-4||p.y>height-4||
                (ownerGrid!=null&&ownerGrid.Navigation!=null&&ownerGrid.Navigation.PointCoveredByInterface(p));
        }
        nextPlate.GetWorldCorners(plateCorners);
        for(int i=0;i<4;i++)
            if(Covered(plateCorners[i])||Covered((plateCorners[i]+plateCorners[(i+1)%4])*.5f))return true;
        return Covered(nextPlate.TransformPoint(nextPlate.rect.center));
    }

    public static GridCell FindAddress(GridCell owner, GridManager grid)
    {
        if (grid == null) return null;
        GridCell best = null; float bestScore = float.PositiveInfinity;
        for (int r = 0; r < grid.rows; r++) for (int c = 0; c < grid.columns; c++)
        {
            var lot = grid.GetCell(r, c);
            // Use the visible front-facing entrance, rather than an entrance hidden behind a roof.
            if (lot == null || !lot.HasResidentialAddress || r!=owner.row+1 || c!=owner.column) continue;
            int dx=c-owner.column, dy=r-owner.row;
            var approach=grid.GetCell(owner.row-dx,owner.column+dy);
            var departure=grid.GetCell(owner.row+dx,owner.column-dy);
            if(approach==null || !approach.IsWalkable() || approach.ServiceEntrance!=null ||
                departure==null || !departure.IsWalkable() || departure.ServiceEntrance!=null) continue;
            bool reserved = false;
            foreach (var other in grid.GetPendingDestinations())
                if (other != owner && other.DeliveryAddressLot == lot) { reserved = true; break; }
            if (reserved) continue;
            float score = Mathf.Abs(r - owner.row) + Mathf.Abs(c - owner.column);
            // Prefer an interior address so the label does not get clipped at the map edge.
            if (r == 0 || c == 0 || r == grid.rows - 1 || c == grid.columns - 1) score += 1.5f;
            if (score < bestScore) { bestScore = score; best = lot; }
        }
        return best;
    }

    T Graphic<T>(string name) where T : MaskableGraphic
    {
        var obj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer));
        obj.layer = gameObject.layer; obj.transform.SetParent(transform, false);
        var rect = obj.GetComponent<RectTransform>(); rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        var graphic = obj.AddComponent<T>(); graphic.raycastTarget = false; return graphic;
    }
}

public sealed class DeliveryEntranceHighlight : Image
{
    GridManager grid;
    GridCell owner;

    public void Configure(GridManager manager, GridCell target)
    {
        grid = manager;
        owner = target;
        sprite = UrbanVisualTheme.Current.focusRing;
        raycastTarget = false;
    }

    void LateUpdate()
    {
        color = grid != null && grid.CanHandOverDelivery && grid.VehicleCell == owner
            ? UrbanLinkPalette.Lime
            : UrbanLinkPalette.SoftWhite;
    }
}




