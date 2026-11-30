using System.Collections.Generic;
using UnityEngine;
public partial class GridManager
{
    public GridCell TrainingService(bool workshop) => workshop ? workshopCell : fuelStationCell;
    public DeliveryPlanning LogisticsPlan=>GetComponent<DeliveryPlanning>();
    public bool SafePlanningStop=>VehicleCell!=null&&(Traffic==null||Traffic.Simulation==null||!Traffic.Simulation.Network.TryGetNode(VehicleCell.row,VehicleCell.column,out var node)||!node.IsIntersection);
    public void RefreshOperationControls(){UpdateRouteButtonForCondition();}
    public float EstimatePlannedServices(IReadOnlyList<GridCell> path)
    {
        float total=0;bool energy=fuelManager!=null&&vehicleManager!=null&&fuelManager.ConsumesFuel(vehicleManager.currentVehicle);
        float fuel=energy?fuelManager.GetPercentage(vehicleManager.currentVehicle):100;
        int condition=maintenanceManager!=null?maintenanceManager.GetCurrentCondition():100;
        foreach(var cell in path)
        {
            if(energy)fuel-=fuelManager.GetConsumption(vehicleManager.currentVehicle);
            if(maintenanceManager!=null)condition-=maintenanceManager.GetWearPerCell();
            if(cell.IsFuelStation()&&energy){float price=vehicleManager.currentVehicle==VehicleManager.VehicleType.Van?fuelManager.vanFullRefillPrice:fuelManager.electricFullRefillPrice;total+=price*Mathf.Clamp01((100-fuel)/100);fuel=100;}
            if(cell.IsWorkshop()&&maintenanceManager!=null){total+=maintenanceManager.GetMaximumMaintenanceCost()*Mathf.Clamp01((100-condition)/100f);condition=100;}
        }
        return total;
    }
    List<GridCell> OperationRiskLeg(List<GridCell> path)
    {
        if(LogisticsPlan==null||!LogisticsPlan.HasConfirmedPlan)return path;
        var leg=new List<GridCell>();foreach(var cell in path){leg.Add(cell);if(deliveryDestinations.Contains(cell)||cell.IsWorkshop()||cell.IsFuelStation())break;}return leg;
    }
    public bool ValidateOperationResources(IReadOnlyList<GridCell> path,out string reason)
    {
        reason="";if(path==null||path.Count==0){reason="A rota está vazia.";return false;}
        bool energy=fuelManager!=null&&vehicleManager!=null&&fuelManager.ConsumesFuel(vehicleManager.currentVehicle);
        float fuel=energy?fuelManager.GetPercentage(vehicleManager.currentVehicle):100;
        int condition=maintenanceManager!=null?maintenanceManager.GetCurrentCondition():100;
        for(int i=0;i<path.Count;i++)
        {
            var cell=path[i];if(energy)fuel-=fuelManager.GetConsumption(vehicleManager.currentVehicle);
            if(maintenanceManager!=null)condition-=maintenanceManager.GetWearPerCell();
            if(fuel<-.001f){reason="A energia acaba antes de completar o caminho. Inclua o Posto no traçado ou abasteça no Centro.";return false;}
            if(condition<0){reason="O veículo para por desgaste antes do destino. Inclua a Oficina no traçado ou faça manutenção.";return false;}
            if(cell.IsFuelStation())fuel=100;
            if(cell.IsWorkshop())condition=100;
            if(i+1<path.Count&&(condition==0||energy&&fuel<=.001f))
            {reason="O veículo ficaria imobilizado antes da próxima parada. Planeje um serviço antes desse ponto.";return false;}
        }
        return true;
    }
    public List<float> GetDraftArrivalSeconds(List<GridCell> path)
    {
        var result=new List<float>();var seen=new HashSet<GridCell>();
        for(int i=0;i<path.Count;i++)if(deliveryDestinations.Contains(path[i])&&ServesOnPath(VehicleCell,path,i)&&seen.Add(path[i]))result.Add(EstimateRoute(path.GetRange(0,i+1)).seconds);
        return result;
    }
}
