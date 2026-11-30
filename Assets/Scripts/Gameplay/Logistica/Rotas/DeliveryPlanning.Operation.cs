using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public sealed class OperationPlanRecord
{
    public RouteEstimate estimate;
    public int predictedOnTime;
    public float deadline;
    public string vehicle;
    public List<Vector2Int> waypoints=new List<Vector2Int>();
    public List<int> deliveryNumbers=new List<int>();
}

public sealed partial class DeliveryPlanning
{
    [Serializable] public sealed class Operation
    {
        public List<OperationPlanRecord> plans=new List<OperationPlanRecord>();
        public float seconds,co2,wear,costBaseline,actualCost,trafficWaitSeconds;
        public int cells,delivered,onTime,congestedCells;
        public bool started,completed;
    }
    public Operation ActiveOperation {get;private set;}
    public OperationReportView reportView;
    public readonly List<Operation> CompletedOperations=new List<Operation>();
    readonly List<GridCell> confirmedPath=new List<GridCell>(),confirmedStops=new List<GridCell>();
    GridCell confirmedOrigin;
    VehicleManager.VehicleType confirmedVehicle;
    int pathCursor,stopCursor;
    bool confirmed;
    public bool SafeStopRequested {get;private set;}
    float nextLockNotice;
    public bool OperationActive=>ActiveOperation!=null&&!ActiveOperation.completed;
    public bool HasConfirmedPlan=>OperationActive&&confirmed;
    public bool MovementLocked=>OperationActive&&!confirmed;
    public bool NeedsReturn=>OperationActive;
    public bool HasDeparted=>OperationActive&&ActiveOperation.started;
    public int RemainingWaypoints=>confirmedPath.Count-pathCursor;
    public List<GridCell> UpcomingPath()
    {
        var result=new List<GridCell>();
        if(HasConfirmedPlan)for(int i=pathCursor;i<confirmedPath.Count;i++)result.Add(confirmedPath[i]);
        return result;
    }
    public string PlanStatus {get;private set;}="";

    void Update()
    {
        if(!OperationActive)return;
        if(ActiveOperation.started&&!grid.GameplaySuspended){ActiveOperation.seconds+=Time.deltaTime;if(grid.IsWaitingForTraffic)ActiveOperation.trafficWaitSeconds+=Time.deltaTime;}
        if(confirmed&&grid.vehicleManager.currentVehicle!=confirmedVehicle)InvalidateConfirmation("Veículo alterado. Revise e confirme novamente o planejamento.");
    }
    void OnSequenceChanged()
    {
        Refresh();
        if(OperationActive&&!HasDeparted)InvalidateConfirmation("Sequência alterada. Confirme o planejamento atualizado.");
        grid.RefreshDeliveryFocus();
    }
    public void CargoAccepted()
    {
        
        ActiveOperation=new Operation{costBaseline=deliveries.costManager!=null?deliveries.costManager.GetTotalCost():0};
        confirmedPath.Clear();confirmedStops.Clear();pathCursor=stopCursor=0;confirmed=false;
        SafeStopRequested=false;
        PlanStatus="Planeje todas as entregas e confirme a rota para liberar a saída.";Refresh();grid.RefreshDeliveryFocus();routes.SetPlannerOpen(true);
    }
    public void DraftChanged()
    {if(OperationActive)InvalidateConfirmation("Traçado alterado. Revise e confirme o novo caminho.");}
    public void InvalidateConfirmation(string reason)
    {confirmed=false;PlanStatus=reason;grid.ManualDriver?.RequireRelease();}
    public bool ConfirmPlan(out string reason)
    {
        reason="";
        if(TrainingSession.Active&&!FirstDayTraining.AllowsConfirmation)
        {reason="Siga a orientação da Capi antes de confirmar.";return false;}
        if(!OperationActive||grid.IsMoving()||grid.DrawingRoute||grid.RecoveryActive)
        {reason="Pare o veículo e conclua a edição para confirmar.";return false;}
        var validation=grid.ValidateOperationDraft(grid.PlannedRoute);
        if(!validation.valid){reason=validation.reason;return false;}
        if(!grid.ValidateOperationResources(grid.PlannedRoute,out reason))return false;
        if(HasConfirmedPlan){reason="O plano atual já está confirmado.";return true;}
        routes.RefreshTourPriorities();
        confirmedPath.Clear();confirmedPath.AddRange(grid.PlannedRoute);
        confirmedStops.Clear();confirmedStops.AddRange(routes.TourPriorities);
        pathCursor=stopCursor=0;confirmedOrigin=grid.VehicleCell;confirmedVehicle=grid.vehicleManager.currentVehicle;
        var record=new OperationPlanRecord{estimate=grid.EstimateRoute(confirmedPath),deadline=deliveries.GetCurrentDeliveryTime(),vehicle=grid.vehicleManager.GetVehicleName()};
        var combined=record.estimate;
        combined.seconds+=ActiveOperation.seconds;combined.cells+=ActiveOperation.cells;combined.co2+=ActiveOperation.co2;combined.wear+=Mathf.RoundToInt(ActiveOperation.wear);
        combined.cost+=grid.EstimatePlannedServices(confirmedPath)+Mathf.Max(0,(deliveries.costManager!=null?deliveries.costManager.GetTotalCost():0)-ActiveOperation.costBaseline);
        record.estimate=combined;record.predictedOnTime=ActiveOperation.onTime;
        foreach(var cell in confirmedPath)record.waypoints.Add(new Vector2Int(cell.column,cell.row));
        foreach(var cell in confirmedStops)record.deliveryNumbers.Add(cell.DeliveryNumber);
        foreach(float arrival in grid.GetDraftArrivalSeconds(confirmedPath))if(arrival<record.deadline)record.predictedOnTime++;
        ActiveOperation.plans.Add(record);confirmed=true;
        grid.RefreshDeliveryFocus();
        TrainingSession.Signal(HasDeparted ? "plan.reconfirmed" : "plan.confirmed");PlanStatus="Plano confirmado. Saída liberada.";
        grid.ManualDriver?.RequireRelease();grid.RefreshOperationControls();routes.SetPlannerOpen(false);deliveries.ShowOperationNotice(PlanStatus);return true;
    }
    public bool AllowMovement(bool notify=true)
    {
        if(!OperationActive)return true;
        if(confirmed&&grid.vehicleManager.currentVehicle==confirmedVehicle)return true;
        if(confirmed)InvalidateConfirmation("Veículo alterado. Confirme novamente o plano.");
        if(notify&&Time.unscaledTime>=nextLockNotice)
        {deliveries.ShowOperationNotice(PlanStatus.Length>0?PlanStatus:"Confirme o planejamento para liberar a saída.");routes.SetPlannerOpen(true);nextLockNotice=Time.unscaledTime+2;}
        return false;
    }
    public void ExecutionStarted(){if(HasConfirmedPlan)ActiveOperation.started=true;}
    internal bool TryCopyGuidePath(List<GridCell> path)
    {
        path.Clear();
        if (!HasConfirmedPlan) return false;
        var expected = pathCursor == 0 ? confirmedOrigin : confirmedPath[pathCursor - 1];
        if (grid.VehicleCell != expected) return false;
        for (int i = pathCursor; i < confirmedPath.Count; i++) path.Add(confirmedPath[i]);
        return true;
    }

    public bool TryGetAutomaticPath(out List<GridCell> path,out string reason)
    {
        path=new List<GridCell>();reason="";
        if(!AllowMovement(false)){reason=PlanStatus;return false;}
        if(!OperationActive)return false;
        var expected=pathCursor==0?confirmedOrigin:confirmedPath[pathCursor-1];
        if(grid.VehicleCell!=expected)
        {reason="O veículo saiu do caminho confirmado. Retorne ao último trecho ou replaneje a partir daqui.";return false;}
        var previous=grid.VehicleCell;
        for(int i=pathCursor;i<confirmedPath.Count;i++)
        {
            var cell=confirmedPath[i];
            if(!grid.CanSketchStep(previous,cell)){reason="O caminho confirmado está interrompido. Replaneje a rota.";InvalidateConfirmation(reason);return false;}
            path.Add(cell);previous=cell;
        }
        for (int i = stopCursor; i < confirmedStops.Count; i++)
        {
            var stop = confirmedStops[i];
            if (i == stopCursor && stop == grid.VehicleCell && grid.CanHandOverDelivery) continue;
            if (grid.RouteServesDelivery(grid.VehicleCell, path, stop)) continue;
            reason = stop == grid.VehicleCell
                ? "Há uma entrega pendente nesta parada. Confirme no modo manual ou replaneje a passagem pelo endereço."
                : "Uma entrega ficou para trás. Replaneje a partir daqui para atender os pedidos restantes.";
            return false;
        }
        if(path.Count==0){reason="O percurso confirmado já foi percorrido.";return false;}
        return true;
    }
    public bool IsExpectedStep(GridCell cell)=>!OperationActive||HasConfirmedPlan&&pathCursor<confirmedPath.Count&&confirmedPath[pathCursor]==cell;
    public void ObservePosition(GridCell cell)
    {if(HasConfirmedPlan&&pathCursor<confirmedPath.Count&&confirmedPath[pathCursor]==cell)pathCursor++;}
    public GridCell NextConfirmedDelivery => HasConfirmedPlan && stopCursor < confirmedStops.Count
        ? confirmedStops[stopCursor] : null;
    public bool IsNextDelivery(GridCell cell) => !OperationActive || cell != null && cell == NextConfirmedDelivery;
    public void Delivered(GridCell cell,bool late)
    {
        if(!OperationActive||!IsNextDelivery(cell))return;
        stopCursor++;ActiveOperation.delivered++;if(!late)ActiveOperation.onTime++;
        PlanStatus=stopCursor>=confirmedStops.Count?"Entregas concluídas. Siga o retorno confirmado ao Centro.":"Siga para a próxima parada do plano.";
        grid.RefreshDeliveryFocus();
    }
    public void RecordMovement(float emitted,int wear,bool congested)
    {
        if(!OperationActive||!ActiveOperation.started)return;
        if(grid.ManualDriver!=null&&!grid.ManualDriver.ManualEnabled)TrainingSession.Signal("driving.automatic.moved");
        ActiveOperation.cells++;ActiveOperation.co2+=Mathf.Max(0,emitted);ActiveOperation.wear+=Mathf.Max(0,wear);if(congested)ActiveOperation.congestedCells++;
    }
    public bool BeginReplanning(out string reason)
    {
        reason="";
        if (TrainingSession.Active && !FirstDayTraining.AllowsReplanning)
        {reason="Conclua a prática de condução antes de replanejar.";return false;}
        if(!OperationActive||grid.IsMoving()||grid.IsConfirmingDelivery||grid.RecoveryActive||grid.DrawingRoute||!grid.SafePlanningStop&&HasConfirmedPlan)
        {reason="Pare o veículo em segurança para replanejar.";return false;}
        SafeStopRequested=false;InvalidateConfirmation("Replanejamento em andamento. O prazo e os recursos da operação foram preservados.");
        grid.CancelSelectedRoute();Refresh();TrainingSession.Signal("replanning.opened");grid.RouteSketch?.Begin();return true;
    }
    public void RequestSafeReplanning()
    {
        if(!OperationActive||grid.DrawingRoute||grid.RecoveryActive)return;
        if(grid.ManualDriver!=null&&grid.ManualDriver.ManualEnabled)grid.StopFreeDriving();
        if(!grid.IsMoving()){if(!BeginReplanning(out var reason))deliveries.ShowOperationNotice(reason);return;}
        SafeStopRequested=true;deliveries.ShowOperationNotice("O veículo vai parar no próximo trecho seguro para replanejar.");
    }
    public void ArrivedAtCenter()
    {
        if(!OperationActive||!ActiveOperation.started||deliveries.HasActiveDelivery()||grid.VehicleCell!=grid.DistributionCenter)return;
        ActiveOperation.actualCost=Mathf.Max(0,(deliveries.costManager!=null?deliveries.costManager.GetTotalCost():0)-ActiveOperation.costBaseline);
        ActiveOperation.completed=true;confirmed=false;TrainingSession.Signal("operation.returned");CompletedOperations.Add(ActiveOperation);PlanStatus="Operação concluída no Centro.";
        OperationArchive.Save(ActiveOperation);
        if(reportView!=null)reportView.Show(this,ActiveOperation);else deliveries.CompletePhaseAfterOperation();
    }
}
