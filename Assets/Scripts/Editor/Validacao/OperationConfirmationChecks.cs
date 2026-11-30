using System;
using System.Collections.Generic;
using UnityEngine;

public static class OperationConfirmationChecks
{
    public static List<string> RunChecks(GridManager grid)
    {
        var lines=new List<string>();void Check(bool value,string text){if(!value)throw new Exception(text);lines.Add("PASS "+text);}
        var model=grid.LogisticsPlan;var dm=grid.deliveryManager;var position=grid.RecoveryVehiclePosition;
        Check(model.OperationActive&&model.MovementLocked,"Aceitação bloqueia a saída operacional");
        grid.DriveFreely(Vector2.right,.05f);Check(grid.RecoveryVehiclePosition==position&&!grid.IsMoving(),"Condução manual não sai sem confirmação");
        grid.StartSelectedRoute();Check(!grid.IsMoving(),"Acionamento direto da rota não ignora confirmação");
        Check(!model.ConfirmPlan(out _),"Percurso fisicamente impossível por desgaste é recusado");
        grid.vehicleManager.currentVehicle=VehicleManager.VehicleType.ElectricVan;
        Check(grid.ApplyDeliveryTour(grid.routeInfoManager.TourPriorities,true,out var reason,false),"Rascunho para o veículo compatível: "+reason);
        Check(model.ConfirmPlan(out reason),"Plano completo confirmado: "+reason);
        Check(model.HasConfirmedPlan&&!model.MovementLocked,"Confirmação libera a saída");
        Check(model.TryGetAutomaticPath(out var exact,out reason),"Execução consulta o caminho confirmado");
        Check(Same(exact,grid.PlannedRoute),"Todos os waypoints correspondem ao traçado revisado");
        exact.Clear();Check(model.TryGetAutomaticPath(out var intact,out _)&&intact.Count==grid.PlannedRoute.Count,"Plano confirmado não compartilha a lista mutável da execução");
        grid.routeInfoManager.ReorderTourStop(0,1);Check(model.MovementLocked,"Reordenar antes da saída invalida a confirmação");
        Check(!model.ConfirmPlan(out _),"Confirmação antiga não autoriza nova sequência");
        grid.routeInfoManager.ReorderTourStop(1,0);
        Check(model.ConfirmPlan(out reason),"Confirmação válida após restaurar a sequência");
        grid.vehicleManager.currentVehicle=VehicleManager.VehicleType.Van;
        Check(!model.AllowMovement(false),"Alterar o veículo invalida a autorização, inclusive por chamada direta");
        grid.vehicleManager.currentVehicle=VehicleManager.VehicleType.ElectricVan;
        Check(model.ConfirmPlan(out reason),"Veículo e plano revalidados");
        float time=dm.GetCurrentDeliveryTime(),fuel=grid.fuelManager.GetPercentage(grid.vehicleManager.currentVehicle);
        Check(model.BeginReplanning(out reason),"Replanejamento pode começar parado");
        Check(model.MovementLocked&&dm.GetCurrentDeliveryTime()==time&&grid.fuelManager.GetPercentage(grid.vehicleManager.currentVehicle)==fuel,"Replanejar exige confirmação e preserva prazo e combustível");
        grid.RouteSketch.Generate();Check(grid.RouteSketch.DraftIsValid,"Novo rascunho parte da posição operacional atual");
        grid.RouteSketch.Apply();Check(model.ConfirmPlan(out reason),"Rascunho replanejado confirmado");
        Check(model.ActiveOperation.plans.Count>=3,"Histórico preserva o plano original e as novas confirmações");
        return lines;
    }
    static bool Same(IReadOnlyList<GridCell> a,IReadOnlyList<GridCell> b)
    {if(b==null||a.Count!=b.Count)return false;for(int i=0;i<a.Count;i++)if(a[i]!=b[i])return false;return true;}
}
