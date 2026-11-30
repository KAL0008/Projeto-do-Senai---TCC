using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public partial class GridManager
{
    private MapArrivalFeedback arrivalFeedback;

    internal void RefreshDeliveryFocus(IList<GridCell> path = null, int from = 0)
    {
        if (gridCells == null || deliveryDestinations.Count == 0) return;
        var plan = LogisticsPlan;
        GridCell next = plan?.NextConfirmedDelivery;
        if (next == null && plan != null && plan.OperationActive && routeInfoManager != null)
        {
            routeInfoManager.RefreshTourPriorities();
            var priorities = routeInfoManager.TourPriorities;
            if (priorities.Count > 0) next = priorities[0];
        }
        if (next == null && path != null)
            for (int i=from;i<path.Count;i++)
                if (deliveryDestinations.Contains(path[i]) && ServesOnPath(GetCell(vehicleRow,vehicleColumn),path,i)) { next=path[i]; break; }
        if (next == null)
        {
            // Sem rota escolhida, destaca o pedido mais próximo pelas ruas reais.
            var pending = new Queue<GridCell>();
            var seen = new HashSet<GridCell>();
            var start = GetCell(vehicleRow,vehicleColumn);
            if (start != null) { pending.Enqueue(start); seen.Add(start); }
            while (pending.Count>0)
            {
                var cell=pending.Dequeue();
                if (deliveryDestinations.Contains(cell)) { next=cell; break; }
                foreach (var neighbour in GetNeighbours(cell))
                    if (seen.Add(neighbour)) pending.Enqueue(neighbour);
            }
        }
        foreach (var destination in deliveryDestinations)
            if (destination != null) destination.SetNextDelivery(destination==next);
    }

    void ShowArrivalFeedback(GridCell cell, bool delivered)
    {
        if (cell == null || gridParent == null) return;
        if (arrivalFeedback == null)
        {
            var existing = gridParent.GetComponentsInChildren<MapArrivalFeedback>(true);
            if (existing.Length > 0)
            {
                arrivalFeedback = existing[0];
                for (int i = 1; i < existing.Length; i++)
                    if (existing[i] != null)
                    {
                        existing[i].gameObject.SetActive(false);
                        Destroy(existing[i].gameObject);
                    }
            }
            else
            {
                var obj = new GameObject("ConfirmacaoDeChegada",typeof(RectTransform),typeof(CanvasRenderer),typeof(MapArrivalFeedback));
                obj.layer=cell.gameObject.layer;
                obj.transform.SetParent(gridParent,false);
                arrivalFeedback=obj.GetComponent<MapArrivalFeedback>();
            }
        }
        // Keep the parking glyph beside the player; drawing it over a service
        // facade makes the Center/Workshop/Station marker look duplicated.
        arrivalFeedback.rectTransform.anchoredPosition=RecoveryVehiclePosition;
        arrivalFeedback.rectTransform.sizeDelta=Vector2.one*cellSize*1.2f;
        arrivalFeedback.Show(delivered);
        arrivalFeedback.transform.SetAsLastSibling();
        KeepDeliveryVisible();
    }

    string GetServiceRouteHint(GridCell destination,RouteEstimate estimate)
    {
        if(destination.IsWorkshop() && maintenanceManager!=null)
        {
            int wear=Mathf.Clamp(100-maintenanceManager.GetCurrentCondition()+estimate.wear,0,100);
            float cost=Mathf.Ceil(maintenanceManager.GetMaximumMaintenanceCost()*wear/100f);
            return "Oficina: repara o desgaste do veículo.\n" + (wear>0 ? "Manutenção à parte: ~R$ "+cost.ToString("0.00") : "Veículo em dia.");
        }
        if(destination.IsFuelStation() && fuelManager!=null && vehicleManager!=null)
        {
            var type=vehicleManager.currentVehicle;
            if(!fuelManager.ConsumesFuel(type))return "Posto: abastece a van e recarrega a elétrica.\nBicicleta não usa combustível.";
            float after=Mathf.Max(0,fuelManager.GetPercentage(type)-fuelManager.GetConsumption(type)*estimate.cells);
            bool electric=type==VehicleManager.VehicleType.ElectricVan;
            float fullPrice=electric?fuelManager.electricFullRefillPrice:fuelManager.vanFullRefillPrice;
            float cost=Mathf.Ceil(Mathf.Max(0,fullPrice)*(100-after))/100f;
            return "Posto: " + (electric?"recarrega a bateria.":"abastece a van.") + "\n" + (electric?"Recarga":"Abastecimento")+" à parte: ~R$ "+cost.ToString("0.00");
        }
        return "";
    }

    internal string GetSustainabilityRouteHint(List<GridCell> path, RouteEstimate estimate)
    {
        if (TrainingSession.Active || FaseAtual < 4 || deliveryManager == null || deliveryManager.Learning == null) return "";
        int deliveries = 0;
        for(int i=0;i<path.Count;i++) if (deliveryDestinations.Contains(path[i]) && ServesOnPath(GetCell(vehicleRow,vehicleColumn),path,i)) deliveries++;
        return deliveryManager.Learning.GetSustainabilityPlanningHint(estimate.co2, deliveries);
    }

    string GetTrafficRouteComparison(List<GridCell> path)
    {
        if (TrainingSession.Active || FaseAtual < 2 || Traffic == null || path == null || path.Count == 0) return "";
        var start = GetCell(vehicleRow, vehicleColumn);
        var target = path[path.Count - 1];
        var shortest = FindPath(start, target, true);
        var aware = FindPath(start, target, false);
        if (shortest == null || aware == null) return "";
        bool same = shortest.Count == aware.Count;
        if (same)
            for (int i = 0; i < shortest.Count; i++)
                if (shortest[i] != aware[i]) { same = false; break; }
        if (same) return "Mesma rota nas duas opções agora.";
        var a = EstimateRoute(shortest);
        var b = EstimateRoute(aware);
        float gain = a.seconds - b.seconds;
        string text = Mathf.Abs(gain) < .1f ? "Caminhos diferentes, tempos próximos."
            : (gain > 0 ? "Evitar trânsito" : "Menor distância") + ": ~" + Mathf.Abs(gain).ToString("0.0") + " s a menos.";
        float extra = b.cost - a.cost;
        if (extra > .005f) text += "\nCusto extra ao evitar: R$ " + extra.ToString("0.00") + ".";
        return text;
    }

    // Usa as mesmas reservas do bloqueio de saída; não altera consumo nem desgaste.
    bool UpdateVehicleRouteRisk(List<GridCell> path)
    {
        bool fuelSafe = HasFuelForRoute(path);
        bool conditionSafe = HasConditionForRoute(path);
        var lines = new List<string>();
        var destination = path[path.Count-1];
        if (fuelManager != null && vehicleManager != null && fuelManager.ConsumesFuel(vehicleManager.currentVehicle))
        {
            var type = vehicleManager.currentVehicle;
            string label = fuelManager.GetLabel(type);
            float remaining = fuelManager.GetPercentage(type)-fuelManager.GetConsumption(type)*path.Count;
            if (!fuelSafe)
                lines.Add(label + (remaining <= 0 ? ": pode acabar neste trajeto." : ": falta reserva até Posto/Centro.")
                    + "\nAbasteça/recarregue ou escolha um serviço mais próximo.");
            else if (remaining <= 0f)
                lines.Add(label + ": pode chegar a 0% neste trajeto. Planeje uma parada antes.");
            else if (remaining <= 20f && !destination.IsFuelStation() && destination != distributionCenterCell)
                lines.Add(label + " na chegada: ~" + Mathf.Max(0,remaining).ToString("0.#") + "% — planeje o Posto/Centro.");
        }
        if (maintenanceManager != null && !TrainingSession.Active)
        {
            int remaining = maintenanceManager.GetCurrentCondition()-maintenanceManager.CalculateRouteWear(path.Count);
            if (!conditionSafe)
                lines.Add(maintenanceManager.GetCurrentCondition() == 100
                    ? "Este caminho e a ida à Oficina excedem a autonomia do veículo.\nCompare Menor distância ou troque de veículo no Centro."
                    : remaining <= 0 ? "Desgaste pode atingir 100% neste trajeto.\nRepare na Oficina ou escolha um trajeto menor."
                    : "Falta condição para chegar à Oficina após esta rota.\nSelecione a Oficina antes de continuar.");
            else if (remaining <= 0)
                lines.Add("Desgaste pode atingir 100% neste trajeto. Planeje uma parada antes.");
            else if (remaining <= 20 && !destination.IsWorkshop())
                lines.Add("Desgaste na chegada: ~" + (100-remaining) + "% — planeje a Oficina.");
        }
        bool canStart = fuelSafe && conditionSafe;
        string text = lines.Count == 0 ? "" : "<color=" + (canStart ? "#FFD54F" : "#FF8585") + "><b>"
            + (canStart ? "ATENÇÃO À ROTA" : "ROTA BLOQUEADA") + "</b>\n" + string.Join("\n",lines) + "</color>";
        if (routeInfoManager != null) routeInfoManager.ShowVehicleRisk(text,canStart);
        return canStart;
    }

    readonly Dictionary<GridCell,RouteBlockageHighlight> blockageFocus=new Dictionary<GridCell,RouteBlockageHighlight>();
    void ClearBlockageFocus()
    {
        foreach(var marker in blockageFocus.Values)if(marker!=null)marker.gameObject.SetActive(false);
    }
    void FocusBlockage(GridCell cell)
    {
        if(cell==null||!cell.IsBlocked())return;
        if(!blockageFocus.TryGetValue(cell,out var marker)||marker==null)
        {
            var obj=new GameObject("BloqueioDaRota",typeof(RectTransform),typeof(CanvasRenderer),typeof(RouteBlockageHighlight));
            obj.layer=cell.gameObject.layer;obj.transform.SetParent(cell.transform,false);
            marker=obj.GetComponent<RouteBlockageHighlight>();
            marker.rectTransform.anchorMin=Vector2.zero;marker.rectTransform.anchorMax=Vector2.one;
            marker.rectTransform.offsetMin=marker.rectTransform.offsetMax=Vector2.zero;
            marker.raycastTarget=false;blockageFocus[cell]=marker;
        }
        marker.gameObject.SetActive(true);marker.transform.SetAsLastSibling();
    }
    // A separate diagnostic search reads the closed streets without changing the live network.
    List<GridCell> ReferenceRouteThroughBlocks(GridCell start,GridCell target)
    {
        var queue=new Queue<GridCell>();var parent=new Dictionary<GridCell,GridCell>();
        queue.Enqueue(start);parent[start]=null;
        int[] dr={1,-1,0,0},dc={0,0,1,-1};
        while(queue.Count>0)
        {
            var current=queue.Dequeue();if(current==target)break;
            for(int i=0;i<4;i++)
            {
                var next=GetCell(current.row+dr[i],current.column+dc[i]);
                if(next==null||parent.ContainsKey(next)||!next.IsWalkable()&&!next.IsBlocked())continue;
                if(current.ServiceEntrance!=null&&next!=current.ServiceEntrance)continue;
                if(next.ServiceEntrance!=null&&next.ServiceEntrance!=current)continue;
                parent[next]=current;queue.Enqueue(next);
            }
        }
        if(!parent.ContainsKey(target))return null;
        var path=new List<GridCell>();for(var cell=target;cell!=start;cell=parent[cell])path.Add(cell);
        path.Reverse();return path;
    }
    string GetRoadblockHint(GridCell target,List<GridCell> available)
    {
        ClearBlockageFocus();
        if(TrainingSession.Active||target==null)return "";
        var reference=ReferenceRouteThroughBlocks(GetCell(vehicleRow,vehicleColumn),target);
        if(reference==null)return "";
        int count=0;
        foreach(var cell in reference)if(cell.IsBlocked()){FocusBlockage(cell);count++;}
        if(count==0)return "";
        return available==null
            ? "<color=#FFD54F><b>PASSAGEM BLOQUEADA</b></color>\nHá obra no acesso ao destino. Selecione outro endereço acessível."
            : "<color=#FFD54F><b>DESVIO POR OBRA</b></color>\nHá bloqueio no caminho direto. Esta rota usa ruas livres.";
    }

    void ClearReadabilityFeedback()
    {
        if (arrivalFeedback != null) Destroy(arrivalFeedback.gameObject);
        arrivalFeedback=null;
        foreach(var marker in blockageFocus.Values)if(marker!=null)Destroy(marker.gameObject);
        blockageFocus.Clear();
    }
}

public sealed class RouteBlockageHighlight : Image {
 void LateUpdate(){sprite=SpriteArt.Get("blockage");preserveAspect=true;raycastTarget=false;}
}
