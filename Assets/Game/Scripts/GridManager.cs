using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class GridManager : MonoBehaviour
{
    public int columns = 9;
    public int rows = 9;

    public GameObject cellPrefab;
    public Transform gridParent;

    [Header("Vehicle")]
    public GameObject vehiclePrefab;

    [Header("Movement")]
    public float moveSpeed = 300f;

    [Header("Congestion")]
    [Range(0.1f, 1f)]
    public float congestionSpeedMultiplier = 0.35f;

    [Header("Pathfinding")]
    public int normalRoadCost = 1;
    public int congestionCost = 5;

    [Header("Managers")]
    public EnergyManager energyManager;
    public DeliveryManager deliveryManager;
    public CO2Manager co2Manager;
    public RouteInfoManager routeInfoManager;

    public float cellSize = 70f;

    private GridCell[,] gridCells;

    private GridCell selectedCell;
    private GridCell originCell;
    private GridCell destinationCell;
    private GridCell rechargeCell;

    private GameObject vehicle;

    private int vehicleRow;
    private int vehicleColumn;

    private bool isMoving = false;

    private int deliveryNumber = 0;

    private List<GridCell> selectedPath;

    private List<GridCell> highlightedPath =
        new List<GridCell>();

    void Start()
    {
        CreateGrid();
        CreateRoads();
        CreateCongestion();
        CreateRechargeStation();
        CreateFirstDelivery();
        CreateVehicle();

        if (routeInfoManager != null)
        {
            routeInfoManager.ClearRouteInfo();
        }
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
        for (
            int column = 1;
            column <= 7;
            column++
        )
        {
            gridCells[1, column].SetType(
                GridCell.CellType.Road
            );

            gridCells[4, column].SetType(
                GridCell.CellType.Road
            );

            gridCells[7, column].SetType(
                GridCell.CellType.Road
            );
        }

        for (
            int row = 1;
            row <= 7;
            row++
        )
        {
            gridCells[row, 1].SetType(
                GridCell.CellType.Road
            );

            gridCells[row, 4].SetType(
                GridCell.CellType.Road
            );

            gridCells[row, 7].SetType(
                GridCell.CellType.Road
            );
        }
    }

    void CreateCongestion()
    {
        gridCells[1, 4].SetType(
            GridCell.CellType.Congested
        );

        gridCells[4, 7].SetType(
            GridCell.CellType.Congested
        );

        gridCells[7, 4].SetType(
            GridCell.CellType.Congested
        );
    }

    void CreateRechargeStation()
    {
        rechargeCell =
            gridCells[4, 4];

        rechargeCell.SetType(
            GridCell.CellType.Recharge
        );
    }

    void CreateFirstDelivery()
    {
        originCell =
            gridCells[1, 1];

        destinationCell =
            gridCells[7, 7];

        originCell.SetType(
            GridCell.CellType.Origin
        );

        destinationCell.SetType(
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
            deliveryManager.IsDeliveryCompleted()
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

        if (
            energyManager != null &&
            !energyManager.HasEnoughEnergy(
                selectedPath.Count
            )
        )
        {
            selectedPath = null;

            if (routeInfoManager != null)
            {
                routeInfoManager
                    .ShowInsufficientEnergy();
            }

            return;
        }

        Debug.Log(
            "Rota inteligente selecionada. " +
            "Aguardando confirmação."
        );
    }

    public void StartSelectedRoute()
    {
        if (isMoving)
        {
            return;
        }

        if (
            selectedPath == null ||
            selectedPath.Count == 0
        )
        {
            Debug.Log(
                "Nenhuma rota selecionada."
            );

            return;
        }

        if (
            energyManager != null &&
            !energyManager.HasEnoughEnergy(
                selectedPath.Count
            )
        )
        {
            selectedPath = null;

            ClearRouteHighlight();

            if (routeInfoManager != null)
            {
                routeInfoManager
                    .ShowInsufficientEnergy();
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
            FollowPath(pathToFollow)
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

            highlightedPath.Add(cell);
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

        int energyRequired = 0;

        if (energyManager != null)
        {
            energyRequired =
                energyManager
                    .CalculateEnergyCost(
                        distance
                    );
        }

        int congestionCount = 0;

        foreach (
            GridCell cell in path
        )
        {
            if (
                cell.cellType ==
                GridCell.CellType.Congested
            )
            {
                congestionCount++;
            }
        }

        routeInfoManager.ShowRouteInfo(
            distance,
            energyRequired,
            congestionCount
        );
    }

    bool IsWalkable(
        GridCell cell
    )
    {
        return
            cell.cellType ==
                GridCell.CellType.Road ||

            cell.cellType ==
                GridCell.CellType.Origin ||

            cell.cellType ==
                GridCell.CellType.Destination ||

            cell.cellType ==
                GridCell.CellType.Recharge ||

            cell.cellType ==
                GridCell.CellType.Congested;
    }

    int GetMovementCost(
        GridCell cell
    )
    {
        if (
            cell.cellType ==
            GridCell.CellType.Congested
        )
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
            !cameFrom.ContainsKey(target)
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
            gridCells[row, column];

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

            if (energyManager != null)
            {
                energyManager
                    .ConsumeEnergy();
            }

            if (co2Manager != null)
            {
                co2Manager.AddCO2();
            }

            CheckRecharge();
        }

        isMoving = false;

        if (routeInfoManager != null)
        {
            routeInfoManager
                .ClearRouteInfo();
        }

        CheckDelivery();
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
            moveSpeed;

        if (
            cell.cellType ==
            GridCell.CellType.Congested
        )
        {
            currentSpeed =
                moveSpeed *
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

    void CheckRecharge()
    {
        if (
            vehicleRow ==
                rechargeCell.row &&
            vehicleColumn ==
                rechargeCell.column
        )
        {
            if (energyManager != null)
            {
                energyManager.Recharge();
            }
        }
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

        if (deliveryManager != null)
        {
            deliveryManager
                .CompleteDelivery();
        }

        StartCoroutine(
            PrepareNextDelivery()
        );
    }

    IEnumerator PrepareNextDelivery()
    {
        if (deliveryManager != null)
        {
            yield return StartCoroutine(
                deliveryManager
                    .WaitForNextDelivery()
            );
        }
        else
        {
            yield return
                new WaitForSeconds(2f);
        }

        RestoreCell(originCell);
        RestoreCell(destinationCell);

        originCell =
            gridCells[
                vehicleRow,
                vehicleColumn
            ];

        if (
            originCell !=
            rechargeCell
        )
        {
            originCell.SetType(
                GridCell.CellType.Origin
            );
        }

        deliveryNumber++;

        if (deliveryNumber == 1)
        {
            destinationCell =
                gridCells[4, 1];
        }
        else if (
            deliveryNumber == 2
        )
        {
            destinationCell =
                gridCells[1, 7];
        }
        else if (
            deliveryNumber == 3
        )
        {
            destinationCell =
                gridCells[7, 4];
        }
        else
        {
            deliveryNumber = 0;

            destinationCell =
                gridCells[7, 7];
        }

        destinationCell.SetType(
            GridCell.CellType.Destination
        );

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

        if (deliveryManager != null)
        {
            deliveryManager
                .StartDelivery();
        }
    }

    void RestoreCell(
        GridCell cell
    )
    {
        if (cell == null)
        {
            return;
        }

        if (cell == rechargeCell)
        {
            cell.SetType(
                GridCell.CellType.Recharge
            );
        }
        else
        {
            cell.SetType(
                GridCell.CellType.Road
            );
        }
    }
}