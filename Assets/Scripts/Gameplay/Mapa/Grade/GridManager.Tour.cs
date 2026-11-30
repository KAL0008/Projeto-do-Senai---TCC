using System.Collections.Generic;

public partial class GridManager
{
    bool plannedTourApplied, followingDeliveryTour;
    public bool HasAppliedDeliveryTour => plannedTourApplied;
    public bool ApplyDeliveryTour(IReadOnlyList<GridCell> priorities, bool shortest, out string reason, bool notify=true)
    {
        reason = "";
        if (TrainingSession.Active && !FirstDayTraining.AllowsRouteGeneration)
        { reason = "Pratique o desenho com a Capi antes de gerar a rota."; return false; }
        if (LogisticsPlan != null && LogisticsPlan.HasConfirmedPlan)
        { reason = "Use Replanejar rota para alterar o caminho confirmado."; return false; }
        if (!HasMap || IsMoving() || IsVehicleDisabled || DrawingRoute
            || deliveryManager == null || !deliveryManager.HasActiveDelivery()&&(LogisticsPlan==null||!LogisticsPlan.OperationActive))
        { reason = "Pare o veículo e aceite uma carga para planejar."; return false; }
        if(!TryGenerateOperationDraft(priorities,shortest,out var path,out reason))return false;
        var validation=ValidateOperationDraft(path);
        if(!validation.valid){reason=validation.reason;return false;}
        if (selectedCell != null) selectedCell.Deselect();
        preferShortestRoute = shortest;
        customRouteSelected = false;
        selectedPath = new List<GridCell>(path);
        selectedCell = distributionCenterCell;
        selectedCell.Select();
        plannedTourApplied = true;
        LogisticsPlan?.DraftChanged();
        ShowRouteHighlight(selectedPath);
        ShowRouteInformation(selectedPath);
        UpdateRouteButtonForCondition();
        routeInfoManager?.SetPlannerOpen(true);
        TrainingSession.Signal("route.reviewed.valid");
        if(notify)deliveryManager.ShowOperationNotice("Plano aplicado: " + string.Join(" → ", validation.expectedNumbers)
            + " → Centro. Confira a reserva antes de iniciar. A conclusão da fase encerra a operação.");
        return true;
    }
}
