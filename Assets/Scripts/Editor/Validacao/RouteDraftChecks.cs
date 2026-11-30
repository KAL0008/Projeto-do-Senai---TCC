using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

public static class RouteDraftChecks
{
    public static List<string> RunChecks(GridManager grid)
    {
        var lines=new List<string>();void Check(bool ok,string text){if(!ok)throw new Exception(text);lines.Add("PASS "+text);}
        var dm=grid.deliveryManager;var model=grid.GetComponent<DeliveryPlanning>();
        float money=dm.moneyManager.GetCurrentMoney(),fuel=grid.fuelManager.GetPercentage(grid.vehicleManager.currentVehicle),deadline=dm.GetCurrentDeliveryTime();
        int pending=dm.GetPendingOrderCount(),condition=grid.maintenanceManager.GetCurrentCondition();
        Check(!grid.ValidateOperationDraft(new List<GridCell>()).valid,"Traçado vazio rejeitado");
        Check(grid.TryGenerateOperationDraft(out var complete,out var reason),"Geração completa na sequência escolhida: "+reason);
        var valid=grid.ValidateOperationDraft(complete);
        Check(valid.valid&&valid.reached==pending&&valid.returnReached,"Todos os pedidos atendidos na ordem com retorno ao Centro");
        Check(complete[complete.Count-1]==grid.DistributionCenter,"Último waypoint é o Centro da operação");
        var cut=new List<GridCell>(complete);cut.RemoveAt(cut.Count-1);
        Check(!grid.ValidateOperationDraft(cut).valid,"Retorno incompleto rejeitado");
        Check(!grid.ValidateOperationDraft(new List<GridCell>{grid.DistributionCenter}).valid,"Retornar sem atender pedidos não é um plano válido");
        var broken=new List<GridCell>(complete);broken.RemoveAt(broken.Count/2);
        Check(!grid.ValidateOperationDraft(broken).valid,"Trecho desconectado rejeitado");
        var oldVehicle=grid.vehicleManager.currentVehicle;grid.vehicleManager.currentVehicle=VehicleManager.VehicleType.Bicycle;
        Check(!grid.ValidateOperationDraft(complete).valid,"Troca para veículo sem capacidade invalida o percurso");grid.vehicleManager.currentVehicle=oldVehicle;
        var oldFirst=grid.routeInfoManager.TourPriorities[0];
        Check(model.MoveStop(0,1),"Sequência pode ser alterada antes da revisão");
        Check(!grid.ValidateOperationDraft(complete).valid,"Traçado anterior não vale para outra sequência");
        Check(model.MoveStop(1,0)&&grid.routeInfoManager.TourPriorities[0]==oldFirst,"Sequência original restaurada");
        Check(grid.ValidateOperationDraft(complete).valid,"Validação acompanha a sequência atual");
        var sketch=grid.RouteSketch;sketch.Begin();
        int before=sketch.Draft.Count;
        if(before>0)
        {
            sketch.Clear();Check(sketch.Draft.Count==before,"Primeiro clique não apaga traçado existente");
            sketch.Clear();Check(sketch.Draft.Count==0,"Segundo clique confirma a limpeza");
            sketch.Undo();Check(sketch.Draft.Count==before,"Desfazer recupera a rota limpa");
            sketch.Clear();sketch.Clear();
        }
        sketch.Generate();Check(sketch.DraftIsValid,"Gerar rota produz rascunho revisável válido");
        var oldDraft=new List<GridCell>(sketch.Draft);sketch.Generate();Check(Same(oldDraft,sketch.Draft),"Geração não substitui desenho sem confirmação");
        GridCell forbidden=null;
        for(int r=0;r<grid.rows&&forbidden==null;r++)for(int c=0;c<grid.columns;c++)
        {var cell=grid.GetCell(r,c);if(cell!=null&&!cell.IsWalkable()&&cell.ServiceOwner==null){forbidden=cell;break;}}
        Check(forbidden!=null&&!sketch.Append(forbidden)&&Same(oldDraft,sketch.Draft),"Arrasto por construção é rejeitado sem corromper o desenho");
        var pointer=new PointerEventData(EventSystem.current){button=PointerEventData.InputButton.Left,
            pressPosition=RectTransformUtility.WorldToScreenPoint(null,grid.VehicleCell.transform.position),
            position=RectTransformUtility.WorldToScreenPoint(null,grid.VehicleCell.transform.position)};
        sketch.BeginStroke(pointer);sketch.EndStroke();
        Check(Same(oldDraft,sketch.Draft),"Arrasto sem trecho válido preserva o rascunho");
        sketch.BeginStroke(pointer);pointer.position=RectTransformUtility.WorldToScreenPoint(null,complete[0].transform.position);sketch.ContinueStroke(pointer);sketch.EndStroke();
        Check(sketch.Draft.Count==1,"Redesenho substitui o rascunho só ao entrar no primeiro trecho válido");
        sketch.Undo();Check(Same(oldDraft,sketch.Draft),"Desfazer recupera o rascunho anterior ao redesenho");
        sketch.Clear();sketch.Clear();
        pointer.position=pointer.pressPosition;
        sketch.BeginStroke(pointer);pointer.position=RectTransformUtility.WorldToScreenPoint(null,complete[0].transform.position);sketch.ContinueStroke(pointer);sketch.EndStroke();
        Check(sketch.Draft.Count>0,"Entrada de arrasto em coordenadas da tela encaixa no primeiro trecho real");
        Check(!sketch.DraftIsValid,"Um trecho desenhado não é confundido com a operação completa");
        sketch.Undo();Check(sketch.Draft.Count==0,"Desfazer remove o trecho arrastado");
        sketch.Cancel();Check(!sketch.IsDrawing,"Cancelar sai da edição");
        Check(dm.moneyManager.GetCurrentMoney()==money&&grid.fuelManager.GetPercentage(grid.vehicleManager.currentVehicle)==fuel&&grid.maintenanceManager.GetCurrentCondition()==condition,"Desenho não cobra ou modifica recursos");
        Check(dm.GetPendingOrderCount()==pending&&dm.GetCurrentDeliveryTime()==deadline,"Validação preserva carga e prazo");
        return lines;
    }
    static bool Same(IReadOnlyList<GridCell> a,IReadOnlyList<GridCell> b)
    {if(a.Count!=b.Count)return false;for(int i=0;i<a.Count;i++)if(a[i]!=b[i])return false;return true;}
}
