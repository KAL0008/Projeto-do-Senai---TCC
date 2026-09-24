using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class GridManager : MonoBehaviour
{
    public int columns = 25;
    public int rows = 13;

    public GameObject cellPrefab;
    public Transform gridParent;

    [Header("Vehicle")]
    public GameObject vehiclePrefab;
    public VehicleManager vehicleManager;

    [Header("Movement")]
    public float fallbackMoveSpeed = 300f;

    [Header("Congestion")]
    [Range(0.1f, 1f)]
    public float congestionSpeedMultiplier = 0.35f;
    public int congestionAmount = 3;

    [Header("Bloqueios")]
    public int blockedAmount = 1;

    [Header("Pathfinding")]
    public int normalRoadCost = 1;
    public int congestionCost = 5;

    [Header("Managers")]
    public MaintenanceManager maintenanceManager;
    public DeliveryManager deliveryManager;
    public CO2Manager co2Manager;
    public CostManager costManager;
    public RouteInfoManager routeInfoManager;
    public WeatherManager weatherManager;

    public float cellSize = 70f;

    private GridCell[,] gridCells;

    private GridCell selectedCell;
    private GridCell originCell;
    private GridCell destinationCell;
    private GridCell workshopCell;
    private GridCell distributionCenterCell;
    private GridCell previousDestinationCell;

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
        CreateGrid();
        CreateRoads();
        CreateWorkshop();
        CreateDistributionCenter();
        CreateFirstDelivery();
        CreateVehicle();

        CreateRandomCongestion();
        CreateRandomBlocks();

        if (weatherManager != null)
        {
            weatherManager.GenerateWeather();
        }

        if (routeInfoManager != null)
        {
            routeInfoManager.ClearRouteInfo();
        }

        if (costManager != null)
        {
            costManager.StartNewDelivery();
        }

        UpdateWorkshopState();
        UpdateDistributionCenterState();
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
        // Cria uma rua, pula duas linhas, cria outra rua.
        // Como o mapa tem 13 linhas, isso gera ruas em:
        // 0, 3, 6, 9 e 12.
        for (int row = 0; row < rows; row += 3)
        {
            for (int column = 0; column < columns; column++)
            {
                gridCells[row, column].SetBaseType(
                    GridCell.CellType.Road
                );
            }
        }

        // Cria uma rua, pula duas colunas, cria outra rua.
        // Como o mapa tem 25 colunas, isso gera ruas em:
        // 0, 3, 6, 9, 12, 15, 18, 21 e 24.
        for (int column = 0; column < columns; column += 3)
        {
            for (int row = 0; row < rows; row++)
            {
                gridCells[row, column].SetBaseType(
                    GridCell.CellType.Road
                );
            }
        }
    }

    void CreateWorkshop()
    {
        workshopCell =
            gridCells[6, 6];

        workshopCell.SetBaseType(
            GridCell.CellType.Workshop
        );
    }

    void CreateDistributionCenter()
    {
        distributionCenterCell =
            gridCells[6, 12];

        distributionCenterCell.SetBaseType(
            GridCell.CellType.DistributionCenter
        );

        CreateLockedMiniCenters();
    }

    void CreateLockedMiniCenters()
    {
        GridCell[] miniCenters =
        {
            gridCells[3, 3],
            gridCells[3, 21],
            gridCells[9, 3],
            gridCells[9, 21]
        };

        foreach (GridCell miniCenter in miniCenters)
        {
            miniCenter.SetBaseType(
                GridCell.CellType.MiniCenterLocked
            );
        }
    }

    void CreateFirstDelivery()
    {
        originCell =
            distributionCenterCell;

        destinationCell =
            gridCells[9, 18];

        previousDestinationCell = null;

        originCell.RestoreBaseType();

        destinationCell.SetTemporaryType(
            GridCell.CellType.Destination
        );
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

                if (cell == destinationCell)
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

            List<GridCell> testPath =
                FindPath(
                    currentCell,
                    destinationCell
                );

            if (testPath != null)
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

                if (cell == destinationCell)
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
        if (originCell != null)
        {
            originCell.SetTemporaryType(
                GridCell.CellType.Origin
            );
        }

        if (destinationCell != null)
        {
            destinationCell.SetTemporaryType(
                GridCell.CellType.Destination
            );
        }
    }

    void ChooseRandomDestination()
    {
        GridCell currentCell =
            gridCells[
                vehicleRow,
                vehicleColumn
            ];

        List<GridCell> possibleDestinations =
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

                if (cell == currentCell)
                {
                    continue;
                }

                if (
                    cell ==
                    previousDestinationCell
                )
                {
                    continue;
                }

                List<GridCell> testPath =
                    FindPath(
                        currentCell,
                        cell
                    );

                if (
                    testPath != null &&
                    testPath.Count > 0
                )
                {
                    possibleDestinations.Add(
                        cell
                    );
                }
            }
        }

        if (
            possibleDestinations.Count == 0
        )
        {
            Debug.LogError(
                "Nenhum destino válido foi encontrado."
            );

            return;
        }

        int randomIndex =
            Random.Range(
                0,
                possibleDestinations.Count
            );

        destinationCell =
            possibleDestinations[
                randomIndex
            ];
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
            deliveryManager.IsGameFinished()
        )
        {
            return;
        }

        if (
            waitingForReturnToCenter &&
            cell != distributionCenterCell
        )
        {
            return;
        }

        if (
            deliveryManager != null &&
            deliveryManager.IsDeliveryCompleted() &&
            !waitingForReturnToCenter
        )
        {
            return;
        }

        if (!IsWalkable(cell))
        {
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
            deliveryManager.IsGameFinished()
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

    void ShowRouteHighlight(
        List<GridCell> path
    )
    {
        ClearRouteHighlight();

        foreach (
            GridCell cell in path
        )
        {
            cell.HighlightRoute();

            highlightedPath.Add(
                cell
            );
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
            yield return StartCoroutine(
                MoveToCell(cell)
            );

            vehicleRow =
                cell.row;

            vehicleColumn =
                cell.column;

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

    void CheckDelivery()
    {
        if (
            vehicleRow !=
                destinationCell.row ||
            vehicleColumn !=
                destinationCell.column
        )
        {
            return;
        }

        if (destinationCell != null)
        {
            destinationCell.RestoreBaseType();
        }

        if (deliveryManager != null)
        {
            deliveryManager.CompleteDelivery();

            if (
                deliveryManager
                    .IsGameFinished()
            )
            {
                selectedPath = null;

                ClearRouteHighlight();

                if (routeInfoManager != null)
                {
                    routeInfoManager
                        .ClearRouteInfo();
                }

                return;
            }

            StartCoroutine(
                deliveryManager
                    .WaitForNextDelivery()
            );
        }

        waitingForReturnToCenter = true;
        selectedPath = null;
        ClearRouteHighlight();

        if (routeInfoManager != null)
        {
            routeInfoManager.ClearRouteInfo();
        }

        Debug.Log(
            "Entrega concluída. Retorne ao Centro de Distribuição para iniciar o próximo pedido."
        );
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

        StartCoroutine(
            PrepareNextDelivery()
        );
    }

    IEnumerator PrepareNextDelivery()
    {
        if (
            deliveryManager != null &&
            deliveryManager.IsGameFinished()
        )
        {
            yield break;
        }

        if (
            deliveryManager != null &&
            deliveryManager.IsGameFinished()
        )
        {
            yield break;
        }

        GridCell completedDestination =
            destinationCell;

        originCell.RestoreBaseType();

        if (destinationCell != null)
        {
            destinationCell.RestoreBaseType();
        }

        previousDestinationCell =
            completedDestination;

        destinationCell = null;

        originCell =
            distributionCenterCell;

        ClearBlocks();
        ClearCongestion();

        ChooseRandomDestination();

        CreateRandomCongestion();
        CreateRandomBlocks();

        originCell.RestoreBaseType();

        destinationCell.SetTemporaryType(
            GridCell.CellType.Destination
        );

        if (weatherManager != null)
        {
            weatherManager.GenerateWeather();
        }

        if (costManager != null)
        {
            costManager.StartNewDelivery();
        }

        selectedPath = null;

        ClearRouteHighlight();

        if (vehicle != null)
        {
            vehicle.transform
                .SetAsLastSibling();
        }

        if (routeInfoManager != null)
        {
            routeInfoManager
                .ClearRouteInfo();
        }

        UpdateWorkshopState();
        UpdateDistributionCenterState();

        if (deliveryManager != null)
        {
            deliveryManager.StartDelivery();
        }
    }
}