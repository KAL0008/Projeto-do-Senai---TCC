using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public partial class GridManager : MonoBehaviour
{
    [Header("Ícones dos locais no mapa")]
    [Tooltip("Deixe vazio para usar o ícone do UrbanVisualTheme.")]
    [SerializeField, InspectorName("Centro")] Sprite centerMapIcon;
    [SerializeField, InspectorName("Oficina")] Sprite workshopMapIcon;
    [SerializeField, InspectorName("Posto")] Sprite stationMapIcon;

    internal Sprite MapServiceIcon(GridCell.CellType type, UrbanVisualTheme theme)
    {
        switch (type)
        {
            case GridCell.CellType.DistributionCenter: return centerMapIcon != null ? centerMapIcon : theme.serviceMarker;
            case GridCell.CellType.Workshop: return workshopMapIcon != null ? workshopMapIcon : theme.workshopMarker;
            case GridCell.CellType.FuelStation: return stationMapIcon != null ? stationMapIcon : theme.fuelMarker;
            default: return null;
        }
    }
    [Header("Mapa por fase")]
    // O tutorial compartilha o layout urbano; sua grade menor é preservada abaixo.
    public bool UsesCityDistricts => true;
    private int faseAtual = 1;
    public int FaseAtual => faseAtual;
    public int columns { get; private set; } = 15;
    public int rows { get; private set; } = 9;
    private bool mapaInicializado;
    public bool HasMap => mapaInicializado && gridCells != null;
    void OnEnable()
    {
        // Unity does not retain multidimensional arrays during a script reload.
        // Recover references to the existing map instead of recreating the match.
        if (!mapaInicializado || gridCells != null || gridParent == null) return;
        var cells = gridParent.GetComponentsInChildren<GridCell>(true);
        if (cells.Length != rows * columns) return;
        var restored = new GridCell[rows, columns];
        foreach (var cell in cells)
        {
            if (cell.row < 0 || cell.row >= rows || cell.column < 0 || cell.column >= columns
                || restored[cell.row, cell.column] != null) return;
            restored[cell.row, cell.column] = cell;
        }
        gridCells = restored;
    }
    public event System.Action RoadLayoutChanged;
    private UrbanTrafficManager traffic;
    private bool silentRouteRefresh;
    RectTransform serviceMarkerLayer;
    internal RectTransform ServiceMarkerLayer
    {
        get
        {
            if (gridParent == null) return null;
            if (serviceMarkerLayer == null)
            {
                Transform parent = mapArea != null ? mapArea : gridParent;
                var existing = parent.Find("MarcadoresDeServicos");
                if (existing != null) return serviceMarkerLayer = (RectTransform)existing;
                var layer = new GameObject("MarcadoresDeServicos", typeof(RectTransform));
                layer.layer = gridParent.gameObject.layer;
                serviceMarkerLayer = (RectTransform)layer.transform;
                serviceMarkerLayer.SetParent(parent, false);
                serviceMarkerLayer.anchorMin = serviceMarkerLayer.anchorMax = Vector2.one * .5f;
                serviceMarkerLayer.sizeDelta = Vector2.zero;
            }
            return serviceMarkerLayer;
        }
    }
    public UrbanTrafficManager Traffic => traffic != null ? traffic : traffic = GetComponent<UrbanTrafficManager>();
    public void KeepDeliveryVisible()
    {
        GetComponent<PedestrianNetworkView>()?.KeepAboveRoads();
        GetComponent<CityCrosswalkLayer>()?.KeepAboveRoads();
        GetComponent<CityAmbientLife>()?.KeepAbovePaint();
        GetComponent<CityActivities>()?.KeepAbovePaint();
        GetComponent<CityPeopleLayer>()?.KeepAbovePaint();
        if (laneRoute != null && laneRoute.gameObject.activeSelf) laneRoute.SetAsLastSibling();
        // Selected/destination tiles raise their entire road artwork. Keep moving
        // traffic above those tiles, otherwise cars disappear beneath the road.
        if (Traffic != null) Traffic.KeepVehiclesVisible();
        if (arrivalFeedback != null) arrivalFeedback.transform.SetAsLastSibling();
        if (vehicle != null) vehicle.transform.SetAsLastSibling();
        if (vehicleIndicator != null) vehicleIndicator.SetAsLastSibling();
        // Street furniture remains in front even after route/selection reorders the map.
        Traffic?.KeepSignalsVisible();
        KeepPlayerVehicleVisible();
    }
    public void KeepPlayerVehicleVisible()
    {
        if (vehicle != null) vehicle.transform.SetAsLastSibling();
        if (vehicleIndicator != null) vehicleIndicator.SetAsLastSibling();
    }
    public void RefreshTrafficPlanning()
    {
        if (DrawingRoute || customRouteSelected&&customRouteOrigin!=VehicleCell || isMoving || selectedCell == null || selectedPath == null) return;
        if(plannedTourApplied&&routeInfoManager!=null)
        {
            // Refresh estimates on the chosen path, never replace it with a new
            // path based on changed traffic or draft delivery priorities.
            if(!ValidateSketch(selectedPath,out var reason))
            {CancelSelectedRoute();routeInfoManager.ShowBlockedRoute(reason);}
            else {ShowRouteInformation(selectedPath);UpdateRouteButtonForCondition();}
            return;
        }
        silentRouteRefresh = true;
        try { SelectCell(selectedCell); }
        finally { silentRouteRefresh = false; }
    }
    public GridCell GetCell(int row, int column)
    {
        return gridCells != null && row >= 0 && row < gridCells.GetLength(0)
            && column >= 0 && column < gridCells.GetLength(1)
            ? gridCells[row, column] : null;
    }

    // Chamar na entrada de uma fase, depois de reiniciar os gestores da partida.
    // Este metodo nao conclui fases nem altera metas, dinheiro ou desbloqueios.
    public void DefinirFase(int numeroDaFase)
    {
        if (numeroDaFase < 1 || numeroDaFase > 5)
        {
            Debug.LogError("A fase deve estar entre 1 e 5.");
            return;
        }
        if (IsMoving())
        {
            Debug.LogWarning("Aguarde o fim da rota antes de trocar de fase.");
            return;
        }
        if (mapaInicializado && faseAtual == numeroDaFase) return;
        faseAtual = numeroDaFase;
        if (mapaInicializado)
        {
            LimparMapa();
            InicializarMapa();
        }
    }

    void ConfigurarDimensoes()
    {
        faseAtual = Mathf.Clamp(faseAtual, 1, 5);
        // Duas expansoes: entrada na fase 3 e entrada na fase 5.
        // As ruas usam o mesmo desenho nas fases com dimensoes iguais.
        int[] larguras = { 15, 15, 19, 19, 23 };
        int[] alturas = { 9, 9, 11, 11, 13 };
        columns = larguras[faseAtual - 1];
        rows = alturas[faseAtual - 1];
        if (TrainingSession.Active) { columns = 11; rows = 9; }
        else if (UsesCityDistricts) { columns += 8; rows += 6; }
    }

    void LimparMapa()
    {
        customRouteSelected=false;customRouteOrigin=null;
        freePose=false;freeVelocity=Vector2.zero;freeDistance=0;collisionFlashUntil=0;
        ManualDriver?.CancelManualSwitch();
        mapaInicializado = false;
        ResetOrderRhythm();
        deliveryHeading=Vector2.zero;IsWaitingForTraffic=false;IsWaitingForTurn=false;
        if(Traffic!=null)Traffic.EndDeliveryRoute();
        ClearReadabilityFeedback();
        StopAllCoroutines();
        AutomaticRouteDestination = null;
        ClearRouteHighlight();
        selectedPath = null;

        selectedCell = null;
        blockedCells.Clear();
        if (serviceMarkerLayer != null)
        {
            serviceMarkerLayer.gameObject.SetActive(false);
            serviceMarkerLayer.SetParent(null, false);
            Destroy(serviceMarkerLayer.gameObject);
            serviceMarkerLayer = null;
        }
        if (vehicle != null)
        {
            vehicle.SetActive(false);
            Destroy(vehicle);
        }
        if (gridCells != null)
        {
            foreach (GridCell cell in gridCells)
            {
                if (cell == null) continue;
                cell.gameObject.SetActive(false);
                Destroy(cell.gameObject);
            }
        }
        gridCells = null;
        RoadLayoutChanged?.Invoke();
        vehicle = null;
        if (vehicleIndicator != null)
        {
            vehicleIndicator.gameObject.SetActive(false);
            Destroy(vehicleIndicator.gameObject);
        }
        vehicleIndicator = null;
        originCell = workshopCell = distributionCenterCell = null;
        workshopEntrance = null;
        fuelStationCell = fuelStationEntrance = null;
        deliveryDestinations.Clear();
        waitingForReturnToCenter = false;
        isMoving = false;
        RecoveryActive = false;
    }

    public GameObject cellPrefab;
    public Transform gridParent;

    [Header("Area reservada ao mapa")]
    public RectTransform mapArea;
    private MapNavigation mapNavigation;
    public MapNavigation Navigation => mapNavigation != null ? mapNavigation
        : mapNavigation = mapArea != null ? mapArea.GetComponent<MapNavigation>() : null;
    [Min(0f)] public float mapPadding = 12f;
    [Header("Teste de câmera durante o trajeto")]
    public bool followVehicleWhileDriving = true;
    [Range(1f,2.5f)] public float drivingZoom = 1.6f;
    private float currentDrivingZoom=1f,drivingZoomVelocity;
    private Vector2 drivingFocus,drivingFocusVelocity;
    private float cameraArrivalHold;
    private bool cameraWasDriving;
    public bool IsConfirmingDelivery {get;private set;}
    private RectTransform mapContent;
    private Vector2 mapBoundsSize;
    private Vector2 mapBoundsCenter;
    private readonly Vector3[] mapCorners = new Vector3[4];

    [Header("Vehicle")]
    public GameObject vehiclePrefab;
    public VehicleManager vehicleManager;

    [Header("Movement")]
    public float fallbackMoveSpeed = 300f;

    public int blockedAmount => faseAtual <= 2 ? 0 : faseAtual == 3 ? 1 : faseAtual == 4 ? 2 : 4;

    [Header("Pathfinding")]
    public int normalRoadCost = 1;

    [Header("Managers")]
    public MaintenanceManager maintenanceManager;
    public DeliveryManager deliveryManager;
    public CO2Manager co2Manager;
    public CostManager costManager;
    public FuelManager fuelManager;
    public RouteInfoManager routeInfoManager;
    public WeatherManager weatherManager;

    public float cellSize = 70f;

    private GridCell[,] gridCells;

    private GridCell selectedCell;
    private GridCell originCell;
    private readonly List<GridCell> deliveryDestinations = new List<GridCell>();
    public int PendingOrderCount => deliveryDestinations.Count;
    public List<GridCell> GetPendingDestinations() { return new List<GridCell>(deliveryDestinations); }
    private GridCell workshopCell;
    private GridCell distributionCenterCell;
    public GridCell DistributionCenter => distributionCenterCell;
    public GridCell SelectedDestination => selectedCell;
    public GridCell AutomaticRouteDestination { get; private set; }

    private GameObject vehicle;
    private RectTransform vehicleIndicator;

    private int vehicleRow;
    private int vehicleColumn;

    private bool isMoving = false;
    public bool RecoveryActive { get; private set; }
    public bool IsDriving => isMoving;
    public bool CenterTransferActive=>GetComponent<CenterArrivalSequence>()?.IsBusy??false;
    public bool IsVehicleDisabled => (maintenanceManager != null && maintenanceManager.GetCurrentCondition() <= 0)
        || (fuelManager != null && !fuelManager.CanTravel(1));

    public bool CanRequestRouteAssistance => HasMap && !IsMoving() && selectedPath != null
        && selectedPath.Count > 0 && ((!HasFuelForRoute(selectedPath) && fuelManager != null
            && vehicleManager != null && fuelManager.GetPercentage(vehicleManager.currentVehicle) < 100f)
            || (!HasConditionForRoute(selectedPath) && maintenanceManager != null && maintenanceManager.GetCurrentCondition() < 100));
    public bool SelectedRouteNeedsMaintenance => selectedPath != null && maintenanceManager != null
        && maintenanceManager.GetCurrentCondition() < 100 && !HasConditionForRoute(selectedPath);

    public bool TryLockForRecovery(bool requestedAssistance = false)
    {
        if (!HasMap || IsMoving() || (!IsVehicleDisabled && !requestedAssistance)) return false;
        CancelSelectedRoute();
        RecoveryActive = true;
        return true;
    }

    public bool HasRecoveryDestination(bool workshop) => (workshop ? workshopCell : fuelStationCell) != null;

    public Vector2 RecoveryVehiclePosition => vehicle != null ? vehicle.GetComponent<RectTransform>().anchoredPosition
        + (vehicleManager != null ? vehicleManager.TravelVisualOffset : Vector2.zero) : Vector2.zero;
    public List<Vector2> GetRecoveryWaypoints(bool workshop)
    {
        var points = new List<Vector2>();
        if (!HasMap || vehicle == null) return points;
        GridCell destination = workshop ? workshopCell : fuelStationCell;
        if (destination == null) return points;
        var path = FindPath(gridCells[vehicleRow, vehicleColumn], destination, true);
        if (path == null) return points;
        points.Add(RecoveryVehiclePosition);
        var motions=BuildRouteMotions(gridCells[vehicleRow,vehicleColumn],path);
        foreach (var motion in motions)
            foreach (var point in motion.Points)
                if (Vector2.Distance(points[points.Count-1],point)>.0001f) points.Add(point);
        return points;
    }

    public void SetRecoveryVehicleVisible(bool visible)
    {
        if (vehicle != null) vehicle.SetActive(visible);
        if (vehicleIndicator != null) vehicleIndicator.gameObject.SetActive(visible);
    }

    // Transporte de emergência: não percorre células, não entrega pedidos nem consome recursos.
    public bool MoveToRecoveryService(bool workshop)
    {
        GridCell destination = workshop ? workshopCell : fuelStationCell;
        if (!RecoveryActive || !HasMap || vehicle == null || destination == null) return false;
        bool moved = VehicleCell != destination;
        vehicleRow = destination.row;
        vehicleColumn = destination.column;
        PlaceVehicleAtStop(destination);
        if (moved && LogisticsPlan is { HasConfirmedPlan: true } plan)
            plan.InvalidateConfirmation("O reboque mudou sua posição. Confirme uma rota a partir daqui.");
        KeepDeliveryVisible();
        return true;
    }

    public void ReleaseRecovery()
    {
        RecoveryActive = false;
        if (!HasMap) return;
        UpdateWorkshopState();
        UpdateDistributionCenterState();
        RefreshSelectedRoute();
    }
    private bool waitingForReturnToCenter = false;

    private List<GridCell> selectedPath;
    private bool preferShortestRoute;
    public bool PrefersShortestRoute => preferShortestRoute;

    public void SelectShortestRoute() { ChangeRoutePreference(true); }
    public void SelectTrafficAwareRoute() { ChangeRoutePreference(false); }

    void ChangeRoutePreference(bool shortest)
    {
        if (isMoving || LogisticsPlan != null && LogisticsPlan.HasConfirmedPlan) return;
        preferShortestRoute = shortest;
        if(plannedTourApplied&&routeInfoManager!=null)
        {ApplyDeliveryTour(routeInfoManager.TourPriorities,shortest,out _);return;}
        if(selectedCell == null || selectedPath == null)return;
        customRouteSelected=false;
        SelectCell(selectedCell);
    }

    private List<GridCell> blockedCells =
        new List<GridCell>();

    void Start()
    {
        if (fuelManager == null) fuelManager = FindAnyObjectByType<FuelManager>();
        faseAtual = deliveryManager != null ? deliveryManager.FaseAtual : 1;
        InicializarMapa();
        if(GetComponent<CityAmbientLife>()==null)gameObject.AddComponent<CityAmbientLife>();
        if(GetComponent<CityActivities>()==null)gameObject.AddComponent<CityActivities>();
        if(GetComponent<CityAmbience>()==null)gameObject.AddComponent<CityAmbience>();
    }

    void InicializarMapa()
    {
        ConfigurarDimensoes();
        CreateGrid();
        CreateRoads();
        CreateTrafficAccesses();
        ConfigureRoadVisuals();
        CreateDistributionCenter();
        CreateWorkshop(); CreateFuelStation();
        ConfigureRoadVisuals(); // Atualiza as entradas dos lotes sem mudar a rede de rotas.
        PrepareOrigin();
        CreateVehicle();
        ConfigureMapFit();
        CreateRandomBlocks();

        if (costManager != null) costManager.StartNewDelivery();

        if (weatherManager != null)
        {
            weatherManager.GenerateWeather();
        }

        if (routeInfoManager != null)
        {
            routeInfoManager.ClearRouteInfo();
        }

        UpdateWorkshopState();
        UpdateDistributionCenterState();
        mapaInicializado = true;
        RoadLayoutChanged?.Invoke();
    }

    // A escala visual nao altera distancias locais, rotas ou custo de movimento.
    void ConfigureMapFit()
    {
        mapContent = null;
        if (mapArea == null) return;

        RectTransform content = gridParent as RectTransform;
        if (content == null || content.parent != mapArea)
        {
            Debug.LogWarning("Coloque o Grid Parent diretamente dentro de Map Area.");
            return;
        }

        mapContent = content;
        mapContent.anchorMin = mapContent.anchorMax = new Vector2(0.5f, 0.5f);
        mapContent.pivot = new Vector2(0.5f, 0.5f);
        mapContent.sizeDelta = new Vector2(columns * cellSize, rows * cellSize);
        mapContent.localScale = Vector3.one;
        mapContent.localRotation = Quaternion.identity;
        mapContent.anchoredPosition3D = Vector3.zero;

        Vector2 minimum = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
        Vector2 maximum = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
        foreach (GridCell cell in gridCells)
        {
            RectTransform rect = cell.GetComponent<RectTransform>();
            rect.GetWorldCorners(mapCorners);
            foreach (Vector3 corner in mapCorners)
            {
                Vector2 point = mapContent.InverseTransformPoint(corner);
                minimum = Vector2.Min(minimum, point);
                maximum = Vector2.Max(maximum, point);
            }
        }

        mapBoundsSize = maximum - minimum;
        mapBoundsCenter = (minimum + maximum) * 0.5f;
        currentDrivingZoom=1f;drivingZoomVelocity=0f;cameraArrivalHold=0;cameraWasDriving=false;IsConfirmingDelivery=false;
        drivingFocus=mapBoundsCenter;drivingFocusVelocity=Vector2.zero;
        if(mapArea.GetComponent<UnityEngine.UI.RectMask2D>()==null)mapArea.gameObject.AddComponent<UnityEngine.UI.RectMask2D>();
        CityCellIllustration.EnsureBackdrop(mapContent,cellSize,columns,rows,this);
        if (Navigation != null) Navigation.ResetView();
        FitMapToArea();
    }

    bool windowFocused = true, applicationPaused;
    int focusChangedFrame = -2;
    public bool GameplaySuspended => !windowFocused || applicationPaused || Time.frameCount <= focusChangedFrame + 1;

    void OnApplicationFocus(bool focused)
    {
        windowFocused = focused;
        focusChangedFrame = Time.frameCount;
    }

    void OnApplicationPause(bool paused)
    {
        if (applicationPaused == paused) return;
        applicationPaused = paused;
        focusChangedFrame = Time.frameCount;
    }

    void LateUpdate()
    {
        CityCellIllustration.SetWeather(weatherManager!=null&&weatherManager.IsRaining());
        // Recalcula tambem ao redimensionar a janela ou mudar a resolucao.
        FitMapToArea();
        // Scene changes and map reconstruction can invalidate the cell before the
        // visual marker is destroyed. Never use coordinates as proof of a live cell.
        if (!HasMap || gridParent == null) return;
        var currentCell = GetCell(vehicleRow, vehicleColumn);
        if (currentCell == null) return;
        RefreshConfirmedRouteGuide();
        if (vehicleIndicator != null && vehicle != null)
        {
            bool parked = !isMoving && (currentCell == distributionCenterCell || currentCell == workshopCell || currentCell == fuelStationCell);
            bool arrivalOwnsParking=GetComponent<CenterArrivalSequence>()?.OwnsParking??false;
            vehicleIndicator.gameObject.SetActive(!arrivalOwnsParking);
            vehicleIndicator.position = vehicle.transform.position + gridParent.TransformVector(vehicleManager != null ? (Vector3)vehicleManager.TravelVisualOffset : Vector3.zero);
            vehicleIndicator.sizeDelta = Vector2.one * cellSize * .50f;
            var halo = vehicleIndicator.GetComponent<MapVehicleHalo>();
            if (halo != null) halo.enabled = !parked;
            if (vehicleIndicator.childCount > 0) vehicleIndicator.GetChild(0).gameObject.SetActive(true);
            vehicleIndicator.SetAsLastSibling();
        }
        if (serviceMarkerLayer != null && mapArea != null)
        {
            var bounds = mapArea.rect;
            Vector2 min = serviceMarkerLayer.InverseTransformPoint(mapArea.TransformPoint(bounds.min));
            Vector2 max = serviceMarkerLayer.InverseTransformPoint(mapArea.TransformPoint(bounds.max));
            Rect visible = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
            distributionCenterCell?.PositionServiceBadge(visible);
            workshopCell?.PositionServiceBadge(visible);
            fuelStationCell?.PositionServiceBadge(visible);
        }
    }

    void FitMapToArea()
    {
        if (mapArea == null || mapContent == null) return;
        if (mapBoundsSize.x <= 0f || mapBoundsSize.y <= 0f) return;

        float padding = Mathf.Max(0f, mapPadding);
        float width = Mathf.Max(0f, mapArea.rect.width - 2f * padding);
        float height = Mathf.Max(0f, mapArea.rect.height - 2f * padding);
        // Amplia ou reduz para ocupar a area reservada, sem distorcer o mapa.
        float scale = Mathf.Min(width / mapBoundsSize.x, height / mapBoundsSize.y);

        if (Navigation != null && Navigation.isActiveAndEnabled)
        {
            Navigation.ApplyView(mapContent, mapBoundsCenter, mapBoundsSize,
                new Vector2(width, height), scale, RecoveryVehiclePosition, isMoving);
            return;
        }
        float dt=Time.deltaTime;
        if(cameraWasDriving&&!isMoving)cameraArrivalHold=.6f;
        cameraWasDriving=isMoving;
        if(!isMoving&&dt>0)cameraArrivalHold=Mathf.Max(0,cameraArrivalHold-dt);
        bool planning=routeInfoManager!=null&&routeInfoManager.IsPlannerOpen;
        bool following=followVehicleWhileDriving&&!GamePreferences.ReducedEffects&&vehicle!=null&&
            (isMoving||cameraArrivalHold>0&&!planning);
        float targetZoom=following?drivingZoom:1f;
        if(!Application.isPlaying){currentDrivingZoom=1f;drivingFocus=mapBoundsCenter;}
        else if(dt>0)
        {
            currentDrivingZoom=Mathf.SmoothDamp(currentDrivingZoom,targetZoom,ref drivingZoomVelocity,following?.38f:.55f,Mathf.Infinity,dt);
            drivingFocus=Vector2.SmoothDamp(drivingFocus,following?RecoveryVehiclePosition:mapBoundsCenter,
                ref drivingFocusVelocity,following?.26f:.55f,Mathf.Infinity,dt);
            if(Mathf.Abs(currentDrivingZoom-targetZoom)<.0001f)currentDrivingZoom=targetZoom;
        }
        scale*=currentDrivingZoom;
        Vector2 halfView=new Vector2(width,height)/(2f*Mathf.Max(.001f,scale));
        Vector2 focus=drivingFocus;
        focus.x=halfView.x<mapBoundsSize.x*.5f?Mathf.Clamp(focus.x,mapBoundsCenter.x-mapBoundsSize.x*.5f+halfView.x,mapBoundsCenter.x+mapBoundsSize.x*.5f-halfView.x):mapBoundsCenter.x;
        focus.y=halfView.y<mapBoundsSize.y*.5f?Mathf.Clamp(focus.y,mapBoundsCenter.y-mapBoundsSize.y*.5f+halfView.y,mapBoundsCenter.y+mapBoundsSize.y*.5f-halfView.y):mapBoundsCenter.y;
        mapContent.localScale = new Vector3(scale, scale, 1f);
        mapContent.anchoredPosition = -focus * scale;
    }

    void CreateGrid()
    {
        gridCells =
            new GridCell[rows, columns];

        for (int row = 0; row < rows; row++)
        {
            for (
                int column = 0;
                column < columns;
                column++
            )
            {
                GameObject cell =
                    Instantiate(
                        cellPrefab,
                        gridParent
                    );

                GridCell gridCell =
                    cell.GetComponent<GridCell>();

                gridCell.row = row;
                gridCell.column = column;

                gridCell.SetBaseType(
                    GridCell.CellType.Empty
                );

                gridCells[row, column] =
                    gridCell;

                RectTransform rect =
                    cell.GetComponent<RectTransform>();

                rect.anchoredPosition =
                    new Vector2(
                        (column -
                        (columns - 1) / 2f)
                        * cellSize,

                        (row -
                        (rows - 1) / 2f)
                        * cellSize
                    );
            }
        }
    }

    void CreateRoads()
    {
        int centerRow = rows / 2;
        int centerColumn = columns / 2;
        // Preserva as ruas centrais e o contorno, sem duplicar ruas nas bordas.
        // Entre duas ruas paralelas existem pelo menos duas celulas de quarteirao.
        for (int row = 1; row < rows - 1; row++)
        {
            for (int column = 1; column < columns - 1; column++)
            {
                bool horizontal = UsesCityDistricts
                    ? row==1||row==rows-2||row==centerRow||row==centerRow-3||row==Mathf.Min(centerRow+4,rows-5)
                    : IsRoadLine(row, centerRow, rows);
                bool vertical = UsesCityDistricts
                    ? column==1||column==columns-2||column==centerColumn
                        ||column==centerColumn+(row>centerRow?-6:-4)
                        ||column==centerColumn+(row>centerRow?5:7)
                    : IsRoadLine(column, centerColumn, columns);
                if (horizontal || vertical)
                    gridCells[row, column].SetBaseType(GridCell.CellType.Road);
            }
        }
    }

    void CreateTrafficAccesses()
    {
        gridCells[rows / 2, 0].SetBaseType(GridCell.CellType.TrafficAccess);
        gridCells[rows / 2, columns - 1].SetBaseType(GridCell.CellType.TrafficAccess);
        gridCells[0, columns / 2].SetBaseType(GridCell.CellType.TrafficAccess);
        gridCells[rows - 1, columns / 2].SetBaseType(GridCell.CellType.TrafficAccess);
    }

    bool IsRoadLine(int index, int center, int size)
    {
        const int first = 1;
        int last = size - 2;
        if (index == first || index == last) return true;
        return (index - center) % 3 == 0
            && index - first >= 3
            && last - index >= 3;
    }

    void ConfigureRoadVisuals()
    {
        for (int r = 0; r < rows; r++)
        {
            for (int c = 0; c < columns; c++)
            {
                bool access = gridCells[r, c].baseCellType == GridCell.CellType.TrafficAccess;
                gridCells[r, c].ConfigureRoadVisual(
                    IsRoadPosition(r + 1, c) || access && r == rows - 1,
                    IsRoadPosition(r, c + 1) || access && c == columns - 1,
                    IsRoadPosition(r - 1, c) || access && r == 0,
                    IsRoadPosition(r, c - 1) || access && c == 0);
            }
        }
    }

    bool IsRoadPosition(int r, int c)
    {
        return r >= 0 && r < rows && c >= 0 && c < columns
            && (gridCells[r, c].baseCellType == GridCell.CellType.Road
                || gridCells[r, c].baseCellType == GridCell.CellType.TrafficAccess);
    }

    private GridCell workshopEntrance;
    private GridCell fuelStationCell;
    private GridCell fuelStationEntrance;

    void CreateWorkshop()
    {
        CreateServiceLot(GridCell.CellType.Workshop, out workshopCell, out workshopEntrance);
    }

    void CreateFuelStation()
    {
        CreateServiceLot(GridCell.CellType.FuelStation, out fuelStationCell, out fuelStationEntrance);
    }

    void CreateServiceLot(GridCell.CellType type, out GridCell service, out GridCell entrance)
    {
        AllocateServiceLot(type, out service, out entrance);
    }

    bool IsServiceEntrancePosition(int row, int column)
    {
        GridCell cell = GetCell(row, column);
        return cell != null && cell.baseCellType == GridCell.CellType.Road;
    }

    void CreateDistributionCenter()
    {
        AllocateServiceLot(GridCell.CellType.DistributionCenter, out distributionCenterCell, out var entrance);
    }

    void PrepareOrigin()
    {
        originCell = distributionCenterCell;
        deliveryDestinations.Clear();
        originCell.RestoreBaseType();
    }

    public bool IsAtDistributionCenter()
    {
        return HasMap && !isMoving && distributionCenterCell != null
            && GetCell(vehicleRow, vehicleColumn) == distributionCenterCell;
    }

    void CreateVehicle()
    {
        if (vehiclePrefab == null)
        {
            Debug.LogError(
                "Vehicle Prefab não foi configurado!"
            );

            return;
        }

        vehicle =
            Instantiate(
                vehiclePrefab,
                gridParent
            );

        vehicle.transform.SetAsLastSibling();

        vehicleRow =
            originCell.row;

        vehicleColumn =
            originCell.column;

        if (vehicleManager != null)
        {
            Image vehicleImage =
                vehicle.GetComponent<Image>();

            if (vehicleImage != null)
            {
                vehicleManager.SetVehicleImage(
                    vehicleImage
                );
            }
        }
        PlaceVehicleAtStop(originCell);
        CreateVehicleIndicator();
    }

    void PlaceVehicleAtStop(GridCell cell)
    {
        // The parking offset is part of the stop position, applied once here.
        vehicle.GetComponent<RectTransform>().anchoredPosition = StopPosition(cell);
        if (cell.ServiceEntrance != null)
            deliveryHeading = Quaternion.Euler(0, 0, cell.EntranceTurns * 90f) * Vector2.up;
        vehicleManager?.SetTravelVisual(Vector2.zero, deliveryHeading, immediate: true);
    }

    void CreateVehicleIndicator()
    {
        var marker = new GameObject("IndicadorDoVeiculo", typeof(RectTransform), typeof(CanvasRenderer), typeof(MapVehicleHalo));
        vehicleIndicator = marker.GetComponent<RectTransform>();
        vehicleIndicator.SetParent(gridParent, false);
        vehicleIndicator.sizeDelta = Vector2.one * cellSize * .50f;
        marker.GetComponent<MapVehicleHalo>().raycastTarget = false;
        var plate = new GameObject("PlacaDoVeiculo", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        var plateRect = plate.GetComponent<RectTransform>();
        plateRect.SetParent(vehicleIndicator, false);
        plateRect.anchorMin = plateRect.anchorMax = new Vector2(.5f,1f);
        plateRect.pivot = new Vector2(.5f, 0f);
        plateRect.sizeDelta = new Vector2(cellSize*.64f, cellSize * .22f);
        plateRect.anchoredPosition = new Vector2(0f, cellSize * .05f);
        plate.GetComponent<Image>().color = new Color32(16, 24, 40, 255);
        plate.GetComponent<Image>().raycastTarget = false;
        var label = CreateMapText("Voce", plateRect);
        label.rectTransform.anchorMin = Vector2.zero;
        label.rectTransform.anchorMax = Vector2.one;
        label.rectTransform.offsetMin = new Vector2(4f, 0f);
        label.rectTransform.offsetMax = new Vector2(-4f, 0f);
        label.text = "VOCÊ";
        label.enableAutoSizing = true;
        label.fontSizeMin = 8f;
        label.fontSizeMax = 18f;
        label.fontStyle = FontStyles.Bold;
        plate.AddComponent<PlayerLocatorLabel>().Configure(label);
    }

    TMP_Text CreateMapText(string name, Transform parent)
    {
        var obj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        obj.transform.SetParent(parent, false);
        var text = obj.GetComponent<TextMeshProUGUI>();
        if (deliveryManager != null && deliveryManager.deliveriesText != null)
            text.font = deliveryManager.deliveriesText.font;
        text.alignment = TextAlignmentOptions.Center;
        text.color = Color.white;
        text.raycastTarget = false;
        return text;
    }

    void CreateRandomBlocks()
    {
        ClearBlocks();

        int createdBlocks = 0;
        int attempts = 0;
        int maxAttempts = 100;

        while (
            createdBlocks < blockedAmount &&
            attempts < maxAttempts
        )
        {
            attempts++;

            List<GridCell> availableCells =
                GetAvailableBlockCells();

            if (availableCells.Count == 0)
            {
                break;
            }

            int randomIndex =
                Random.Range(
                    0,
                    availableCells.Count
                );

            GridCell candidate =
                availableCells[randomIndex];

            candidate.SetBaseType(
                GridCell.CellType.Blocked
            );

            GridCell currentCell =
                gridCells[
                    vehicleRow,
                    vehicleColumn
                ];

            // Os bloqueios nao podem isolar ruas, a oficina ou o Centro,
            // mesmo quando ainda nao existe um destino de entrega.
            if (AreWalkableCellsConnected(currentCell) && DeliveryServiceRangesValid() && DeliveryApproachesReachable(currentCell))
            {
                blockedCells.Add(
                    candidate
                );

                createdBlocks++;
            }
            else
            {
                candidate.SetBaseType(
                    GridCell.CellType.Road
                );
            }
        }

        RestoreSpecialVisuals();
        RoadLayoutChanged?.Invoke();
    }

    bool DeliveryApproachesReachable(GridCell start)
    {
        foreach(var destination in deliveryDestinations)
        {
            if(FindPath(start,destination,true)==null)return false;
            foreach(var other in deliveryDestinations)
                if(FindPath(other,destination,true)==null)return false;
        }
        return true;
    }

    bool AreWalkableCellsConnected(GridCell start)
    {
        if (start == null || !IsWalkable(start)) return false;
        HashSet<GridCell> visited = new HashSet<GridCell>();
        Queue<GridCell> pending = new Queue<GridCell>();
        visited.Add(start);
        pending.Enqueue(start);

        while (pending.Count > 0)
        {
            GridCell current = pending.Dequeue();
            foreach (GridCell neighbour in GetNeighbours(current))
            {
                if (visited.Add(neighbour)) pending.Enqueue(neighbour);
            }
        }

        foreach (GridCell cell in gridCells)
        {
            if (cell != null && IsWalkable(cell) && !visited.Contains(cell))
                return false;
        }
        return true;
    }

    List<GridCell> GetAvailableBlockCells()
    {
        List<GridCell> availableCells =
            new List<GridCell>();

        for (int row = 0; row < rows; row++)
        {
            for (
                int column = 0;
                column < columns;
                column++
            )
            {
                GridCell cell =
                    gridCells[row, column];

                if (
                    cell.baseCellType !=
                    GridCell.CellType.Road
                )
                {
                    continue;
                }

                if (
                    row == vehicleRow &&
                    column == vehicleColumn
                )
                {
                    continue;
                }

                if (deliveryDestinations.Contains(cell))
                {
                    continue;
                }

                bool approach=false;
                foreach(var destination in deliveryDestinations)
                    if(destination.DeliveryAddressLot!=null &&
                       cell.row==destination.row-Mathf.RoundToInt(destination.DeliveryHeading.y) &&
                       cell.column==destination.column-Mathf.RoundToInt(destination.DeliveryHeading.x))approach=true;
                if(approach)continue;
                // New closures wait for roads whose current traffic has already cleared.
                if(Traffic!=null&&!Traffic.CanPlaceRoadblock(cell))continue;

                availableCells.Add(cell);
            }
        }

        return availableCells;
    }

    void ClearBlocks()
    {
        foreach (
            GridCell cell in blockedCells
        )
        {
            if (cell != null)
            {
                cell.SetBaseType(
                    GridCell.CellType.Road
                );
            }
        }

        blockedCells.Clear();

        RestoreSpecialVisuals();
        RoadLayoutChanged?.Invoke();
    }

    void RestoreSpecialVisuals()
    {
        if (originCell != null) originCell.RestoreBaseType();
        foreach (GridCell destination in deliveryDestinations)
            if (destination != null) destination.SetTemporaryType(GridCell.CellType.Destination);
    }

    void ChooseRandomDestinations(int requested)
    {
        GridCell current = gridCells[vehicleRow, vehicleColumn];
        // Uma busca de conectividade atende todos os destinos de uma retirada.
        HashSet<GridCell> reachable = new HashSet<GridCell>();
        Queue<GridCell> pending = new Queue<GridCell>();
        var roadDistances=new Dictionary<GridCell,int>{{current,0}};
        reachable.Add(current);
        pending.Enqueue(current);
        while (pending.Count > 0)
        {
            var visited=pending.Dequeue();
            foreach (GridCell neighbour in GetNeighbours(visited))
                if (reachable.Add(neighbour)){roadDistances[neighbour]=roadDistances[visited]+1;pending.Enqueue(neighbour);}
        }
        List<GridCell> candidates = new List<GridCell>();
        foreach (GridCell cell in gridCells)
            if (cell != current && cell.baseCellType == GridCell.CellType.Road && reachable.Contains(cell)
                && IsWithinDeliveryServiceRange(cell) && FloatingDeliveryMarker.FindAddress(cell,this)!=null)
                candidates.Add(cell);

        // Nunca aceite menos pedidos do que foi exibido na prévia.
        int amount = Mathf.Clamp(requested, 1, 5);
        if (candidates.Count < amount) return;
        for (int i = 0; i < amount; i++)
        {
            candidates.RemoveAll(cell=>FloatingDeliveryMarker.FindAddress(cell,this)==null);
            if(candidates.Count==0)break;
            int index = PickRhythmicDestination(candidates,roadDistances,i);
            RememberDeliveryAddress(candidates[index]);
            deliveryDestinations.Add(candidates[index]);
            candidates[index].SetDeliveryNumber(i + 1);
            candidates[index].SetTemporaryType(GridCell.CellType.Destination);
            candidates.RemoveAt(index);
        }
        if(deliveryDestinations.Count>0)orderRhythmTurn++;
        RefreshDeliveryFocus();
    }

    // Uma entrega precisa caber na autonomia de um veículo revisado entre visitas
    // aos serviços. Conectividade sozinha pode gerar destinos impossíveis.
    bool IsWithinDeliveryServiceRange(GridCell cell)
    {
        if (maintenanceManager != null)
        {
            int distance = GetServiceDistance(cell, true);
            if (distance < 0 || maintenanceManager.CalculateRouteWear(distance * 2) > 100) return false;
        }
        if (fuelManager != null && vehicleManager != null && fuelManager.ConsumesFuel(vehicleManager.currentVehicle))
        {
            int distance = GetServiceDistance(cell);
            if (distance < 0 || distance * 2 * fuelManager.GetConsumption(vehicleManager.currentVehicle) > 100f) return false;
        }
        return true;
    }

    bool DeliveryServiceRangesValid()
    {
        foreach (var cell in deliveryDestinations)
            if (!IsWithinDeliveryServiceRange(cell)) return false;
        return true;
    }

    public bool IsMoving()
    {
        return isMoving || RecoveryActive || CenterTransferActive;
    }

    public void VehicleChanged()
    {
        if (deliveryManager != null) deliveryManager.RefreshPlanningDeadline();
        if (maintenanceManager != null)
        {
            maintenanceManager.VehicleChanged();
        }

        if (
            selectedPath == null ||
            selectedPath.Count == 0
        )
        {
            return;
        }

        ShowRouteInformation(
            selectedPath
        );

        UpdateRouteButtonForCondition();
    }

    public void CancelSelectedRoute()
    {
        ClearBlockageFocus();
        if (IsMoving()) return;
        customRouteSelected=false;
        plannedTourApplied=false;
        selectedPath = null;
        ClearRouteHighlight();
        if (selectedCell != null) selectedCell.Deselect();
        selectedCell = null;
        if (routeInfoManager != null) routeInfoManager.ClearRouteInfo();
    }

    public void SelectCell(
        GridCell cell
    )
    {
        if (cell != null && cell.ServiceOwner != null) cell = cell.ServiceOwner;
        if (TrainingSession.Active && !FirstDayTraining.AllowsCell(cell)) return;
        if (TrainingSession.Active && cell != null && cell.IsFuelStation())
        {
            TrainingSession.Signal("service.fuel.inspected");
            return;
        }
        if (IsMoving())
        {
            return;
        }

        if (
            deliveryManager != null &&
            (!deliveryManager.HasPhaseStarted() || deliveryManager.IsPhaseCompleted())
        )
        {
            return;
        }

        if(DrawingRoute||LogisticsPlan!=null&&LogisticsPlan.HasConfirmedPlan)return;
        plannedTourApplied=false;
        if(cell!=null&&deliveryDestinations.Contains(cell))routeInfoManager?.PrioritizeDelivery(cell);
        if(customRouteSelected&&cell==selectedCell&&selectedPath!=null&&customRouteOrigin==VehicleCell&&ValidateSketch(selectedPath,out _))
        {ShowRouteInformation(selectedPath);ShowRouteHighlight(selectedPath);UpdateRouteButtonForCondition();return;}
        customRouteSelected=false;
        ClearBlockageFocus();
        if(cell!=null&&cell.IsBlocked())
        {
            CancelSelectedRoute();FocusBlockage(cell);
            if(routeInfoManager!=null)routeInfoManager.ShowBlockedRoute("Este trecho está fechado por obra.\nSelecione o destino da entrega para planejar uma rota por outras ruas.");
            if(deliveryManager!=null)deliveryManager.ShowRouteBlockedNotice("<b>Trecho fechado por obra.</b> Abra Rota para planejar um desvio.");
            GameAudio.Play(GameSound.Select);return;
        }
        if (cell == null || !IsWalkable(cell))
        {
            selectedPath = null;

            ClearRouteHighlight();
            if (selectedCell != null) selectedCell.Deselect();
            selectedCell = null;
            if (routeInfoManager != null) routeInfoManager.ClearRouteInfo();
            return;
        }

        GridCell currentCell =
            gridCells[
                vehicleRow,
                vehicleColumn
            ];

        List<GridCell> path =
            FindPath(
                currentCell,
                cell,
                preferShortestRoute
            );

        if (path == null)
        {
            selectedPath = null;
            if (selectedCell != null) selectedCell.Deselect();
            selectedCell = null;


            ClearRouteHighlight();

            if (routeInfoManager != null)
            {
                string blockage=GetRoadblockHint(cell,null);
                if(blockage.Length>0)routeInfoManager.ShowBlockedRoute(blockage);
                else routeInfoManager.ShowNoRoute();
            }

            return;
        }

        if (path.Count == 0)
        {
            selectedPath = null;
            if (selectedCell != null) selectedCell.Deselect();
            selectedCell = null;


            ClearRouteHighlight();

            if (routeInfoManager != null)
            {
                routeInfoManager.ClearRouteInfo();
            }

            return;
        }

        if (selectedCell != null)
        {
            selectedCell.Deselect();
        }

        // A execução termina ao entregar o último pedido, mesmo se o alvo era além dele.
        TrimAtLastDelivery(path);
        bool changedDestination = selectedCell != path[path.Count - 1];
        selectedCell = path[path.Count - 1];
        if (!silentRouteRefresh && changedDestination && deliveryManager != null)
            deliveryManager.ShowOperationNotice("Destino escolhido: " + selectedCell.MapLabel + ". Confira a prévia antes de iniciar.");
        if (!silentRouteRefresh) GameAudio.Play(GameSound.Select);
        selectedPath = path;
        selectedCell.Select();


        ShowRouteInformation(
            selectedPath
        );

        ShowRouteHighlight(
            selectedPath, includeEndpointDeliveryTurn: false
        );

        UpdateRouteButtonForCondition();
    }

    void UpdateRouteButtonForCondition()
    {
        if (
            selectedPath == null ||
            selectedPath.Count == 0
        )
        {
            return;
        }

        UpdateVehicleRouteRisk(OperationRiskLeg(selectedPath));
    }

    public void StartSelectedRoute()
    {
        if (DrawingRoute||IsMoving()||IsVehicleDisabled) return;
        if(LogisticsPlan!=null&&LogisticsPlan.OperationActive)
        {
            if(!LogisticsPlan.AllowMovement())return;
            if(ManualDriver==null||!ManualDriver.ManualEnabled)
            {
                if(!LogisticsPlan.TryGetAutomaticPath(out var exact,out var error)){deliveryManager.ShowOperationNotice(error);return;}
                selectedPath=exact;selectedCell=distributionCenterCell;customRouteSelected=false;plannedTourApplied=true;
            }
        }
        if (TrainingSession.Active && !FirstDayTraining.AllowsAutomaticStart) return;
        if (IsMoving() || IsVehicleDisabled)
        {
            return;
        }

        if (
            deliveryManager != null &&
            (!deliveryManager.HasPhaseStarted() || deliveryManager.IsPhaseCompleted())
        )
        {
            return;
        }

        if (
            selectedPath == null ||
            selectedPath.Count == 0
        )
        {
            return;
        }

        if(customRouteSelected&&(customRouteOrigin!=VehicleCell||!ValidateSketch(selectedPath,out _)))
        {deliveryManager.ShowOperationNotice("O veículo mudou de posição. Desenhe a rota novamente a partir dele.");CancelSelectedRoute();return;}
        if (!UpdateVehicleRouteRisk(OperationRiskLeg(selectedPath)))
        {
            if (routeInfoManager != null) routeInfoManager.SetPlannerOpen(true);
            return;
        }

        if (ManualDriver != null && ManualDriver.ManualEnabled)
        {
            Navigation?.LocateVehicle();
            deliveryManager.ShowOperationNotice("Rota marcada. Dirija com WASD ou setas; Espaço confirma a entrega.");
            return;
        }

        List<GridCell> pathToFollow =
            new List<GridCell>(
                selectedPath
            );
        followingDeliveryTour = plannedTourApplied;
        plannedTourApplied = false;
        AutomaticRouteDestination = pathToFollow[pathToFollow.Count - 1];
        GameAudio.Play(GameSound.Route);

        selectedPath = null;


        ShowRouteHighlight(pathToFollow);

        if (selectedCell != null)
        {
            selectedCell.Deselect();
            selectedCell = null;
        }

        if (routeInfoManager != null)
        {
            routeInfoManager
                .SetButtonState(false);
        }

        StartCoroutine(
            FollowPath(
                pathToFollow
            )
        );
    }

    void ShowRouteHighlight(List<GridCell> path, bool includeEndpointDeliveryTurn = true)
    {
        ClearRouteHighlight();
        if (path == null || path.Count == 0) return;

        RefreshDeliveryFocus(path);
        DrawRouteGuide(BuildRouteMotions(VehicleCell, path, includeEndpointDeliveryTurn), path, VehicleCell, 0, false);
    }

    void ClearRouteHighlight()
    {
        guidePainted = false;
        if (laneRoute != null) laneRoute.gameObject.SetActive(false);
        if (mapaInicializado && !isMoving) RefreshDeliveryFocus();
    }

    void ShowRouteInformation(
        List<GridCell> path
    )
    {
        if (routeInfoManager == null)
        {
            return;
        }

        RouteEstimate estimate = EstimateRoute(path);
        string firstDelivery = "";
        for(int i=0;i<path.Count;i++)
            if (deliveryDestinations.Contains(path[i]) && ServesOnPath(gridCells[vehicleRow,vehicleColumn],path,i)) { firstDelivery=path[i].MapLabel; break; }
        routeInfoManager.ShowRouteInfo(estimate, preferShortestRoute,
            vehicleManager != null ? vehicleManager.GetVehicleName() : "Veículo",
            weatherManager != null && weatherManager.IsRaining(), path[path.Count - 1].MapLabel, firstDelivery, GetServiceRouteHint(path[path.Count-1],estimate), GetTrafficRouteComparison(path), GetSustainabilityRouteHint(path,estimate),GetRoadblockHint(path[path.Count-1],path), customRouteSelected);
        if (fuelManager != null && vehicleManager != null
            && fuelManager.ConsumesFuel(vehicleManager.currentVehicle))
        {
            float perCell = fuelManager.GetConsumption(vehicleManager.currentVehicle);
            int reserve = GetServiceDistance(path[path.Count - 1]);
            routeInfoManager.ShowFuelRequirement(
                fuelManager.GetLabel(vehicleManager.currentVehicle),
                estimate.cells * perCell, reserve * perCell);
        }
    }

    void TrimAtLastDelivery(List<GridCell> path)
    {
        if (deliveryManager == null || !deliveryManager.HasActiveDelivery() || deliveryDestinations.Count == 0) return;
        var remaining = new HashSet<GridCell>(deliveryDestinations);
        for (int i = 0; i < path.Count; i++)
        {
            if(ServesOnPath(gridCells[vehicleRow,vehicleColumn],path,i))remaining.Remove(path[i]);
            if (remaining.Count != 0) continue;
            path.RemoveRange(i + 1, path.Count - i - 1);
            break;
        }
    }

    public RouteEstimate EstimateRoute(List<GridCell> path)
    {
        var estimate = new RouteEstimate();
        if (path == null || path.Count == 0 || vehicle == null) return estimate;
        var motions=BuildRouteMotions(gridCells[vehicleRow,vehicleColumn],path);
        float baseSeconds = 0f;
        float withoutRain = 0f;
        for (int i=0;i<path.Count;i++)
        {
            var cell=path[i];
            float distance = motions[i].Length;
            baseSeconds += motions[i].TravelSeconds(GetMovementSpeed(cell, false, false),cellSize);
            withoutRain += motions[i].TravelSeconds(GetMovementSpeed(cell, false, true),cellSize);
            estimate.seconds += motions[i].TravelSeconds(GetMovementSpeed(cell, true, true),cellSize);
            if (cell.IsCongested()) estimate.congestionCells++;
            if (cell.TrafficLevel > 0) estimate.trafficCells++;
        }
        var countedStops=new HashSet<GridCell>();
        for(int i=0;i<path.Count;i++)if(deliveryDestinations.Contains(path[i])&&ServesOnPath(gridCells[vehicleRow,vehicleColumn],path,i)&&countedStops.Add(path[i]))estimate.seconds+=.85f;
        estimate.cells = path.Count;
        estimate.wear = maintenanceManager != null ? maintenanceManager.CalculateRouteWear(path.Count) : 0;
        estimate.trafficDelay = Mathf.Max(0f, withoutRain - baseSeconds);
        estimate.weatherDelay = Mathf.Max(0f, estimate.seconds - withoutRain);
        if(Traffic!=null)
        {
            float queue=Traffic.EstimateDeliveryQueueDelay(DeliveryTrafficPath(motions),GetMovementSpeed(path[0],true,false));
            float extra=Mathf.Max(0,queue-estimate.trafficDelay);
            estimate.seconds+=extra;estimate.trafficDelay+=extra;
        }
        estimate.cost = path.Count * (costManager != null ? costManager.GetMovementCostPerCell() : 0f);
        estimate.co2 = path.Count * (co2Manager != null ? co2Manager.GetCO2PerCell() : 0f);
        return estimate;
    }

    public DeliveryTourPlan PlanDeliveryTour()
        => PlanDeliveryTour(null, preferShortestRoute);

    public DeliveryTourPlan PlanDeliveryTour(IReadOnlyList<GridCell> priorities, bool shortest)
    {
        var plan = new DeliveryTourPlan();
        if (!HasMap || IsMoving() || deliveryDestinations.Count == 0) return plan;
        if (priorities != null)
        {
            if (!TryGenerateOperationDraft(priorities, shortest, out var path, out _)) return plan;
            var served = new HashSet<GridCell>();
            for (int i = 0; i < path.Count; i++)
            {
                var cell = path[i];
                if (!deliveryDestinations.Contains(cell) || served.Contains(cell) || !ServesOnPath(VehicleCell, path, i))
                    continue;
                served.Add(cell);
                plan.stops.Add(cell.DeliveryNumber);
                plan.stopPathCounts.Add(i + 1);
            }
            plan.path.AddRange(path);
            plan.complete = plan.returnAvailable = true;
            plan.deliveries = EstimateRoute(path.GetRange(0, plan.stopPathCounts[plan.stopPathCounts.Count - 1]));
            plan.withReturn = EstimateRoute(path);
            return plan;
        }
        var remaining = new List<GridCell>(deliveryDestinations);
        GridCell current = gridCells[vehicleRow, vehicleColumn];
        // A seleção escolhe a primeira parada; as demais seguem a menor estimativa
        // da política atual. Destinos encontrados no caminho também são entregues.
        GridCell first = remaining.Contains(selectedCell) ? selectedCell : null;
        while (remaining.Count > 0)
        {
            List<GridCell> best = null;
            float bestScore = float.PositiveInfinity;
            foreach (var destination in remaining)
            {
                if (first != null && destination != first) continue;
                var candidate = FindPath(current, destination, shortest);
                if (candidate == null || candidate.Count == 0) continue;
                float score = shortest ? candidate.Count : EstimateFrom(current, candidate);
                if (score < bestScore) { best = candidate; bestScore = score; }
            }
            first = null;
            if (best == null) return plan;
            var legStart=current;
            for(int i=0;i<best.Count;i++)
            {
                var cell=best[i];
                plan.path.Add(cell);
                current = cell;
                if (ServesOnPath(legStart,best,i) && remaining.Remove(cell))
                {plan.stops.Add(cell.DeliveryNumber);plan.stopPathCounts.Add(plan.path.Count);}
                if (remaining.Count == 0) break;
            }
            // Continue along the address lane before calculating the next leg.
            // This preserves a real stop when routes are joined into one trip.
            if(current.DeliveryAddressLot!=null)
            {
                var heading=current.DeliveryHeading;
                var departure=GetCell(current.row+Mathf.RoundToInt(heading.y),current.column+Mathf.RoundToInt(heading.x));
                if(departure!=null&&GetNeighbours(current).Contains(departure))
                {plan.path.Add(departure);current=departure;}
            }
        }
        plan.complete = true;
        plan.deliveries = EstimateRoute(plan.path);
        var back = FindPath(current, distributionCenterCell, shortest);
        plan.returnAvailable = current == distributionCenterCell || back != null;
        if (back != null) plan.path.AddRange(back);
        plan.withReturn = EstimateRoute(plan.path);
        return plan;
    }

    float EstimateFrom(GridCell start, List<GridCell> path)
    {
        float seconds = 0f;
        var motions=BuildRouteMotions(start,path);
        for (int i=0;i<path.Count;i++) seconds+=motions[i].TravelSeconds(GetMovementSpeed(path[i]),cellSize);
        for(int i=0;i<path.Count;i++)if(deliveryDestinations.Contains(path[i])&&ServesOnPath(start,path,i))seconds+=.85f;
        return seconds;
    }

    public float EstimateDeliveryTourSeconds()
    {
        if (gridCells == null || deliveryDestinations.Count == 0) return 0f;
        var remaining = new HashSet<GridCell>(deliveryDestinations);
        GridCell current = gridCells[vehicleRow, vehicleColumn];
        float total = 0f;
        while (remaining.Count > 0)
        {
            List<GridCell> best = null;
            float bestSeconds = float.PositiveInfinity;
            foreach (var destination in remaining)
            {
                var path = FindPath(current, destination);
                if (path == null || path.Count == 0) continue;
                float seconds = EstimateFrom(current,path);
                if (seconds < bestSeconds) { best = path; bestSeconds = seconds; }
            }
            if (best == null) break;
            total += bestSeconds;
            for(int i=0;i<best.Count;i++)if(ServesOnPath(current,best,i))remaining.Remove(best[i]);
            current = best[best.Count - 1];
        }
        return total;
    }

    float GetMovementSpeed(GridCell cell, bool includeWeather = true, bool includeTraffic = true)
    {
        float speed = vehicleManager != null ? vehicleManager.GetSpeed() : fallbackMoveSpeed;
        if (includeWeather && weatherManager != null) speed *= weatherManager.GetSpeedMultiplier();
        if (includeTraffic && Traffic != null) speed *= Traffic.GetSpeedMultiplier(cell);
        return Mathf.Max(.01f, speed);
    }

    public bool IsAtFuelStation()
    {
        return HasMap && !isMoving && fuelStationCell != null
            && GetCell(vehicleRow, vehicleColumn) == fuelStationCell;
    }

    public bool IsAtWorkshop()
    {
        return HasMap && !isMoving && workshopCell != null
            && GetCell(vehicleRow, vehicleColumn) == workshopCell;
    }

    public void RefreshSelectedRoute()
    {
        if (isMoving || selectedPath == null || selectedPath.Count == 0) return;
        ShowRouteInformation(selectedPath);
        UpdateRouteButtonForCondition();
    }

    bool HasFuelForRoute(List<GridCell> path)
    {
        if (fuelManager == null || vehicleManager == null
            || !fuelManager.ConsumesFuel(vehicleManager.currentVehicle)) return true;
        if (path == null || path.Count == 0) return false;
        int reserve = GetServiceDistance(path[path.Count - 1]);
        return reserve >= 0 && fuelManager.CanTravel(path.Count + reserve);
    }

    bool HasConditionForRoute(List<GridCell> path)
    {
        
        if (maintenanceManager == null) return true;
        if (path == null || path.Count == 0) return false;
        int reserve = GetServiceDistance(path[path.Count - 1], true);
        return reserve >= 0 && maintenanceManager.CanCompleteRoute(path.Count + reserve);
    }

    int GetServiceDistance(GridCell start, bool maintenance = false)
    {
        var queue = new Queue<GridCell>();
        var distance = new Dictionary<GridCell, int>();
        queue.Enqueue(start);
        distance[start] = 0;
        while (queue.Count > 0)
        {
            GridCell cell = queue.Dequeue();
            if (maintenance ? cell == workshopCell
                : cell == fuelStationCell || cell == distributionCenterCell) return distance[cell];
            foreach (GridCell neighbour in GetNeighbours(cell))
            {
                if (distance.ContainsKey(neighbour)) continue;
                distance[neighbour] = distance[cell] + 1;
                queue.Enqueue(neighbour);
            }
        }
        return -1;
    }

    bool IsWalkable(
        GridCell cell
    )
    {
        return cell.IsWalkable();
    }

    int GetMovementCost(GridCell cell)
    {
        float multiplier=Traffic!=null?Traffic.GetSpeedMultiplier(cell):1;
        return Mathf.Max(1,Mathf.RoundToInt(normalRoadCost*10f/Mathf.Max(.1f,multiplier)));
    }
    // Search includes the incoming road: a delivery must arrive in the lane beside its house.
    List<GridCell> FindPath(GridCell start, GridCell target, bool shortest=false, HashSet<GridCell> forbiddenStops=null,
        GridCell previousRoad = null)
    {
        var initial=(previous:previousRoad,cell:start);
        var open=new List<(GridCell previous,GridCell cell)> { initial };
        var costs=new Dictionary<(GridCell previous,GridCell cell),int> { [initial]=0 };
        var parents=new Dictionary<(GridCell previous,GridCell cell),(GridCell previous,GridCell cell)>();
        while(open.Count>0)
        {
            int best=0;
            for(int i=1;i<open.Count;i++)if(costs[open[i]]<costs[open[best]])best=i;
            var state=open[best];open.RemoveAt(best);
            if(state.cell==target)
            {
                if (target.DeliveryAddressLot == null || state.previous != null && ServesAddress(state.previous, target))
                    return Reconstruct(state);
                if (RequiresDeliveryTurn(state.previous, target) &&
                    CanSketchTurnaround(state.previous, target)) return Reconstruct(state);
            }
            foreach(var next in GetNeighbours(state.cell))
            {
                if(deliveryManager!=null&&deliveryManager.Events!=null&&deliveryManager.Events.Roadside!=null&&deliveryManager.Events.Roadside.BlocksRoute(state.cell,next))continue;
                if(forbiddenStops!=null&&next!=target&&forbiddenStops.Contains(next)&&ServesAddress(state.cell,next))continue;
                bool turnaround=next==state.previous;
                if(turnaround&&!CanSketchTurnaround(state.previous,state.cell))continue;
                // Keep the delivery stop straight when several stops share one route.
                if(state==initial && start.DeliveryAddressLot!=null && start!=GetCell(vehicleRow,vehicleColumn) &&
                    Vector2.Dot(new Vector2(next.column-start.column,next.row-start.row),start.DeliveryHeading)<.9f)continue;
                var key=(previous:state.cell,cell:next);
                // A safe lane change costs extra, but can avoid a whole city block.
                int value=costs[state]+(shortest?1:GetMovementCost(next))+(turnaround?2:0);
                if(costs.TryGetValue(key,out int known)&&known<=value)continue;
                costs[key]=value;parents[key]=state;
                if(!open.Contains(key))open.Add(key);
            }
        }
        return null;

        List<GridCell> Reconstruct((GridCell previous, GridCell cell) state)
        {
            var result = new List<GridCell>();
            while (state != initial) { result.Add(state.cell); state = parents[state]; }
            result.Reverse();
            return result;
        }
    }

    static bool ServesAddress(GridCell previous,GridCell destination)
    {
        if(destination.DeliveryAddressLot==null)return true;
        var heading=new Vector2(destination.column-previous.column,destination.row-previous.row);
        return Vector2.Dot(heading,destination.DeliveryHeading)>.9f;
    }
    bool CanDeliveryTurn(GridCell cell)
    {
        if(cell==null || cell.DeliveryAddressLot==null || cell.ServiceEntrance!=null)return false;
        var heading=cell.DeliveryHeading;
        var side=new Vector2(heading.y,-heading.x);
        var ahead=GetCell(cell.row+Mathf.RoundToInt(heading.y),cell.column+Mathf.RoundToInt(heading.x));
        var behind=GetCell(cell.row-Mathf.RoundToInt(heading.y),cell.column-Mathf.RoundToInt(heading.x));
        var opposite=GetCell(cell.row-Mathf.RoundToInt(side.y),cell.column-Mathf.RoundToInt(side.x));
        // Turn within a straight road tile, away from intersections and service gates.
        return ahead!=null&&ahead.IsWalkable()&&ahead.ServiceEntrance==null&&
            behind!=null&&behind.IsWalkable()&&behind.ServiceEntrance==null&&
            (opposite==null||!opposite.IsWalkable());
    }
    bool RequiresDeliveryTurn(GridCell previous,GridCell cell)
    {
        return previous!=null&&CanDeliveryTurn(cell)&&
            Vector2.Dot(new Vector2(cell.column-previous.column,cell.row-previous.row),cell.DeliveryHeading)<-.9f;
    }
    public bool RouteServesDelivery(GridCell start, IList<GridCell> path, GridCell destination)
    {
        for (int i = 0; i < path.Count; i++)
            if (path[i] == destination && ServesOnPath(start, path, i)) return true;
        return false;
    }

    bool ServesOnPath(GridCell start,IList<GridCell> path,int index)
    {
        var cell=path[index];
        if(!ServesAddress(index==0?start:path[index-1],cell) && !RequiresDeliveryTurn(index==0?start:path[index-1],cell))return false;
        return cell.DeliveryAddressLot==null || index==path.Count-1 ||
            Vector2.Dot(new Vector2(path[index+1].column-cell.column,path[index+1].row-cell.row),cell.DeliveryHeading)>.9f;
    }

    GridCell GetLowestCostCell(
        List<GridCell> openList,
        Dictionary<GridCell, int> cost
    )
    {
        GridCell lowestCell =
            openList[0];

        int lowestCost =
            cost[lowestCell];

        foreach (
            GridCell cell in openList
        )
        {
            if (
                cost[cell] <
                lowestCost
            )
            {
                lowestCell = cell;
                lowestCost = cost[cell];
            }
        }

        return lowestCell;
    }

    List<GridCell> GetNeighbours(
        GridCell cell
    )
    {
        List<GridCell> neighbours =
            new List<GridCell>();

        AddNeighbour(
            neighbours,
            cell.row + 1,
            cell.column
        );

        AddNeighbour(
            neighbours,
            cell.row - 1,
            cell.column
        );

        AddNeighbour(
            neighbours,
            cell.row,
            cell.column + 1
        );

        AddNeighbour(
            neighbours,
            cell.row,
            cell.column - 1
        );

        // Cada lote tem uma única entrada, sem criar atalhos entre ruas.
        if (cell.ServiceEntrance != null)
            neighbours.RemoveAll(neighbour => neighbour != cell.ServiceEntrance);
        else
            neighbours.RemoveAll(neighbour => neighbour.ServiceEntrance != null && neighbour.ServiceEntrance != cell);

        return neighbours;
    }

    void AddNeighbour(
        List<GridCell> neighbours,
        int row,
        int column
    )
    {
        if (
            row < 0 ||
            row >= rows ||
            column < 0 ||
            column >= columns
        )
        {
            return;
        }

        GridCell cell =
            gridCells[
                row,
                column
            ];

        if (IsWalkable(cell))
        {
            neighbours.Add(cell);
        }
    }

    IEnumerator FollowPath(
        List<GridCell> path
    )
    {
        if(LogisticsPlan!=null&&!LogisticsPlan.AllowMovement())yield break;
        var routeStart = gridCells[vehicleRow,vehicleColumn];
        isMoving = true;
        LogisticsPlan?.ExecutionStarted();
        if (deliveryManager != null) deliveryManager.BeginDeliveryRoute();

        if (vehicleManager != null)
        {
            vehicleManager.SetAtDistributionCenter(false);
        }

        if (maintenanceManager != null)
        {
            maintenanceManager.SetAtWorkshop(
                false
            );
        }

        if (LogisticsPlan != null && LogisticsPlan.NextConfirmedDelivery == routeStart && CanCompleteDelivery())
        {
            IsConfirmingDelivery = true;
            yield return new WaitForSeconds(.35f);
            if (CheckDelivery()) yield return new WaitForSeconds(.5f);
            IsConfirmingDelivery = false;
        }

        freePose = false;
        bool trafficInterrupted = false;
        var motions=BuildRouteMotions(routeStart,path);
        automaticGuidePath = path;
        automaticGuideMotions = motions;
        automaticGuideIndex = 0;
        automaticGuideDistance = 0f;
        deliveryRouteProgress=0;IsWaitingForTraffic=false;
        if(Traffic!=null)Traffic.BeginDeliveryRoute(DeliveryTrafficPath(motions));
        for (int pathIndex = 0; pathIndex < path.Count; pathIndex++)
        {
            GridCell cell = path[pathIndex];
            if(!CanSketchStep(gridCells[vehicleRow,vehicleColumn],cell)||(LogisticsPlan!=null&&!LogisticsPlan.IsExpectedStep(cell)))
            {
                LogisticsPlan?.InvalidateConfirmation("Percurso interrompido. Pare e replaneje a rota a partir daqui.");
                deliveryManager.ShowRouteBlockedNotice("<b>Rota interrompida.</b> Abra Rota para planejar um desvio.");break;
            }
            if (IsVehicleDisabled) break;
            yield return StartCoroutine(
                MoveToCell(cell, motions[pathIndex])
            );
            if (motions[pathIndex].Interrupted)
            {
                trafficInterrupted = true;
                break;
            }

            vehicleRow =
                cell.row;

            vehicleColumn =
                cell.column;
            LogisticsPlan?.ObservePosition(cell);

            RecordDrivenCell(cell);
            automaticGuideIndex = pathIndex + 1;
            automaticGuideDistance = 0f;
            if(CanCompleteDelivery())
            {
                IsConfirmingDelivery=true;IsWaitingForTraffic=false;
                yield return new WaitForSeconds(.35f);
            }
            bool delivered = CheckDelivery();
            if(delivered)yield return new WaitForSeconds(.5f);
            IsConfirmingDelivery=false;
            RefreshDeliveryFocus(path,pathIndex+1);
            if (SafePlanningStop && (ManualDriver != null && ManualDriver.ManualSwitchPending ||
                LogisticsPlan != null && LogisticsPlan.SafeStopRequested ||
                TrainingSession.Active && FirstDayTraining.ShouldPauseAutomatic && !deliveryDestinations.Contains(cell))) break;
            // A ultima entrega encerra a rota nesse endereco.
            if (delivered && !deliveryManager.HasActiveDelivery()
                && (!followingDeliveryTour || deliveryManager.IsPhaseCompleted())) break;
            if(LogisticsPlan!=null&&LogisticsPlan.OperationActive&&pathIndex+1<path.Count&&(cell.IsWorkshop()||cell.IsFuelStation()))
            {deliveryManager.ShowOperationNotice("Parada de serviço. Faça o atendimento e inicie novamente para seguir o caminho confirmado.");break;}
        }

        followingDeliveryTour = false;
        automaticGuidePath = null;
        automaticGuideMotions = null;
        AutomaticRouteDestination = null;
        isMoving = false;IsWaitingForTraffic=false;IsWaitingForTurn=false;
        ClearBlockageFocus();
        if(Traffic!=null)Traffic.EndDeliveryRoute();
        ClearRouteHighlight();
        // Preserve the visual endpoint, including a road stop beside a service gate.
        // It is also the exact starting position of the next route.

        UpdateWorkshopState();
        UpdateDistributionCenterState();
        var arrived = gridCells[vehicleRow,vehicleColumn];
        if (!IsVehicleDisabled && (arrived.IsDistributionCenter() || arrived.IsWorkshop() || arrived.IsFuelStation()))
            ShowArrivalFeedback(arrived,false);

        if (routeInfoManager != null)
        {
            routeInfoManager.ClearRouteInfo();
        }

        if (trafficInterrupted)
        {
            const string notice = "A passagem ficou bloqueada. Replaneje o percurso para continuar.";
            if (LogisticsPlan != null && LogisticsPlan.OperationActive)
            {
                LogisticsPlan.InvalidateConfirmation(notice);
                routeInfoManager?.SetPlannerOpen(true);
                if (LogisticsPlan.SafeStopRequested) LogisticsPlan.BeginReplanning(out _);
            }
            deliveryManager.ShowOperationNotice(notice);
            ManualDriver?.CompleteManualSwitch();
            yield break;
        }

        if (waitingForReturnToCenter)
        {
            CheckReturnToCenter();
        }
        else
        {
            CheckDelivery();
        }
        ManualDriver?.CompleteManualSwitch();
        if (LogisticsPlan != null && LogisticsPlan.SafeStopRequested) LogisticsPlan.BeginReplanning(out _);
        if(LogisticsPlan!=null&&LogisticsPlan.HasConfirmedPlan&&LogisticsPlan.TryGetAutomaticPath(out var remaining,out _))
        {
            selectedPath=remaining;
            ShowRouteHighlight(remaining);
            UpdateRouteButtonForCondition();
        }
        if (TrainingSession.Active && FirstDayTraining.ShouldPauseAutomatic)
            routeInfoManager?.SetPlannerOpen(true);
    }

    void UpdateWorkshopState()
    {
        if (maintenanceManager == null)
        {
            return;
        }

        GridCell currentCell =
            gridCells[
                vehicleRow,
                vehicleColumn
            ];

        bool atWorkshop =
            currentCell ==
            workshopCell;

        maintenanceManager.SetAtWorkshop(
            atWorkshop
        );

        if (atWorkshop)
        {
            Debug.Log(
                "Veículo parado na oficina."
            );
        }
    }

    void UpdateDistributionCenterState()
    {
        if (vehicleManager == null)
        {
            return;
        }

        GridCell currentCell =
            gridCells[
                vehicleRow,
                vehicleColumn
            ];

        bool atDistributionCenter =
            currentCell ==
            distributionCenterCell;

        vehicleManager.SetAtDistributionCenter(
            atDistributionCenter
        );

        if (atDistributionCenter)
        {
            Debug.Log(
                "Veículo parado no Centro de Distribuição."
            );
        }
    }

    IEnumerator MoveToCell(GridCell cell, RouteMotion motion)
    {
        IsWaitingForTurn=false;
        var rect = vehicle.GetComponent<RectTransform>();
        Vector2 logicalStart=rect.anchoredPosition, logicalTarget=CellPosition(cell);
        const float maxBlockedSeconds = 24f;
        float blockedSeconds = 0;
        float travelled=0;
        while (travelled < motion.Length)
        {
            if (GameplaySuspended) { yield return null; continue; }
            // Queues now brake the actual vehicle; do not also penalize the opposite lane.
            float speed=motion.SpeedLimit(travelled,GetMovementSpeed(cell,true,false),cellSize);
            float halfLength=DeliveryFootprint.y*.5f;
            float turnClearance=motion.TurnStart>=0&&Traffic!=null?Traffic.DeliveryTurnClearance(motion.TurnCenter,halfLength):cellSize*.18f;
            bool waiting=false;
            if(motion.TurnStart>=0 && travelled>=Mathf.Max(0,motion.TurnStart-turnClearance)-.001f && !motion.TurnReserved)
            {
                float duration=Mathf.Max(1.05f,(motion.Length-travelled)/Mathf.Max(.01f,motion.SpeedLimit(motion.TurnStart,speed,cellSize)))+.4f;
                if(Traffic!=null&&!Traffic.TryReserveDeliveryTurn(motion.TurnCenter,motion.TurnHeading,duration))
                                {
                    IsWaitingForTraffic = true;
                    IsWaitingForTurn = true;
                    yield return null;
                    continue;
                }
                motion.TurnReserved=true;
                IsWaitingForTurn=false;
            }
            float step=Traffic!=null ? Traffic.AdvanceDelivery(deliveryRouteProgress,speed,Time.deltaTime,halfLength,out waiting) : speed*Time.deltaTime;
            IsWaitingForTraffic=Traffic!=null&&waiting;
            step=Mathf.Min(motion.Length-travelled,step);
            if(motion.TurnStart>=0&&!motion.TurnReserved)step=Mathf.Min(step,Mathf.Max(0,motion.TurnStart-turnClearance-travelled));
            // A red light or a real queue does not invalidate the confirmed plan.
            blockedSeconds = step > .0001f || waiting ? 0 : blockedSeconds + Time.deltaTime;
            if (blockedSeconds >= maxBlockedSeconds) { motion.Interrupted = true; break; }
            travelled+=step;deliveryRouteProgress+=step;
            automaticGuideDistance = travelled;
            rect.anchoredPosition=Vector2.Lerp(logicalStart,logicalTarget,travelled/motion.Length);
            motion.Sample(travelled,out var visual,out var tangent);
            if(tangent.sqrMagnitude>.5f)deliveryHeading=tangent;
            if (vehicleManager!=null) vehicleManager.SetTravelVisual(visual-rect.anchoredPosition,tangent);
            yield return null;
        }
        if(motion.TurnReserved&&Traffic!=null)Traffic.EndDeliveryTurn();
        if (motion.Interrupted) yield break;
        rect.anchoredPosition=logicalTarget;
        motion.Sample(motion.Length,out var endpoint,out var heading);
        if (vehicleManager!=null) vehicleManager.SetTravelVisual(endpoint-logicalTarget,heading);
    }

    static void RoundedCorner(Vector2 corner, Vector2 incoming, Vector2 outgoing, float radius, float t, out Vector2 position, out Vector2 tangent)
    {
        Vector2 a = corner - incoming * radius, b = corner + outgoing * radius;
        position = (1-t)*(1-t)*a + 2*(1-t)*t*corner + t*t*b;
        tangent = ((1-t)*(corner-a) + t*(b-corner)).normalized;
    }

    bool CanCompleteDelivery()
    {
        if (TrainingSession.Active && !FirstDayTraining.AllowsDelivery) return false;
        if (deliveryManager == null || !deliveryManager.HasActiveDelivery()) return false;
        GridCell current = gridCells[vehicleRow, vehicleColumn];
        if(LogisticsPlan!=null&&!LogisticsPlan.IsNextDelivery(current))return false;
        if (!deliveryDestinations.Contains(current)) return false;
        if (freePose && Vector2.Distance(RecoveryVehiclePosition, CellPosition(current)) > cellSize * .48f) return false;
        if(current.DeliveryAddressLot!=null)
        {
            var side=new Vector2(current.DeliveryAddressLot.column-current.column,current.DeliveryAddressLot.row-current.row);
            if((!freePose&&Vector2.Dot(deliveryHeading,current.DeliveryHeading)<.9f) ||
                Vector2.Dot(RecoveryVehiclePosition-CellPosition(current),side)<cellSize*.1f)return false;
        }
        return true;
    }
    bool CheckDelivery()
    {
        if(!CanCompleteDelivery())return false;
        var current=gridCells[vehicleRow,vehicleColumn];
        deliveryDestinations.Remove(current);
        current.RestoreBaseType();
        deliveryManager.CompleteDelivery(current);
        ShowArrivalFeedback(current,true);
        waitingForReturnToCenter = !deliveryManager.HasActiveDelivery();
        return true;
    }

    void CheckReturnToCenter()
    {
        GridCell currentCell =
            gridCells[
                vehicleRow,
                vehicleColumn
            ];

        if (currentCell != distributionCenterCell)
        {
            return;
        }

        waitingForReturnToCenter = false;

        selectedPath = null;

        ClearRouteHighlight();
        if (routeInfoManager != null) routeInfoManager.ClearRouteInfo();
        Debug.Log("No Centro. Clique em Pegar pedido para iniciar outra entrega.");
        deliveryManager.Events?.Roadside?.ReturnedToCenter();
        LogisticsPlan?.ArrivedAtCenter();
        if(LogisticsPlan==null)deliveryManager.CompletePhaseAfterOperation();
    }

    public bool TryPrepareOrder(int requestedOrders = 1)
    {
        if (!IsAtDistributionCenter() || deliveryManager == null
            || !deliveryManager.CanTakeOrder() || deliveryDestinations.Count > 0) return false;

        originCell = distributionCenterCell;
        originCell.RestoreBaseType();
        ClearBlocks();
        ChooseRandomDestinations(requestedOrders);
        if (deliveryDestinations.Count == 0)
        {
                CreateRandomBlocks();
            Debug.LogWarning("Nenhum endereco acessivel para receber pedidos.");
            return false;
        }
        // Todos os destinos sao protegidos contra bloqueios e congestionamentos.
        CreateRandomBlocks();
        RestoreSpecialVisuals();
        if (weatherManager != null) weatherManager.GenerateWeather();
        if (costManager != null) costManager.StartNewDelivery();
        selectedPath = null;

        ClearRouteHighlight();
        if (vehicle != null) vehicle.transform.SetAsLastSibling();
        if (routeInfoManager != null) routeInfoManager.ClearRouteInfo();
        UpdateWorkshopState();
        UpdateDistributionCenterState();
        waitingForReturnToCenter = false;
        return true;
    }
}

