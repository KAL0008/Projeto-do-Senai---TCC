using System.Collections.Generic;
using UnityEngine;
public partial class GridManager
{
    bool customRouteSelected;
    GridCell customRouteOrigin;
    public RouteSketchController RouteSketch => Navigation!=null?Navigation.GetComponent<RouteSketchController>():null;
    public bool DrawingRoute => RouteSketch!=null&&RouteSketch.IsDrawing;
    public IReadOnlyList<GridCell> PlannedRoute => selectedPath;
    public GridCell CellAtMapPosition(Vector2 point)=>GetCell(Mathf.RoundToInt(point.y/cellSize+(rows-1)*.5f),Mathf.RoundToInt(point.x/cellSize+(columns-1)*.5f));
    public bool CanSketchStep(GridCell from,GridCell to)=>from!=null&&to!=null&&GetNeighbours(from).Contains(to);
    internal bool CanSketchTurnaround(GridCell previous, GridCell cell)
    {
        if (previous == null || cell == null || previous.ServiceEntrance != null || cell.ServiceEntrance != null)
            return false;
        if (cell.DeliveryAddressLot != null && !RequiresDeliveryTurn(previous, cell)) return false;
        int dr = cell.row - previous.row, dc = cell.column - previous.column;
        if (Mathf.Abs(dr) + Mathf.Abs(dc) != 1) return false;
        var ahead = GetCell(cell.row + dr, cell.column + dc);
        var sideA = GetCell(cell.row + dc, cell.column + dr);
        var sideB = GetCell(cell.row - dc, cell.column - dr);
        if (ahead == null || !ahead.IsWalkable() || ahead.ServiceEntrance != null ||
            (sideA != null && sideA.IsWalkable()) || (sideB != null && sideB.IsWalkable())) return false;
        foreach (var neighbour in GetNeighbours(cell))
            if (neighbour.ServiceEntrance == cell) return false;
        return true;
    }

    public bool IsSketchLane(GridCell from, GridCell to, Vector2 point, bool returning = false)
    {
        if (from.ServiceEntrance != null || to.ServiceEntrance != null) return true;
        Vector2 direction = (CellPosition(to) - CellPosition(from)).normalized;
        int dr = Mathf.RoundToInt(direction.y), dc = Mathf.RoundToInt(direction.x);
        var sideA = GetCell(to.row + dc, to.column + dr);
        var sideB = GetCell(to.row - dc, to.column - dr);
        if (!returning && ((sideA != null && sideA.IsWalkable()) || (sideB != null && sideB.IsWalkable()))) return true;
        Vector2 right = TrafficRoadNetwork.RightLane(direction, 1).normalized;
        return Vector2.Dot(point - CellPosition(to), right) >= cellSize * (returning ? .08f : -.045f);
    }
    public void PreviewSketch(List<GridCell> path){ShowRouteHighlight(path, includeEndpointDeliveryTurn: false);}
    public void RestoreRoutePreview()
    {
        if (selectedPath != null) ShowRouteHighlight(selectedPath, includeEndpointDeliveryTurn: customRouteSelected || plannedTourApplied);
        else ClearRouteHighlight();
    }
    public bool ValidateSketch(IReadOnlyList<GridCell> path,out string reason)
    {
        reason="";
        if(!HasMap||deliveryManager==null||!deliveryManager.HasPhaseStarted()||deliveryManager.IsPhaseCompleted()||IsMoving()||IsVehicleDisabled){reason="Pare o veículo para planejar.";return false;}
        if(path==null||path.Count==0){reason="Desenhe pelas ruas a partir do veículo.";return false;}
        var previous=VehicleCell;
        GridCell beforePrevious = null;
        foreach(var cell in path)
        {
            if(cell==null||GetCell(cell.row,cell.column)!=cell||!CanSketchStep(previous,cell)){reason="A rota precisa seguir ruas conectadas, sem cruzar lotes ou bloqueios.";return false;}
            if (cell == beforePrevious && !CanSketchTurnaround(cell, previous))
            { reason = "Faça a volta por um quarteirão ou use um trecho reto sem cruzamento para retornar."; return false; }
            beforePrevious = previous;
            previous=cell;
        }
        var end=path[path.Count-1];var before=path.Count>1?path[path.Count-2]:VehicleCell;
        if(end.DeliveryAddressLot!=null&&!ServesAddress(before,end)&&!RequiresDeliveryTurn(before,end))
        {reason="Chegue à entrega pelo lado da casa. Continue o desenho até a faixa correta.";return false;}
        return true;
    }
    public bool ApplySketchedRoute(List<GridCell> path,out string reason)
    {
        var validation=ValidateOperationDraft(path);reason=validation.reason;
        if(!validation.valid)return false;
        if(selectedCell!=null)selectedCell.Deselect();
        selectedPath=new List<GridCell>(path);selectedCell=selectedPath[selectedPath.Count-1];selectedCell.Select();
        customRouteSelected=true;customRouteOrigin=VehicleCell;
        plannedTourApplied=deliveryManager.HasActiveDelivery()||LogisticsPlan!=null&&LogisticsPlan.OperationActive;
        LogisticsPlan?.DraftChanged();
        ShowRouteHighlight(selectedPath);ShowRouteInformation(selectedPath);UpdateRouteButtonForCondition();
        routeInfoManager?.SetPlannerOpen(true);
        deliveryManager.ShowOperationNotice(ManualDriver!=null&&ManualDriver.ManualEnabled?"Sua rota foi marcada. Siga o traço com WASD ou setas.":"Sua rota foi marcada. Confira a prévia e inicie quando estiver pronto.");
        return true;
    }
}
