using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public partial class GridManager
{
    public ManualVehicleController ManualDriver => GetComponent<ManualVehicleController>();
    public GridCell VehicleCell => HasMap ? GetCell(vehicleRow,vehicleColumn) : null;
    public bool CanHandOverDelivery => !IsMoving() && CanCompleteDelivery();
    public bool IsAtDeliveryStreet => HasMap && deliveryManager!=null
        && deliveryManager.HasActiveDelivery() && deliveryDestinations.Contains(VehicleCell);

    void RecordDrivenCell(GridCell cell)
    {
            int conditionBefore=maintenanceManager!=null?maintenanceManager.GetCurrentCondition():100;
            if (fuelManager != null) fuelManager.ConsumeCell();

            if (maintenanceManager != null)
            {
                maintenanceManager.AddWear();
            }

            float previousCO2 = co2Manager != null ? co2Manager.GetDeliveryCO2() : 0f;
            if (co2Manager != null)
            {
                co2Manager.AddCO2();
            }
            float emittedCO2 = co2Manager != null
                ? Mathf.Max(0f, co2Manager.GetDeliveryCO2() - previousCO2) : 0f;

            if (costManager != null)
            {
                costManager.AddMovementCost();
            }

            if (deliveryManager != null && deliveryManager.Learning != null)
                deliveryManager.Learning.RecordMovement(emittedCO2, cell.IsCongested());

            if(deliveryManager!=null&&deliveryManager.IsFreePlay&&deliveryManager.FreePlay!=null)
                deliveryManager.FreePlay.RecordMovement(emittedCO2,cell.IsCongested());
            LogisticsPlan?.RecordMovement(emittedCO2,conditionBefore-(maintenanceManager!=null?maintenanceManager.GetCurrentCondition():conditionBefore),cell.IsCongested());

    }

    public bool ConfirmManualDelivery()
    {
        if(ManualDriver==null || !ManualDriver.ManualEnabled || !ManualDriver.CanControl || !CanHandOverDelivery)return false;
        StartCoroutine(HandOverDelivery());return true;
    }
    IEnumerator HandOverDelivery()
    {
        bool resumePlan=plannedTourApplied;
        isMoving=true;IsConfirmingDelivery=true;
        yield return new WaitForSeconds(.35f);
        CheckDelivery();
        yield return new WaitForSeconds(.5f);
        IsConfirmingDelivery=false;isMoving=false;
        if(LogisticsPlan!=null&&LogisticsPlan.OperationActive)
        {
            if(LogisticsPlan.TryGetAutomaticPath(out var remaining,out _)){selectedPath=remaining;ShowRouteHighlight(remaining);}
            ManualDriver.RequireRelease();yield break;
        }
        ClearRouteHighlight();selectedPath=null;
        if(selectedCell!=null){selectedCell.Deselect();selectedCell=null;}
        routeInfoManager?.ClearRouteInfo();
        plannedTourApplied=false;
        if(resumePlan&&deliveryManager.HasActiveDelivery()&&routeInfoManager!=null)
            ApplyDeliveryTour(routeInfoManager.TourPriorities,preferShortestRoute,out _,false);
        ManualDriver.RequireRelease();
    }
}
