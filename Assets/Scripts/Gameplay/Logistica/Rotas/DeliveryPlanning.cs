using System.Collections.Generic;
using UnityEngine;

// Draft organisation layered over the existing cargo and navigation systems.
// This stage deliberately has no authority to confirm or execute a route.
[DisallowMultipleComponent]
public sealed partial class DeliveryPlanning : MonoBehaviour
{
    public GridManager grid;
    public DeliveryManager deliveries;
    public RouteInfoManager routes;
    public sealed class Stop
    {
        public GridCell destination;
        public int spaces, actualPosition;
        public float deadline, arrivalSeconds, payment;
        public RouteEstimate prefix;
    }
    public sealed class Snapshot
    {
        public readonly List<Stop> stops=new List<Stop>();
        public readonly List<GridCell> suggestedPath=new List<GridCell>();
        public RouteEstimate total;
        public bool reachable,returnAvailable,compatible,orderDiffers;
        public float revenue,energyRequired,energyAvailable,conditionAfter;
        public string vehicle="",energyLabel="",warning="";
    }
    public Snapshot Current {get;private set;}=new Snapshot();
    readonly List<GridCell> numberedStops=new List<GridCell>();
    public int SelectedIndex {get;private set;}=-1;
    public GridCell SelectedDestination {get;private set;}
    public int Revision {get;private set;}
    public bool CanEdit=>grid!=null&&deliveries!=null&&routes!=null&&grid.HasMap&&!grid.IsMoving()&&!grid.DrawingRoute&&!grid.RecoveryActive&&deliveries.HasActiveDelivery();
    void OnEnable(){if(routes!=null)routes.TourOrderChanged+=OnSequenceChanged;}
    public void Refresh()
    {
        var state=new Snapshot();
        if(grid==null||routes==null||deliveries==null||!grid.HasMap||grid.IsMoving()||!deliveries.HasActiveDelivery()){Current=state;return;}
        routes.RefreshTourPriorities();
        var priorities=routes.TourPriorities;
        foreach(var old in numberedStops)if(old!=null&&priorities.IndexOfCell(old)<0)old.SetPlanningPosition(0);
        numberedStops.Clear();
        var tour=grid.PlanDeliveryTour(priorities,grid.PrefersShortestRoute);
        state.total=tour.withReturn;state.reachable=tour.complete;state.returnAvailable=tour.returnAvailable;
        state.suggestedPath.AddRange(tour.path);
        var vm=grid.vehicleManager;var cargo=deliveries.cargoManager;
        if(vm!=null){state.vehicle=vm.GetVehicleName(vm.currentVehicle);state.compatible=cargo!=null&&cargo.CanUseVehicle(vm.currentVehicle);}
        float payment=deliveries.moneyManager!=null?deliveries.moneyManager.GetDeliveryPayment():0;
        for(int i=0;i<priorities.Count;i++)
        {
            var destination=priorities[i];int actual=tour.stops.IndexOf(destination.DeliveryNumber);
            destination.SetPlanningPosition(i+1);numberedStops.Add(destination);
            var prefix=actual>=0?grid.EstimateRoute(tour.path.GetRange(0,tour.stopPathCounts[actual])):new RouteEstimate();
            state.stops.Add(new Stop{destination=destination,spaces=cargo!=null?cargo.GetSpaces(destination):0,actualPosition=actual,
                arrivalSeconds=actual>=0?prefix.seconds:float.PositiveInfinity,deadline=deliveries.GetCurrentDeliveryTime(),payment=payment,prefix=prefix});
            state.revenue+=payment;state.orderDiffers|=actual>=0&&actual!=i;
        }
        if(vm!=null&&grid.fuelManager!=null&&grid.fuelManager.ConsumesFuel(vm.currentVehicle))
        {state.energyLabel=grid.fuelManager.GetLabel(vm.currentVehicle);state.energyRequired=state.total.cells*grid.fuelManager.GetConsumption(vm.currentVehicle);state.energyAvailable=grid.fuelManager.GetPercentage(vm.currentVehicle);}
        state.conditionAfter=Mathf.Max(0,(grid.maintenanceManager!=null?grid.maintenanceManager.GetCurrentCondition():100)-state.total.wear);
        if(!state.compatible)state.warning="O veículo não é compatível com a carga.";
        else if(!state.reachable||!state.returnAvailable)state.warning="Percurso completo indisponível. Confira os bloqueios e a volta ao Centro.";
        else
        {
            int late=state.stops.FindAll(s=>s.arrivalSeconds>=s.deadline).Count;
            if(late>0)state.warning=late+" entrega(s) com risco de atraso. ";
            if(state.energyRequired>state.energyAvailable)state.warning+="Planeje abastecimento ou recarga. ";
            if(state.conditionAfter<=10)state.warning+="Reserve uma parada para manutenção. ";
            if(state.orderDiffers)state.warning+="O trajeto sugerido passa por outra entrega antes da prioridade escolhida. Veja a chegada prevista.";
            if(state.warning.Length==0)state.warning="Previsões sujeitas ao trânsito e à chuva. Serviços e multas não estão incluídos.";
        }
        Current=state;SelectedIndex=priorities.IndexOfCell(SelectedDestination);
    }
    void OnDisable(){if(routes!=null)routes.TourOrderChanged-=OnSequenceChanged;foreach(var cell in numberedStops)if(cell!=null)cell.SetPlanningPosition(0);numberedStops.Clear();}
    public bool MoveStop(int from,int to)
    {
        if(!CanEdit||!routes.ReorderTourStop(from,to))return false;
        Revision++;Refresh();TrainingSession.Signal("sequence.changed");return true;
    }
    public bool Suggest()
    {
        if(!CanEdit||!routes.SuggestTourOrder())return false;
        Revision++;Refresh();TrainingSession.Signal("sequence.changed");return true;
    }
    public void Locate(int index)
    {
        if(index<0||index>=Current.stops.Count||grid==null||grid.IsMoving())return;
        SelectedIndex=index;SelectedDestination=Current.stops[index].destination;
        // Focus does not call SelectCell: locating must not change an applied route.
        FindAnyObjectByType<CenterPanelManager>()?.ClosePanel();
        grid.Navigation?.FocusCell(SelectedDestination);
        TrainingSession.Signal("destination.located");
        deliveries.ShowOperationNotice("Entrega "+SelectedDestination.DeliveryNumber+" localizada no mapa.");
    }
    public void SelectStop(int index)
    {
        if(index<0||index>=Current.stops.Count)return;
        SelectedIndex=index;SelectedDestination=Current.stops[index].destination;
    }
}

static class PlanningListLookup
{
    public static int IndexOfCell(this IReadOnlyList<GridCell> list,GridCell cell)
    {for(int i=0;i<list.Count;i++)if(list[i]==cell)return i;return -1;}
}

