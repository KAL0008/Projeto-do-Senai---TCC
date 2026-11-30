using System;
using System.Collections.Generic;
using UnityEngine;

public static class DeliveryPlanningChecks
{
    // Run against an accepted multi-stop cargo in an isolated Play Mode session.
    public static List<string> RunChecks(DeliveryPlanning model)
    {
        var lines=new List<string>();
        void Check(bool condition,string text){if(!condition)throw new Exception(text);lines.Add("PASS "+text);}
        var grid=model.grid;var dm=model.deliveries;var vm=grid.vehicleManager;
        model.Refresh();Check(model.Current.stops.Count>=2,"Carga real contém várias entregas para reorganizar");
        int count=model.Current.stops.Count,spaces=dm.cargoManager.UsedSpaces,pending=dm.GetPendingOrderCount();
        float deadline=dm.GetCurrentDeliveryTime(),money=dm.moneyManager.GetCurrentMoney();
        float fuel=grid.fuelManager.GetPercentage(vm.currentVehicle);int condition=grid.maintenanceManager.GetCurrentCondition();
        var selected=grid.SelectedDestination;var path=grid.PlannedRoute!=null?new List<GridCell>(grid.PlannedRoute):null;
        var original=new List<GridCell>(model.routes.TourPriorities);var last=original[count-1];
        Check(model.MoveStop(count-1,0),"Reordenação manual aceita uma parada válida");
        Check(model.Current.stops[0].destination==last,"A lista e a prioridade existente usam a mesma ordem");
        Check(!model.MoveStop(-1,0)&&!model.MoveStop(0,count)&&!model.MoveStop(0,0),"Índices inválidos e movimento sem alteração são rejeitados");
        model.SelectStop(0);Check(model.SelectedDestination==last,"Seleção acompanha a identidade da entrega");
        model.MoveStop(0,count-1);Check(model.SelectedIndex==count-1,"Seleção continua na mesma entrega após reordenar");
        Check(model.Suggest(),"Sugestão calcula uma sequência alcançável");
        Check(model.Current.stops.Count==count,"Sugestão preserva a quantidade de destinos");
        var ids=new HashSet<GridCell>();
        foreach(var stop in model.Current.stops)
        {
            Check(ids.Add(stop.destination)&&original.Contains(stop.destination),"Sugestão não duplica nem inventa entregas");
            Check(stop.destination.PlanningPosition==model.Current.stops.IndexOf(stop)+1,"Marcador no mapa corresponde à posição da parada sem alterar o ID da entrega");
            Check(stop.deadline==deadline,"Prazo compartilhado da carga não é reiniciado");
            Check(stop.spaces>0,"Espaços vêm da carga real");
            Check(stop.payment==dm.moneyManager.GetDeliveryPayment(),"Receita usa o pagamento existente");
            Check(stop.actualPosition>=0&&stop.prefix.cells>0&&!float.IsInfinity(stop.arrivalSeconds),"Chegada estimada deriva de um prefixo válido da rota");
        }
        Check(model.Current.reachable&&model.Current.returnAvailable,"Prévia inclui todas as entregas e retorno ao Centro");
        Check(model.Current.total.cells==model.Current.suggestedPath.Count,"Estimativa considera o percurso completo");
        Check(Mathf.Abs(model.Current.revenue-dm.moneyManager.GetDeliveryPayment()*count)<.01f,"Receita prevista não é creditada ao jogador");
        grid.RefreshTrafficPlanning();
        Check(grid.SelectedDestination==selected,"Consulta e sugestão não trocam o destino selecionado");
        Check((path==null&&grid.PlannedRoute==null)||(path!=null&&Same(path,grid.PlannedRoute)),"Planejamento não substitui a rota em uso");
        Check(dm.cargoManager.UsedSpaces==spaces&&dm.GetPendingOrderCount()==pending,"Organização não altera a carga nem conclui entregas");
        Check(dm.moneyManager.GetCurrentMoney()==money&&grid.fuelManager.GetPercentage(vm.currentVehicle)==fuel&&grid.maintenanceManager.GetCurrentCondition()==condition,"Consulta não cobra, consome combustível ou aplica desgaste");
        Check(dm.GetCurrentDeliveryTime()==deadline,"Consulta não inicia o relógio da operação");
        return lines;
    }
    static bool Same(IReadOnlyList<GridCell> a,IReadOnlyList<GridCell> b)
    {if(b==null||a.Count!=b.Count)return false;for(int i=0;i<a.Count;i++)if(a[i]!=b[i])return false;return true;}
}
