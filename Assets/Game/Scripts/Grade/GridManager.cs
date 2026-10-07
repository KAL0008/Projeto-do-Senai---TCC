using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class GridManager : MonoBehaviour
{
    [Header("Mapa por fase")]
    private int faseAtual = 1;
    public int FaseAtual => faseAtual;
    public int columns { get; private set; } = 15;
    public int rows { get; private set; } = 9;
    private bool mapaInicializado;

    // Chamar na entrada de uma fase, depois de reiniciar os gestores da partida.
    // Este metodo nao conclui fases nem altera metas, dinheiro ou desbloqueios.
    public void DefinirFase(int numeroDaFase)
    {
        if (numeroDaFase < 1 || numeroDaFase > 5)
        {
            Debug.LogError("A fase deve estar entre 1 e 5.");
            return;
        }
        if (isMoving)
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
        int[] larguras = { 15, 19, 23, 27, 31 };
        int[] alturas = { 9, 11, 13, 15, 17 };
        columns = larguras[faseAtual - 1];
        rows = alturas[faseAtual - 1];
    }

    void LimparMapa()
    {
        StopAllCoroutines();
        ClearRouteHighlight();
        selectedPath = null;
        SetRouteButtonVisible(false);
        selectedCell = null;
        congestedCells.Clear();
        blockedCells.Clear();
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
        vehicle = null;
        originCell = workshopCell = distributionCenterCell = null;
        workshopEntrance = null;
        fuelStationCell = fuelStationEntrance = null;
        deliveryDestinations.Clear();
        waitingForReturnToCenter = false;
        isMoving = false;
    }

    public GameObject cellPrefab;
    public Transform gridParent;

    [Header("Area reservada ao mapa")]
    public RectTransform mapArea;
    [Min(0f)] public float mapPadding = 12f;
    private RectTransform mapContent;
    private Vector2 mapBoundsSize;
    private Vector2 mapBoundsCenter;
    private readonly Vector3[] mapCorners = new Vector3[4];

    [Header("Vehicle")]
    public GameObject vehiclePrefab;
    public VehicleManager vehicleManager;

    [Header("Movement")]
    public float fallbackMoveSpeed = 300f;

    [Header("Congestion")]
    [Range(0.1f, 1f)]
    public float congestionSpeedMultiplier = 0.35f;
    // Quantidades automaticas por fase; nao dependem de valores antigos do Inspector.
    public int congestionAmount => faseAtual == 5 ? 12 : 2 * faseAtual + 1;

    public int blockedAmount => faseAtual;

    [Header("Pathfinding")]
    public int normalRoadCost = 1;
    public int congestionCost = 5;

    [Header("Managers")]
    public MaintenanceManager maintenanceManager;
    public DeliveryManager deliveryManager;
    public CO2Manager co2Manager;
    public CostManager costManager;
    public FuelManager fuelManager;
    public RouteInfoManager routeInfoManager;
    public WeatherManager weatherManager;

    [Header("Interface da rota")]
    public Button startRouteButton;

    public float cellSize = 70f;

    void Awake()
    {
        SetRouteButtonVisible(false);
    }

    void SetRouteButtonVisible(bool visible)
    {
        if (startRouteButton != null)
            startRouteButton.gameObject.SetActive(visible);
    }


    private GridCell[,] gridCells;

    private GridCell selectedCell;
    private GridCell originCell;
    private readonly List<GridCell> deliveryDestinations = new List<GridCell>();
    public int PendingOrderCount => deliveryDestinations.Count;
    public List<GridCell> GetPendingDestinations() { return new List<GridCell>(deliveryDestinations); }
    private GridCell workshopCell;
    private GridCell distributionCenterCell;

    private GameObject vehicle;

    private int vehicleRow;
    private int vehicleColumn;

    private bool isMoving = false;
    private bool waitingForReturnToCenter = false;

    private List<GridCell> selectedPath;

    private List<GridCell> highlightedPath =
        new List<GridCell>();

    private List<GridCell> congestedCells =
        new List<GridCell>();

    private List<GridCell> blockedCells =
        new List<GridCell>();

    void Start()
    {
        if (fuelManager == null) fuelManager = FindFirstObjectByType<FuelManager>();
        faseAtual = deliveryManager != null ? deliveryManager.FaseAtual : 1;
        InicializarMapa();
    }

    void InicializarMapa()
    {
        ConfigurarDimensoes();
        CreateGrid();
        CreateRoads();
        ConfigureRoadVisuals();
        CreateWorkshop();
        CreateFuelStation();
        CreateDistributionCenter();
        PrepareOrigin();
        CreateVehicle();
        ConfigureMapFit();
        CreateRandomCongestion();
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
        FitMapToArea();
    }

    void LateUpdate()
    {
        // Recalcula tambem ao redimensionar a janela ou mudar a resolucao.
        FitMapToArea();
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

        mapContent.localScale = new Vector3(scale, scale, 1f);
        mapContent.anchoredPosition = -mapBoundsCenter * scale;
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
                bool horizontal = IsRoadLine(row, centerRow, rows);
                bool vertical = IsRoadLine(column, centerColumn, columns);
                if (horizontal || vertical)
                    gridCells[row, column].SetBaseType(GridCell.CellType.Road);
            }
        }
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
                gridCells[r, c].ConfigureRoadVisual(
                    IsRoadPosition(r + 1, c), IsRoadPosition(r, c + 1),
                    IsRoadPosition(r - 1, c), IsRoadPosition(r, c - 1));
            }
        }
    }

    bool IsRoadPosition(int r, int c)
    {
        return r >= 0 && r < rows && c >= 0 && c < columns
            && gridCells[r, c].baseCellType == GridCell.CellType.Road;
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
        service = entrance = null;
        var lots = new List<GridCell>();
        for (int r = 0; r < rows; r++)
        {
            for (int c = 0; c < columns; c++)
            {
                GridCell lot = gridCells[r, c];
                if (lot.baseCellType != GridCell.CellType.Empty) continue;
                if (IsServiceEntrancePosition(r + 1, c) || IsServiceEntrancePosition(r - 1, c)
                    || IsServiceEntrancePosition(r, c + 1) || IsServiceEntrancePosition(r, c - 1)) lots.Add(lot);
            }
        }
        if (lots.Count == 0)
        {
            Debug.LogError("Nenhum lote com acesso disponivel para " + type);
            return;
        }
        service = lots[Random.Range(0, lots.Count)];
        int row = service.row;
        int col = service.column;
        var entrances = new List<GridCell>();
        if (IsServiceEntrancePosition(row + 1, col)) entrances.Add(gridCells[row + 1, col]);
        if (IsServiceEntrancePosition(row - 1, col)) entrances.Add(gridCells[row - 1, col]);
        if (IsServiceEntrancePosition(row, col + 1)) entrances.Add(gridCells[row, col + 1]);
        if (IsServiceEntrancePosition(row, col - 1)) entrances.Add(gridCells[row, col - 1]);
        entrance = entrances[Random.Range(0, entrances.Count)];
        service.SetBaseType(type);
        service.ConfigureRoadVisual(entrance.row > row, entrance.column > col,
            entrance.row < row, entrance.column < col);
    }

    bool IsServiceEntrancePosition(int row, int column)
    {
        return IsRoadPosition(row, column);
    }

    void CreateDistributionCenter()
    {
        distributionCenterCell = gridCells[rows / 2, columns / 2];
        distributionCenterCell.SetBaseType(GridCell.CellType.DistributionCenter);
    }

    void PrepareOrigin()
    {
        originCell = distributionCenterCell;
        deliveryDestinations.Clear();
        originCell.RestoreBaseType();
    }

    public bool IsAtDistributionCenter()
    {
        return mapaInicializado && !isMoving && distributionCenterCell != null
            && vehicleRow == distributionCenterCell.row
            && vehicleColumn == distributionCenterCell.column;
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

        RectTransform vehicleRect =
            vehicle.GetComponent<RectTransform>();

        RectTransform originRect =
            originCell.GetComponent<RectTransform>();

        vehicleRect.anchoredPosition =
            originRect.anchoredPosition;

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
    }

    void CreateRandomCongestion()
    {
        ClearCongestion();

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

                availableCells.Add(cell);
            }
        }

        int amount =
            Mathf.Min(
                congestionAmount,
                availableCells.Count
            );

        for (int i = 0; i < amount; i++)
        {
            int randomIndex =
                Random.Range(
                    0,
                    availableCells.Count
                );

            GridCell selectedCongestion =
                availableCells[randomIndex];

            availableCells.RemoveAt(
                randomIndex
            );

            selectedCongestion.SetBaseType(
                GridCell.CellType.Congested
            );

            congestedCells.Add(
                selectedCongestion
            );
        }

        RestoreSpecialVisuals();
    }

    void ClearCongestion()
    {
        foreach (
            GridCell cell in congestedCells
        )
        {
            if (cell != null)
            {
                cell.SetBaseType(
                    GridCell.CellType.Road
                );
            }
        }

        congestedCells.Clear();

        RestoreSpecialVisuals();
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
            if (AreWalkableCellsConnected(currentCell))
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
        reachable.Add(current);
        pending.Enqueue(current);
        while (pending.Count > 0)
        {
            foreach (GridCell neighbour in GetNeighbours(pending.Dequeue()))
                if (reachable.Add(neighbour)) pending.Enqueue(neighbour);
        }
        List<GridCell> candidates = new List<GridCell>();
        foreach (GridCell cell in gridCells)
            if (cell != current && cell.baseCellType == GridCell.CellType.Road && reachable.Contains(cell))
                candidates.Add(cell);

        // Nunca aceite menos pedidos do que foi exibido na prévia.
        int amount = Mathf.Clamp(requested, 1, 5);
        if (candidates.Count < amount) return;
        for (int i = 0; i < amount; i++)
        {
            int index = Random.Range(0, candidates.Count);
            deliveryDestinations.Add(candidates[index]);
            candidates.RemoveAt(index);
        }
    }

    public bool IsMoving()
    {
        return isMoving;
    }

    public void VehicleChanged()
    {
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

    public void SelectCell(
        GridCell cell
    )
    {
        if (isMoving)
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

        if (cell == null || !IsWalkable(cell))
        {
            selectedPath = null;
            SetRouteButtonVisible(false);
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
                cell
            );

        if (path == null)
        {
            selectedPath = null;
            SetRouteButtonVisible(false);

            ClearRouteHighlight();

            if (routeInfoManager != null)
            {
                routeInfoManager.ShowNoRoute();
            }

            return;
        }

        if (path.Count == 0)
        {
            selectedPath = null;
            SetRouteButtonVisible(false);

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

        selectedCell = cell;
        selectedPath = path;
        SetRouteButtonVisible(true);

        ShowRouteInformation(
            selectedPath
        );

        ShowRouteHighlight(
            selectedPath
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

        if (!HasFuelForRoute(selectedPath))
        {
            if (routeInfoManager != null) routeInfoManager.ShowInsufficientFuel();
            return;
        }

        if (
            maintenanceManager != null &&
            !maintenanceManager
                .CanCompleteRoute(
                    selectedPath.Count
                )
        )
        {
            if (routeInfoManager != null)
            {
                routeInfoManager
                    .ShowInsufficientCondition();
            }

            return;
        }

        if (routeInfoManager != null)
        {
            routeInfoManager
                .SetButtonState(true);
        }
    }

    public void StartSelectedRoute()
    {
        if (isMoving)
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

        if (!HasFuelForRoute(selectedPath))
        {
            if (routeInfoManager != null) routeInfoManager.ShowInsufficientFuel();
            return;
        }

        if (
            maintenanceManager != null &&
            !maintenanceManager
                .CanCompleteRoute(
                    selectedPath.Count
                )
        )
        {
            if (routeInfoManager != null)
            {
                routeInfoManager
                    .ShowInsufficientCondition();
            }

            return;
        }

        List<GridCell> pathToFollow =
            new List<GridCell>(
                selectedPath
            );

        selectedPath = null;
        SetRouteButtonVisible(false);

        ClearRouteHighlight();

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

    void ShowRouteHighlight(List<GridCell> path)
    {
        ClearRouteHighlight();
        if (path == null || path.Count == 0) return;

        GridCell start = gridCells[vehicleRow, vehicleColumn];
        start.HighlightRoute(null, path[0]);
        highlightedPath.Add(start);
        for (int i = 0; i < path.Count; i++)
        {
            GridCell previous = i == 0 ? start : path[i - 1];
            GridCell next = i + 1 < path.Count ? path[i + 1] : null;
            path[i].HighlightRoute(previous, next);
            highlightedPath.Add(path[i]);
        }
    }

    void ClearRouteHighlight()
    {
        foreach (
            GridCell cell in highlightedPath
        )
        {
            if (cell != null)
            {
                cell.RemoveRouteHighlight();
            }
        }

        highlightedPath.Clear();
    }

    void ShowRouteInformation(
        List<GridCell> path
    )
    {
        if (routeInfoManager == null)
        {
            return;
        }

        int distance =
            path.Count;

        int wearRequired = 0;

        if (maintenanceManager != null)
        {
            wearRequired =
                maintenanceManager
                    .CalculateRouteWear(
                        distance
                    );
        }

        int congestionCount = 0;

        foreach (
            GridCell cell in path
        )
        {
            if (cell.IsCongested())
            {
                congestionCount++;
            }
        }

        routeInfoManager.ShowRouteInfo(
            distance,
            wearRequired,
            congestionCount
        );
        if (fuelManager != null && vehicleManager != null
            && fuelManager.ConsumesFuel(vehicleManager.currentVehicle))
        {
            float perCell = fuelManager.GetConsumption(vehicleManager.currentVehicle);
            int reserve = GetServiceDistance(path[path.Count - 1]);
            routeInfoManager.ShowFuelRequirement(
                fuelManager.GetLabel(vehicleManager.currentVehicle),
                distance * perCell, reserve * perCell);
        }
    }

    public bool IsAtFuelStation()
    {
        return !isMoving && gridCells != null && fuelStationCell != null
            && gridCells[vehicleRow, vehicleColumn] == fuelStationCell;
    }

    public bool IsAtWorkshop()
    {
        return !isMoving && gridCells != null && workshopCell != null
            && gridCells[vehicleRow, vehicleColumn] == workshopCell;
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

    int GetServiceDistance(GridCell start)
    {
        var queue = new Queue<GridCell>();
        var distance = new Dictionary<GridCell, int>();
        queue.Enqueue(start);
        distance[start] = 0;
        while (queue.Count > 0)
        {
            GridCell cell = queue.Dequeue();
            if (cell == fuelStationCell || cell == distributionCenterCell) return distance[cell];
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

    int GetMovementCost(
        GridCell cell
    )
    {
        if (cell.IsCongested())
        {
            return congestionCost;
        }

        return normalRoadCost;
    }

    List<GridCell> FindPath(
        GridCell start,
        GridCell target
    )
    {
        List<GridCell> openList =
            new List<GridCell>();

        Dictionary<GridCell, int> cost =
            new Dictionary<GridCell, int>();

        Dictionary<GridCell, GridCell>
            cameFrom =
            new Dictionary<GridCell, GridCell>();

        openList.Add(start);

        cost[start] = 0;
        cameFrom[start] = null;

        while (openList.Count > 0)
        {
            GridCell current =
                GetLowestCostCell(
                    openList,
                    cost
                );

            openList.Remove(current);

            if (current == target)
            {
                break;
            }

            foreach (
                GridCell neighbour
                in GetNeighbours(current)
            )
            {
                int newCost =
                    cost[current] +
                    GetMovementCost(
                        neighbour
                    );

                if (
                    !cost.ContainsKey(
                        neighbour
                    ) ||
                    newCost <
                    cost[neighbour]
                )
                {
                    cost[neighbour] =
                        newCost;

                    cameFrom[neighbour] =
                        current;

                    if (
                        !openList.Contains(
                            neighbour
                        )
                    )
                    {
                        openList.Add(
                            neighbour
                        );
                    }
                }
            }
        }

        if (
            !cameFrom.ContainsKey(
                target
            )
        )
        {
            return null;
        }

        List<GridCell> path =
            new List<GridCell>();

        GridCell pathCell =
            target;

        while (pathCell != start)
        {
            path.Add(pathCell);

            pathCell =
                cameFrom[pathCell];
        }

        path.Reverse();

        return path;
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

        // Servicos sao destinos com entrada unica, nunca atalhos entre ruas.
        if (cell == workshopCell)
            neighbours.RemoveAll(neighbour => neighbour != workshopEntrance);
        else if (cell == fuelStationCell)
            neighbours.RemoveAll(neighbour => neighbour != fuelStationEntrance);
        else
        {
            if (cell != workshopEntrance) neighbours.Remove(workshopCell);
            if (cell != fuelStationEntrance) neighbours.Remove(fuelStationCell);
        }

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
        isMoving = true;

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

        foreach (
            GridCell cell in path
        )
        {
            if (fuelManager != null && !fuelManager.CanTravel(1)) break;
            yield return StartCoroutine(
                MoveToCell(cell)
            );

            vehicleRow =
                cell.row;

            vehicleColumn =
                cell.column;

            if (fuelManager != null) fuelManager.ConsumeCell();

            if (maintenanceManager != null)
            {
                maintenanceManager.AddWear();
            }

            if (co2Manager != null)
            {
                co2Manager.AddCO2();
            }

            if (costManager != null)
            {
                costManager.AddMovementCost();
            }

            bool delivered = CheckDelivery();
            // A ultima entrega encerra a rota nesse endereco.
            if (delivered && !deliveryManager.HasActiveDelivery()) break;
        }

        isMoving = false;

        UpdateWorkshopState();
        UpdateDistributionCenterState();

        if (routeInfoManager != null)
        {
            routeInfoManager.ClearRouteInfo();
        }

        if (waitingForReturnToCenter)
        {
            CheckReturnToCenter();
        }
        else
        {
            CheckDelivery();
        }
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

    IEnumerator MoveToCell(
        GridCell cell
    )
    {
        RectTransform vehicleRect =
            vehicle.GetComponent<RectTransform>();

        RectTransform cellRect =
            cell.GetComponent<RectTransform>();

        Vector2 targetPosition =
            cellRect.anchoredPosition;

        if (vehicleManager != null)
            vehicleManager.FaceDirection(targetPosition - vehicleRect.anchoredPosition);

        float currentSpeed =
            fallbackMoveSpeed;

        if (vehicleManager != null)
        {
            currentSpeed =
                vehicleManager.GetSpeed();
        }

        if (weatherManager != null)
        {
            currentSpeed *=
                weatherManager
                    .GetSpeedMultiplier();
        }

        if (cell.IsCongested())
        {
            currentSpeed *=
                congestionSpeedMultiplier;
        }

        while (
            Vector2.Distance(
                vehicleRect.anchoredPosition,
                targetPosition
            ) > 0.1f
        )
        {
            vehicleRect.anchoredPosition =
                Vector2.MoveTowards(
                    vehicleRect.anchoredPosition,
                    targetPosition,
                    currentSpeed *
                    Time.deltaTime
                );

            yield return null;
        }

        vehicleRect.anchoredPosition =
            targetPosition;
    }

    bool CheckDelivery()
    {
        if (deliveryManager == null || !deliveryManager.HasActiveDelivery()) return false;
        GridCell current = gridCells[vehicleRow, vehicleColumn];
        if (!deliveryDestinations.Remove(current)) return false;
        current.RestoreBaseType();
        deliveryManager.CompleteDelivery(current);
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
        SetRouteButtonVisible(false);
        ClearRouteHighlight();
        if (routeInfoManager != null) routeInfoManager.ClearRouteInfo();
        Debug.Log("No Centro. Clique em Pegar pedido para iniciar outra entrega.");
    }

    public bool TryPrepareOrder(int requestedOrders = 1)
    {
        if (!IsAtDistributionCenter() || deliveryManager == null
            || !deliveryManager.CanTakeOrder() || deliveryDestinations.Count > 0) return false;

        originCell = distributionCenterCell;
        originCell.RestoreBaseType();
        ClearBlocks();
        ClearCongestion();
        ChooseRandomDestinations(requestedOrders);
        if (deliveryDestinations.Count == 0)
        {
            CreateRandomCongestion();
            CreateRandomBlocks();
            Debug.LogWarning("Nenhum endereco acessivel para receber pedidos.");
            return false;
        }
        // Todos os destinos sao protegidos contra bloqueios e congestionamentos.
        CreateRandomCongestion();
        CreateRandomBlocks();
        RestoreSpecialVisuals();
        if (weatherManager != null) weatherManager.GenerateWeather();
        if (costManager != null) costManager.StartNewDelivery();
        selectedPath = null;
        SetRouteButtonVisible(false);
        ClearRouteHighlight();
        if (vehicle != null) vehicle.transform.SetAsLastSibling();
        if (routeInfoManager != null) routeInfoManager.ClearRouteInfo();
        UpdateWorkshopState();
        UpdateDistributionCenterState();
        waitingForReturnToCenter = false;
        return true;
    }
}
