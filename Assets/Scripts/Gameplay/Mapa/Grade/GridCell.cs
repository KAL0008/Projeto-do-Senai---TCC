using UnityEngine;
using UnityEngine.UI;
using TMPro;

[RequireComponent(typeof(Image), typeof(Button))]
public class GridCell : MonoBehaviour, UnityEngine.EventSystems.IPointerClickHandler
{
    public GridCell ServiceOwner { get; set; }
    public GridCell ServiceEntrance { get; set; }
    private Vector2 lotMin;
    private bool enlargedLot;
    private Image lotGround;
    private Image serviceDriveway;
    private ServiceAccessRouteGraphic serviceRoute;
    public Vector2 ServiceParkingOffset
    {
        get
        {
            float size=((RectTransform)transform).rect.width;
            Vector2 center=enlargedLot ? (lotMin+Vector2.one*.5f)*size : Vector2.zero;
            // Stop on the painted driveway axis: no lateral parking manoeuvre.
            float stop=IsFuelStation() ? .38f : IsWorkshop() ? .72f : .68f;
            if(IsFuelStation()&&EntranceTurns==2&&UrbanVisualTheme.Current!=null&&UrbanVisualTheme.Current.useCityOverhaul)stop=.78f;
            Vector2 parking = Vector2.down * stop;
            return center+(Vector2)(Quaternion.Euler(0,0,EntranceTurns*90f)*parking)*size;
        }
    }
    public RectTransform ServiceVisualBounds => detailArtwork!=null ? detailArtwork.rectTransform : (RectTransform)transform;
    public RectTransform VisibleServiceBadge => serviceBadge != null && serviceBadge.isActiveAndEnabled
        ? serviceBadge.rectTransform : null;
    Vector2 ServiceLotCenter => ((RectTransform)transform).anchoredPosition + (enlargedLot ? (lotMin+Vector2.one*.5f)*((RectTransform)transform).rect.width : Vector2.zero);
    public Vector2 ServiceParkingPosition => ((RectTransform)transform).anchoredPosition+ServiceParkingOffset;
    public Vector2 ServiceRoadGate
    {
        get
        {
            Vector2 outward=Quaternion.Euler(0,0,EntranceTurns*90f)*Vector2.down;
            Vector2 road=((RectTransform)ServiceEntrance.transform).anchoredPosition;
            return ServiceLotCenter+outward*Vector2.Dot(road-ServiceLotCenter,outward);
        }
    }
    public void SetServiceFootprint(int minRow, int minColumn)
    {
        lotMin = new Vector2(minColumn-column, minRow-row); enlargedLot = true; UpdateVisual();
    }
    public int row;
    public int column;
    public enum CellType
    {
        Empty = 0, Road = 1, Origin = 2, Destination = 3, Workshop = 4,
        DistributionCenter = 5, Congested = 7, Blocked = 8, FuelStation = 9, TrafficAccess = 10, ServiceGround = 11
    }
    public CellType cellType = CellType.Empty;
    public CellType baseCellType = CellType.Empty;
    [Header("Interface")]
    public TMP_Text cellLabel;
    private Button button;
    private GridManager gridManager;
    public GridManager Owner=>gridManager;
    private GridCellArtwork artwork;
    private MapDetailArtwork detailArtwork;
    private GridCellArtwork detailMarkers;
    private Image serviceBadge;

    private bool isSelected;
    private bool isNextDelivery;
    private FloatingDeliveryMarker deliveryMarker;
    public GridCell DeliveryAddressLot => deliveryMarker != null ? deliveryMarker.AddressLot : null;
    public Vector2 DeliveryHeading => DeliveryAddressLot == null ? Vector2.zero
        : new Vector2(-(DeliveryAddressLot.row-row), DeliveryAddressLot.column-column);
    public void FaceDeliveryRoad(GridCell road)
    {
        if(artwork==null || road==null)return;
        artwork.SetDeliveryFront(road.row<row?0:road.column>column?1:road.row>row?2:3);
    }
    public RectTransform DeliveryMarkerVisualBounds => deliveryMarker != null && deliveryMarker.gameObject.activeSelf
        ? deliveryMarker.FocusBounds : (RectTransform)transform;
    public bool HasResidentialAddress => baseCellType == CellType.Empty && ServiceOwner == null && artwork != null && artwork.HasResidentialArtwork;
    public bool HasCommercialArtwork => artwork!=null&&artwork.HasCommercialArtwork;
    public bool HasUrbanPavement => baseCellType==CellType.Empty&&artwork!=null&&artwork.HasUrbanPavement;
    public bool IsCourtyardAccess => baseCellType==CellType.Empty&&artwork!=null&&artwork.IsCourtyardAccess;
    public bool IsCourtyardBuilding => baseCellType==CellType.Empty&&artwork!=null&&artwork.IsCourtyardBuilding;
    public bool IsNextDelivery => isNextDelivery;
    public void SetNextDelivery(bool value) { if(isNextDelivery==value)return;isNextDelivery=value;UpdateVisual(); }

    private int restingSibling;
    private bool north, east, south, west;
    private int deliveryNumber;
    private int planningPosition;
    public int DeliveryNumber => deliveryNumber;
    public int EntranceTurns => ServiceEntrance != null
        ? ServiceEntrance.row < row ? 0 : ServiceEntrance.column > column ? 1 : ServiceEntrance.row > row ? 2 : 3
        : artwork != null ? artwork.EntranceQuarterTurns : 0;
    private int trafficLevel;
    public int TrafficLevel => trafficLevel;
    public void SetTrafficLevel(int value) { value = Mathf.Clamp(value, 0, 4); if (trafficLevel == value) return; trafficLevel = value; UpdateVisual(); }
    public string MapLabel => cellType == CellType.Destination ? "Entrega " + deliveryNumber
        : IsDistributionCenter() ? "Centro" : IsWorkshop() ? "Oficina" : IsFuelStation() ? "Posto" : "Rua selecionada";

    void Awake()
    {
        Image background = GetComponent<Image>();
        background.color = Color.clear;
        background.raycastTarget = true;
        button = GetComponent<Button>();
        button.transition = Selectable.Transition.None;
        button.onClick.AddListener(OnCellClicked);
        gridManager = FindAnyObjectByType<GridManager>();

        GameObject visual = new GameObject("VisualCelula", typeof(RectTransform),
            typeof(CanvasRenderer), typeof(GridCellArtwork));
        visual.transform.SetParent(transform, false);
        visual.transform.SetAsFirstSibling();
        RectTransform rect = visual.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        artwork = visual.GetComponent<GridCellArtwork>();
        artwork.raycastTarget = false;
        if (cellLabel != null)
        {
            cellLabel.raycastTarget = false;
            cellLabel.enableAutoSizing = true;
            cellLabel.fontSizeMin = 5;
            cellLabel.fontSizeMax = 10;
            cellLabel.alignment = TextAlignmentOptions.Center;
            cellLabel.color = Color.white;
        }
        UpdateVisual();
    }

    void OnDestroy()
    {
        if (button != null) button.onClick.RemoveListener(OnCellClicked);
        if (serviceBadge != null && serviceBadge.transform.parent != transform) Destroy(serviceBadge.gameObject);
    }

    void OnCellClicked()
    {
        if (gridManager != null && gridManager.Navigation != null && gridManager.Navigation.SuppressMapClick) return;
        if (gridManager != null && gridManager.DrawingRoute) return;
        if (gridManager != null) gridManager.SelectCell(ServiceOwner != null ? ServiceOwner : this);
    }

    public void OnPointerClick(UnityEngine.EventSystems.PointerEventData data)
    {
        if (data.button != UnityEngine.EventSystems.PointerEventData.InputButton.Left ||
            gridManager == null || !gridManager.DrawingRoute || gridManager.Navigation == null || gridManager.Navigation.SuppressMapClick) return;
        gridManager.RouteSketch.AppendClick(ServiceOwner != null ? ServiceOwner : this, data);
    }

    // Conexoes geometricas: bloqueios continuam desenhados sobre uma rua.
    public void ConfigureRoadVisual(bool up, bool right, bool down, bool left)
    {
        if (ServiceEntrance != null)
        {
            up=ServiceEntrance.row>row; right=ServiceEntrance.column>column;
            down=ServiceEntrance.row<row; left=ServiceEntrance.column<column;
        }
        north = up; east = right; south = down; west = left;
        UpdateVisual();
    }
    public void SetBaseType(CellType type) { if (type != CellType.Road && type != CellType.Congested) trafficLevel = 0; baseCellType = cellType = type; UpdateVisual(); }
    public void SetTemporaryType(CellType type) { cellType = type; UpdateVisual(); }
    public void RestoreBaseType() { cellType = baseCellType; deliveryNumber = 0; planningPosition=0; isNextDelivery = false; UpdateVisual(); }
    public void SetPlanningPosition(int position)
    {position=Mathf.Max(0,position);if(planningPosition==position)return;planningPosition=position;UpdateVisual();}
    public int PlanningPosition => planningPosition;
    public void SetDeliveryNumber(int number) { deliveryNumber = Mathf.Max(0, number); UpdateVisual(); }
    public void SetType(CellType type) { SetTemporaryType(type); }
    public bool IsCongested() { return baseCellType == CellType.Congested || baseCellType == CellType.Road && trafficLevel >= 2; }
    public bool IsFuelStation() { return baseCellType == CellType.FuelStation; }
    public bool IsWorkshop() { return baseCellType == CellType.Workshop; }
    public bool IsDistributionCenter() { return baseCellType == CellType.DistributionCenter; }
    public bool IsBlocked() { return baseCellType == CellType.Blocked; }
    public bool IsWalkable()
    {
        return baseCellType == CellType.Road || IsWorkshop() || IsFuelStation()
            || IsDistributionCenter() || IsCongested();
    }
    public void Select()
    {
        if (!isSelected) restingSibling = transform.GetSiblingIndex();
        isSelected = true; transform.SetAsLastSibling();
        if (gridManager != null) gridManager.KeepDeliveryVisible();
        UpdateVisual();
    }
    public void Deselect()
    {
        if (isSelected) transform.SetSiblingIndex(restingSibling);
        isSelected = false; UpdateVisual();
    }
    public void UpdateVisual()
    {
        if (artwork != null)
        {
            artwork.enabled = baseCellType != CellType.ServiceGround;
            artwork.SetIllustrated(true);
            artwork.SetCityDistrict(gridManager!=null&&gridManager.UsesCityDistricts,
                gridManager!=null?gridManager.rows/2:0,gridManager!=null?gridManager.columns/2:0);
            artwork.Configure(row, column, baseCellType, cellType,
                north, east, south, west, isSelected);
            bool hasDetails = MapDetailArtwork.HasSprite(baseCellType);
            if (hasDetails && (detailArtwork == null || detailMarkers == null))
            {
                if (detailArtwork == null) detailArtwork = CreateDetailLayer<MapDetailArtwork>("SpritesDoMapa");
                if (detailMarkers == null) detailMarkers = CreateDetailLayer<GridCellArtwork>("MarcadoresSobreSprites");
                detailMarkers.SetOverlayMode();
                // A etiqueta continua acima das ilustrações e das rotas.
                if (cellLabel != null) cellLabel.transform.SetAsLastSibling();
            }
            if (detailArtwork != null && enlargedLot)
            {
                if (lotGround == null)
                {
                    lotGround = CreateDetailLayer<Image>("TerrenoDoServico");
                    lotGround.color = LotGroundPalette.GrassColor;
                    lotGround.raycastTarget = false;
                    lotGround.transform.SetSiblingIndex(detailArtwork.transform.GetSiblingIndex());
                }
                if (serviceDriveway == null)
                {
                    serviceDriveway = CreateDetailLayer<Image>("EntradaPavimentada");
                    serviceDriveway.color = new Color32(181,186,176,255);
                    serviceDriveway.raycastTarget = false;
                }
                if(UrbanVisualTheme.Current!=null&&UrbanVisualTheme.Current.useCityOverhaul){lotGround.sprite=UrbanVisualTheme.Current.cityConcrete;lotGround.color=Color.white;CityPavementUv.Apply(lotGround);}
                bool illustrated=UrbanVisualTheme.Current!=null&&UrbanVisualTheme.Current.useCityOverhaul;
                serviceDriveway.gameObject.SetActive(illustrated);
                if(illustrated)
                {
                    serviceDriveway.sprite=UrbanVisualTheme.Current.cityConcrete;
                    serviceDriveway.color=Color.white;CityPavementUv.Apply(serviceDriveway);
                }
                serviceDriveway.transform.SetSiblingIndex(lotGround.transform.GetSiblingIndex() + 1);
                var cellRect = ((RectTransform)transform).rect;
                var drivewayRect = serviceDriveway.rectTransform;
                drivewayRect.anchorMin = drivewayRect.anchorMax = Vector2.one * .5f;
                Vector2 inward=(ServiceParkingPosition-ServiceRoadGate).normalized;
                float sidewalkInnerEdge = PedestrianNetwork.SidewalkCenter + PedestrianNetwork.SidewalkWidth * .5f;
                Vector2 roadEdge = ServiceRoadGate + inward * cellRect.width * sidewalkInnerEdge;
                Vector2 parking=ServiceParkingPosition;
                Vector2 connection=parking-roadEdge;
                drivewayRect.sizeDelta = new Vector2(cellRect.width * .32f, connection.magnitude);
                drivewayRect.anchoredPosition=(roadEdge+parking)*.5f-((RectTransform)transform).anchoredPosition;
                drivewayRect.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(connection.y,connection.x)*Mathf.Rad2Deg-90f);
                lotGround.rectTransform.anchorMin = lotMin;
                lotGround.rectTransform.anchorMax = lotMin + Vector2.one * 2;
                lotGround.rectTransform.offsetMin = lotGround.rectTransform.offsetMax = Vector2.zero;
                detailArtwork.rectTransform.anchorMin = lotMin;
                detailArtwork.rectTransform.anchorMax = lotMin + Vector2.one * 2;
                detailArtwork.rectTransform.offsetMin = detailArtwork.rectTransform.offsetMax = Vector2.zero;
            }
            if (detailArtwork != null)
            {
                detailArtwork.gameObject.SetActive(hasDetails);
                detailMarkers.gameObject.SetActive(hasDetails);
                if (hasDetails)
                {
                    int spriteTurns = baseCellType == CellType.Blocked
                        ? ((east || west) && !(north || south) ? 1 : 0) : EntranceTurns;
                    detailArtwork.Configure(baseCellType, spriteTurns);
                    detailMarkers.Configure(row, column, baseCellType, cellType,
                        north, east, south, west, isSelected);
                }
            }
        }
        if (ServiceEntrance != null)
        {
            if (serviceRoute == null) serviceRoute=CreateDetailLayer<ServiceAccessRouteGraphic>("SelecaoDoLote");
            float size=((RectTransform)transform).rect.width;
            serviceRoute.ConfigureSelection(new Rect((lotMin-Vector2.one*.5f)*size,Vector2.one*size*2),isSelected&&enlargedLot,size);
        }
        UpdateMapIcons();
        UpdateDeliveryToken();
        if (cellLabel == null) return;
        bool destination = cellType == CellType.Destination;
        bool service = IsWorkshop() || IsFuelStation() || IsDistributionCenter();
        if (service && !destination)
        {
            RectTransform labelRect = cellLabel.rectTransform;
            labelRect.anchorMin = destination ? new Vector2(.22f, .57f) : new Vector2(.06f, .68f);
            labelRect.anchorMax = destination ? new Vector2(.78f, .86f) : new Vector2(.36f, .98f);
            labelRect.offsetMin = labelRect.offsetMax = Vector2.zero;
            cellLabel.fontSizeMin = 8f;
            cellLabel.fontSizeMax = destination ? (isNextDelivery ? 16f : 15f) : 17f;
            cellLabel.fontStyle = FontStyles.Bold;
            cellLabel.color = destination && !isNextDelivery ? new Color32(224,218,235,220) : Color.white;
        }
        cellLabel.text = destination ? (planningPosition>0?planningPosition.ToString():deliveryNumber > 0 ? deliveryNumber.ToString() : "!")
            : "";
        if(destination)FloatingDeliveryMarker.FitNumber(cellLabel,isNextDelivery);
    }

    void UpdateMapIcons()
    {
        var theme=UrbanVisualTheme.Current;if(theme==null)return;
        bool service=IsDistributionCenter()||IsFuelStation()||IsWorkshop();
        var serviceType = IsDistributionCenter() ? CellType.DistributionCenter
            : IsWorkshop() ? CellType.Workshop : IsFuelStation() ? CellType.FuelStation : CellType.Empty;
        Sprite badge = gridManager != null ? gridManager.MapServiceIcon(serviceType, theme)
            : IsDistributionCenter() ? theme.serviceMarker : IsWorkshop() ? theme.workshopMarker : theme.fuelMarker;
        bool visible = service && badge != null;
        if (visible)
        {
            var layer = gridManager != null ? gridManager.ServiceMarkerLayer : null;
            string markerKey = "Servico_" + row + "_" + column;
            if (serviceBadge == null && layer != null)
            {
                var previous = layer.Find(markerKey);
                if (previous != null) serviceBadge = previous.GetComponent<Image>();
            }
            serviceBadge = CreateDetailLayer<Image>("IndicadorDoServico", serviceBadge);
            serviceBadge.preserveAspect = true;
            serviceBadge.raycastTarget = false;
            // Outline renders four copies of the entire sprite, including its
            // rounded frame. The authored badge already has a visible border.
            foreach (var outline in serviceBadge.GetComponents<Outline>())
            {
                outline.enabled = false;
                if (Application.isPlaying) Destroy(outline);
                else DestroyImmediate(outline);
            }
            var rect = serviceBadge.rectTransform;
            if (layer != null && rect.parent != layer)
            {
                rect.SetParent(layer, false);
                rect.name = markerKey;
                rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one * .5f;
            }
            serviceBadge.sprite = badge;
            serviceBadge.color = isSelected ? Color.white : new Color(.94f, .94f, .94f);
            if (layer == null)
            {
                rect.anchorMin = rect.anchorMax = ServiceBadgeAnchor;
                rect.sizeDelta = ((RectTransform)transform).rect.size * .64f;
            }
        }
        if (serviceBadge != null && serviceBadge.gameObject.activeSelf != visible)
            serviceBadge.gameObject.SetActive(visible);
        if(cellLabel!=null)cellLabel.transform.SetAsLastSibling();
    }

    Vector2 ServiceBadgeAnchor => enlargedLot ? lotMin + new Vector2(.35f, 1.64f) : new Vector2(.25f, .82f);

    internal void PositionServiceBadge(Rect viewport)
    {
        if (serviceBadge == null || serviceBadge.sprite == null) return;
        var cellRect = (RectTransform)transform;
        var markerRect = serviceBadge.rectTransform;
        Vector2 localPoint = cellRect.rect.min + Vector2.Scale(ServiceBadgeAnchor, cellRect.rect.size);
        Vector2 anchor = markerRect.parent.InverseTransformPoint(cellRect.TransformPoint(localPoint));
        // Clamp the badge while the spot it marks is visible. Off-screen lots
        // remain available through the existing map locator.
        bool visible = viewport.Contains(anchor);
        if (serviceBadge.gameObject.activeSelf != visible) serviceBadge.gameObject.SetActive(visible);
        if (!visible) return;
        Vector3 worldWidth = cellRect.TransformVector(Vector3.right * cellRect.rect.width * .64f);
        float naturalSize = markerRect.parent.InverseTransformVector(worldWidth).magnitude;
        float size = Mathf.Min(naturalSize, Mathf.Min(viewport.width, viewport.height));
        float inset = size * .5f;
        markerRect.sizeDelta = Vector2.one * size;
        markerRect.anchoredPosition = new Vector2(
            Mathf.Clamp(anchor.x, viewport.xMin + inset, viewport.xMax - inset),
            Mathf.Clamp(anchor.y, viewport.yMin + inset, viewport.yMax - inset));
    }

    void UpdateDeliveryToken()
    {
        var theme = UrbanVisualTheme.Current;
        bool visible = cellType == CellType.Destination && theme != null && theme.deliveryMarker != null;
        if (visible && deliveryMarker == null)
        {
            var obj = new GameObject("BalaoDoEndereco", typeof(RectTransform));
            obj.layer = gameObject.layer;
            obj.transform.SetParent(transform, false);
            deliveryMarker = obj.AddComponent<FloatingDeliveryMarker>();
        }
        if (deliveryMarker == null) return;
        if (visible)
        {
            deliveryMarker.Configure(this, gridManager, cellLabel, isNextDelivery);
            transform.SetAsLastSibling();
            if (gridManager != null) gridManager.KeepDeliveryVisible();
        }
        else deliveryMarker.Hide(cellLabel);
    }

    T CreateDetailLayer<T>(string name, T existing = null) where T : MaskableGraphic
    {
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            Transform child = transform.GetChild(i);
            if (child.name != name) continue;
            T candidate = child.GetComponent<T>();
            if (candidate == null || candidate == existing) continue;
            if (existing == null) existing = candidate;
            else
            {
                child.gameObject.SetActive(false);
                if (Application.isPlaying) Destroy(child.gameObject);
                else DestroyImmediate(child.gameObject);
            }
        }
        if (existing != null) return existing;

        var obj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer));
        obj.layer = gameObject.layer;
        var rect = obj.GetComponent<RectTransform>();
        rect.SetParent(transform, false);
        rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        var graphic = obj.AddComponent<T>(); graphic.raycastTarget = false;
        return graphic;
    }
}

public class MapVehicleHalo : Image {
 void LateUpdate(){var theme=UrbanVisualTheme.Current;if(theme!=null)sprite=theme.focusRing;preserveAspect=true;raycastTarget=false;if(color==Color.white)color=new Color32(190,226,75,245);}
}

public class GridCellArtwork : Image
{
    bool cityDistrict;
    CityBlockLayout blockLayout;bool hasBlockLayout;
    CityBlockLayout Block
    {
        get {if(!hasBlockLayout){blockLayout=new CityBlockLayout(GetComponentInParent<GridCell>(),avenueRow,districtCenter);hasBlockLayout=true;}return blockLayout;}
    }
    int avenueRow,districtCenter;
    public void SetCityDistrict(bool enabled,int avenue,int center)
    {
        if(cityDistrict!=enabled||avenueRow!=avenue||districtCenter!=center)needsRefresh=true;
        cityDistrict=enabled;avenueRow=avenue;districtCenter=center;hasBlockLayout=false;
    }
    int deliveryFront=-1;
    public void SetDeliveryFront(int turns) { deliveryFront=turns; needsRefresh=true; SetAllDirty(); }

    private bool overlayOnly;
    public void SetOverlayMode() { overlayOnly = true; needsRefresh=true;raycastTarget = false; SetAllDirty(); }
    private bool illustrated;
    public bool IsInteriorNature => baseType==GridCell.CellType.Empty && !(north||east||south||west);
    public bool HasCommercialArtwork => HasResidentialArtwork&&(CityUrbanCatalog.Available&&cityDistrict
        ?CityUrbanCatalog.IsShop(CityUrbanCatalog.Select(GetComponentInParent<GridCell>(),Block.district))
        :System.Array.IndexOf(Commerce,LotVariation())>=0);
    public bool HasResidentialArtwork
    {
        get
        {
            if (baseType != GridCell.CellType.Empty) return false;
            if (IsInteriorNature) return false;
            if(IsCourtyardAccess)return false;
            if(cityDistrict)return LotVariation()<16;
            var theme = UrbanVisualTheme.Current;
            if (theme != null && theme.neighborhood != null && theme.neighborhood.Length >= 20)
                return (north || east || south || west) && DetailSeed(417) % 7u != 0;
            return (north || east || south || west) && DetailSeed(417) % 5u != 0;
        }
    }
    private Sprite NeighborhoodSprite
    {
        get
        {
            var theme = UrbanVisualTheme.Current;
            if (overlayOnly || !illustrated || baseType != GridCell.CellType.Empty || theme == null
                || theme.neighborhood == null || theme.neighborhood.Length == 0) return null;
            if (theme.neighborhood.Length >= 20)
            {
                // Stable variation: no consumption of the gameplay Random state.
                uint seed = DetailSeed(417);
                int variation = !(north || east || south || west) || seed % 7u == 0
                    ? 16 + (int)((seed >> 7) % 4u) : (int)(seed % 16u);
                return theme.Neighborhood(variation,EntranceQuarterTurns);
            }
            // Compatibility with the original nine-sprite atlas.
            uint district = unchecked((uint)((row / 3) * 73856093 ^ (column / 3) * 19349663));
            int index = !(north || east || south || west) ? 8
                : DetailSeed(417) % 5u == 0 ? 6 + (int)(district % 3u)
                : (int)(DetailSeed(417) % 6u);
            return theme.neighborhood[index % theme.neighborhood.Length];
        }
    }
    public void SetIllustrated(bool value)
    {
        if (illustrated == value) return;
        illustrated = value;needsRefresh=true;
        LotGroundPalette.PrepareCanvas(canvas);
        SetAllDirty();
    }
    private int row, column;
    private GridCell.CellType baseType, currentType;
    private bool north, east, south, west, selected;

    private static Color Hex(byte r, byte g, byte b) { return new Color32(r, g, b, 255); }
    private static readonly Color Asphalt = Hex(47, 50, 61);
    private static readonly Color Pavement = Hex(155, 162, 150);
    private static readonly Color Lime = Hex(178, 217, 37);
    private static readonly Color Purple = Hex(50, 15, 143);

    public void Configure(int r, int c, GridCell.CellType b, GridCell.CellType current,
        bool n, bool e, bool s, bool w, bool chosen)
    {
        if(row!=r||column!=c||baseType!=b||north!=n||east!=e||south!=s||west!=w)hasBlockLayout=false;
        row = r; column = c; baseType = b; currentType = current;
        north = n; east = e; south = s; west = w;
        selected = chosen;needsRefresh=true;
        SetMaterialDirty();
        SetVerticesDirty();
    }

    uint DetailSeed(int salt)
    {
        unchecked
        {
            uint h = (uint)(row * 73856093) ^ (uint)(column * 19349663) ^ (uint)salt;
            h ^= h >> 16; h *= 0x7feb352du;
            h ^= h >> 15; h *= 0x846ca68bu;
            return h ^ (h >> 16);
        }
    }
    static readonly int[] Houses={0,1,2,3,12,13},Apartments={8,9,11,14,15},Commerce={4,5,6,7,10};
    public bool HasUrbanPavement => UrbanVisualTheme.Current!=null&&UrbanVisualTheme.Current.cityUrbanPlazas
        &&cityDistrict&&(Block.HasPaving||!IsInteriorNature||IsCourtyardBuilding);
    public bool IsCourtyardAccess => cityDistrict&&UrbanVisualTheme.Current!=null&&UrbanVisualTheme.Current.cityUrbanPlazas&&Block.IsAccess(row,column);
    public bool IsCourtyardBuilding => IsInteriorNature&&cityDistrict&&UrbanVisualTheme.Current!=null&&UrbanVisualTheme.Current.cityUrbanPlazas&&Block.InnerBuilding(row,column);
    int LotVariation()
    {
        uint seed=DetailSeed(417);
        if(!(north||east||south||west))return 16+(int)((seed>>7)%4u);
        if(!cityDistrict)return (int)(seed%16u);
        int pattern=Mathf.Abs(column*5+row*7+column/3*2+row/3);
        var district=Block.district;
        var palette=district==CityBlockLayout.District.Residential?Houses:
            district==CityBlockLayout.District.Commercial||district==CityBlockLayout.District.Logistics?Commerce:Apartments;
        return palette[pattern%palette.Length];
    }
    public int EntranceQuarterTurns
    {
        get
        {
        // A mesma prioridade ao longo da fileira evita esquinas viradas isoladamente.
        // A rua horizontal governa a frente de toda a fileira; laterais só onde não há essa rua.
        if(south)return 0;
        if(north)return 2;
        if(east)return 1;
        if(west)return 3;
        return 0;
        }
    }

    SpriteParts routeSprites;bool needsRefresh=true;
    CityCellIllustration cityIllustration;
    void LateUpdate(){if(needsRefresh){Refresh();needsRefresh=false;}}
    void Refresh(){
        raycastTarget=false;material=null;color=Color.white;
        var theme=UrbanVisualTheme.Current;
        bool modern=theme!=null&&theme.useCityOverhaul&&!overlayOnly;
        if(modern&&cityIllustration==null)cityIllustration=gameObject.AddComponent<CityCellIllustration>();
        if(cityIllustration!=null)cityIllustration.Hide();
        bool service=baseType==GridCell.CellType.DistributionCenter||baseType==GridCell.CellType.Workshop||baseType==GridCell.CellType.FuelStation;
        if(overlayOnly||service){sprite=SpriteArt.Get("clear");}
        else if(baseType==GridCell.CellType.Empty){
            int variation=LotVariation();
            if(modern){
                bool urbanPaving=HasUrbanPavement;
                sprite=urbanPaving?theme.cityConcrete:theme.cityGrass;color=urbanPaving?Color.white:theme.cityGrassTint;
                var lawn=GetComponent<CityLawnUv>()??gameObject.AddComponent<CityLawnUv>();lawn.Configure(row,column);var paving=GetComponent<CityPavementUv>();if(urbanPaving){CityPavementUv.Apply(this);paving=GetComponent<CityPavementUv>();}if(paving!=null)paving.enabled=urbanPaving;
                int plazaKind=theme.cityUrbanPlazas&&IsInteriorNature?Block.PlazaKind(row,column,avenueRow,districtCenter):-1;
                bool access=theme.cityUrbanPlazas&&Block.IsAccess(row,column);
                bool innerBuilding=IsCourtyardBuilding;
                float walkStart=-.5f,walkEnd=.5f;
                bool sharedWalk=theme.cityUrbanPlazas&&Block.WalkSegment(row,column,out walkStart,out walkEnd);
                var nature=theme.cityUrbanPlazas
                    ?plazaKind>=0&&theme.cityNature!=null&&plazaKind<theme.cityNature.Length?theme.cityNature[plazaKind]:null
                    :IsInteriorNature?theme.NatureLot(DetailSeed(2497)):null;
                int turns=innerBuilding?(row>Block.plazaRow?0:2):EntranceQuarterTurns;
                var lot=innerBuilding?theme.CityLot(Block.district==CityBlockLayout.District.Residential?2:0,turns):IsInteriorNature||access?nature:theme.CityLot(variation,turns);
                if(CityUrbanCatalog.Available&&(!IsInteriorNature||innerBuilding)&&!access)
                    lot=CityUrbanCatalog.ForCell(GetComponentInParent<GridCell>(),Block.district,turns);
                cityIllustration.ShowLot(lot,
                    nature!=null?0:turns,!IsInteriorNature||innerBuilding,nature!=null||access,sharedWalk,walkStart,walkEnd,
                    sharedWalk&&Block.InnerBuilding(row+1,column),sharedWalk&&Block.InnerBuilding(row-1,column));
            }
            else sprite = theme?.Neighborhood(variation, EntranceQuarterTurns) ?? SpriteArt.Get("clear");
        }
        else
        {
            int mask = (north ? 1 : 0) | (east ? 2 : 0) | (south ? 4 : 0) | (west ? 8 : 0);
            sprite = SpriteArt.Get("Ruas/road-" + mask + "-0");
            if (modern)
            {
                material = CityCellIllustration.RoadMaterial(mask);
                cityIllustration.ShowRoad(mask, cityDistrict && row == avenueRow);
            }
        }
        if(routeSprites==null&&!selected)return;
        routeSprites??=new SpriteParts(rectTransform);routeSprites.Begin();
        if(selected&&!service){var r=rectTransform.rect;float inset=r.width*.025f;r.xMin+=inset;r.xMax-=inset;r.yMin+=inset;r.yMax-=inset;routeSprites.Frame(r,r.width*.025f,Color.white);}
        routeSprites.End();
    }

}







