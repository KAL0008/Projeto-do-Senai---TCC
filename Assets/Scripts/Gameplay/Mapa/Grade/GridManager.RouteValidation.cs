using System.Collections.Generic;
using UnityEngine;

public partial class GridManager
{
    public RouteDraftValidation ValidateOperationDraft(IReadOnlyList<GridCell> draft)
    {
        routeInfoManager?.RefreshTourPriorities();
        var order=routeInfoManager!=null?new List<GridCell>(routeInfoManager.TourPriorities):GetPendingDestinations();
        return ValidateOperationDraft(draft,order);
    }

    RouteDraftValidation ValidateOperationDraft(IReadOnlyList<GridCell> draft,List<GridCell> order)
    {
        var result=new RouteDraftValidation();
        foreach(var destination in order)result.expectedNumbers.Add(destination.DeliveryNumber);
        if(!ValidateSketch(draft,out result.reason))return result;
        if(deliveryManager==null||!deliveryManager.HasActiveDelivery())
        {
            result.returnReached=draft[draft.Count-1]==DistributionCenter;
            result.valid=LogisticsPlan==null||!LogisticsPlan.OperationActive||result.returnReached;
            result.reason=result.valid?"Percurso válido.":"A operação precisa terminar no Centro.";return result;
        }
        if(vehicleManager==null||deliveryManager.cargoManager==null||!deliveryManager.cargoManager.CanUseVehicle(vehicleManager.currentVehicle))
        {result.reason="O veículo não é compatível com a carga. Confira os espaços no Centro.";return result;}
        var pending=GetPendingDestinations();
        if(order.Count!=pending.Count||new HashSet<GridCell>(order).Count!=pending.Count)
        {result.reason="A sequência precisa incluir cada entrega pendente uma única vez.";return result;}
        foreach(var destination in pending)if(!order.Contains(destination))
        {result.reason="Uma entrega ficou fora da sequência. Reabra o planejamento.";return result;}
        var path=new List<GridCell>(draft);var served=new HashSet<GridCell>();
        for(int i=0;i<path.Count;i++)
        {
            if(!pending.Contains(path[i])||served.Contains(path[i])||!ServesOnPath(VehicleCell,path,i))continue;
            if(result.reached>=order.Count||order[result.reached]!=path[i])
            {result.reason="A rota atende a entrega "+path[i].DeliveryNumber+" antes da parada escolhida. Ajuste o caminho ou a sequência.";return result;}
            served.Add(path[i]);result.reached++;
        }
        if(result.reached<order.Count)
        {result.reason="Falta desenhar o caminho até a entrega "+order[result.reached].DeliveryNumber+", pela faixa correta da casa.";return result;}
        result.returnReached=path[path.Count-1]==DistributionCenter;
        if(!result.returnReached){result.reason="Complete o retorno ao Centro antes de revisar a rota.";return result;}
        result.valid=true;result.reason="Percurso completo e válido. Revise as estimativas antes de iniciar.";return result;
    }

    public bool TryGenerateOperationDraft(out List<GridCell> path,out string reason)
        => TryGenerateOperationDraft(null,PrefersShortestRoute,out path,out reason);

    public bool TryGenerateOperationDraft(IReadOnlyList<GridCell> priorities,bool shortest,out List<GridCell> path,out string reason)
    {
        path=new List<GridCell>();reason="";
        if(!HasMap||IsMoving()||IsVehicleDisabled||deliveryManager==null||!deliveryManager.HasActiveDelivery()&&(LogisticsPlan==null||!LogisticsPlan.OperationActive))
        {reason="Pare o veículo e aceite uma carga para gerar o percurso completo.";return false;}
        routeInfoManager?.RefreshTourPriorities();
        var order=priorities!=null?new List<GridCell>(priorities):routeInfoManager!=null?new List<GridCell>(routeInfoManager.TourPriorities):GetPendingDestinations();
        var remaining=new HashSet<GridCell>(GetPendingDestinations());var current=VehicleCell;
        for(int stop=0;stop<order.Count;stop++)
        {
            var destination=order[stop];
            if(!remaining.Remove(destination)){reason="A sequência de entregas ficou desatualizada.";return false;}
            var previousRoad = path.Count > 1 ? path[path.Count - 2] : path.Count == 1 ? VehicleCell : null;
            var leg=FindPath(current,destination,shortest,remaining,previousRoad);
            if(leg==null||leg.Count==0){reason="Não há caminho para a entrega "+destination.DeliveryNumber+" respeitando essa ordem. Tente outra sequência.";return false;}
            path.AddRange(leg);current=destination;
            if(current.DeliveryAddressLot!=null)
            {
                var heading=current.DeliveryHeading;
                var departure=GetCell(current.row+Mathf.RoundToInt(heading.y),current.column+Mathf.RoundToInt(heading.x));
                // The next leg can serve an adjacent address directly from this stop.
                if(departure!=null&&stop+1<order.Count&&departure==order[stop+1]&&ServesAddress(current,departure))
                    continue;
                if(departure==null||!CanSketchStep(current,departure)||remaining.Contains(departure))
                {reason="A saída da entrega conflita com a sequência escolhida. Reorganize as paradas.";return false;}
                path.Add(departure);current=departure;
            }
        }
        var approach = path.Count > 1 ? path[path.Count - 2] : path.Count == 1 ? VehicleCell : null;
        var back=FindPath(current,DistributionCenter,shortest,previousRoad:approach);
        if(back==null&&current!=DistributionCenter){reason="O retorno ao Centro está indisponível.";return false;}
        if(back!=null)path.AddRange(back);
        var result=ValidateOperationDraft(path,order);reason=result.reason;return result.valid;
    }
}
