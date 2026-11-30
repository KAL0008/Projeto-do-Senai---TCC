using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class RoadsideEvent : MonoBehaviour
{
    DeliveryManager delivery;
    UrbanEventDirector director;
    RoadsideEventVisual visual;
    readonly List<RoadObstacle> obstacles=new List<RoadObstacle>(2);
    public UrbanEventKind Kind {get;private set;}
    public GridCell Cell {get;private set;}
    public Vector2 Heading {get;private set;}
    public bool PickupAccepted {get;private set;}
    public bool PickupCollected {get;private set;}
    public float LastPickupReward {get;private set;}
    public bool HasRoadBlock=>Cell!=null&&Kind!=UrbanEventKind.OptionalPickup&&Kind!=UrbanEventKind.None;
    public bool PickupOffered=>Kind==UrbanEventKind.OptionalPickup&&Cell!=null&&!PickupAccepted;
    public Vector2 Position=>Cell!=null?((RectTransform)Cell.transform).anchoredPosition:Vector2.zero;
    void Awake(){delivery=GetComponent<DeliveryManager>();director=GetComponent<UrbanEventDirector>();}
    public bool TryBegin(UrbanEventKind kind)
    {
        LastPickupReward=0;
        var grid=delivery.gridManager;var path=grid.LogisticsPlan?.UpcomingPath();
        if(path==null||path.Count<5||grid.Traffic==null)return false;
        if(kind==UrbanEventKind.OptionalPickup&&delivery.cargoManager.UsedSpaces>=CargoManager.GetCapacity(grid.vehicleManager.currentVehicle))return false;
        var network=grid.Traffic.PrepareDeliveryNetwork();if(network==null)return false;
        for(int i=3;i<path.Count-1;i++)
        {
            var cell=path[i];if(cell==null||cell.baseCellType!=GridCell.CellType.Road||cell.ServiceOwner!=null||cell.ServiceEntrance!=null||cell.DeliveryAddressLot!=null)continue;
            if(!network.TryGetNode(cell.row,cell.column,out var node)||node.Neighbours.Count!=2||node.IsIntersection)continue;
            var before=path[i-1];var after=path[i+1];
            Vector2 heading=new Vector2(cell.column-before.column,cell.row-before.row);
            if(heading.sqrMagnitude!=1||new Vector2(after.column-cell.column,after.row-cell.row)!=heading)continue;
            var position=((RectTransform)cell.transform).anchoredPosition;
            if(Vector2.Distance(position,grid.RecoveryVehiclePosition)<grid.cellSize*2.5f)continue;
            if(kind!=UrbanEventKind.OptionalPickup&&!grid.Traffic.Simulation.IncidentAreaClear(position,grid.cellSize*1.2f))continue;
            Cell=cell;Heading=heading;Kind=kind;
            if(kind!=UrbanEventKind.OptionalPickup&&!grid.IncidentDetoursAvailable()){Cell=null;Kind=UrbanEventKind.None;continue;}
            obstacles.Clear();
            if(kind!=UrbanEventKind.OptionalPickup)
            {
                obstacles.Add(new RoadObstacle(position+TrafficRoadNetwork.RightLane(heading,grid.cellSize),heading));
                if(kind==UrbanEventKind.EmergencyWorks)obstacles.Add(new RoadObstacle(position+TrafficRoadNetwork.RightLane(-heading,grid.cellSize),-heading));
                grid.Traffic.Simulation.SetRoadObstacles(obstacles);
            }
            var go=new GameObject("Ocorrência na via",typeof(RectTransform));go.layer=grid.gridParent.gameObject.layer;
            go.transform.SetParent(grid.gridParent,false);visual=go.AddComponent<RoadsideEventVisual>();visual.Configure(this,grid,director);
            return true;
        }
        return false;
    }
    public bool BlocksRoute(GridCell from,GridCell to)
    {
        if(!HasRoadBlock||to!=Cell||from==null)return false;
        return Kind==UrbanEventKind.EmergencyWorks||Vector2.Dot(new Vector2(to.column-from.column,to.row-from.row),Heading)>.9f;
    }
    public void Locate(){if(Cell!=null&&delivery!=null&&delivery.gridManager!=null&&delivery.gridManager.Navigation!=null)delivery.gridManager.Navigation.FocusCell(Cell);}
    public bool AcceptPickup()
    {
        if(!PickupOffered||!director.CanAdvance||!delivery.gridManager.LogisticsPlan.UpcomingPath().Contains(Cell)||!delivery.cargoManager.TryReservePickup())return false;
        PickupAccepted=true;delivery.ExtendActiveDeadline(10);director.PickupAccepted();GameAudio.Play(GameSound.Select);return true;
    }
    public void DeclinePickup(){if(PickupOffered)director.ClearEvent();}
    void Update()
    {
        if(!PickupAccepted||PickupCollected||Cell==null||!director.CanAdvance)return;
        var grid=delivery.gridManager;
        var point=Position+TrafficRoadNetwork.RightLane(Heading,grid.cellSize);
        if(Vector2.Distance(grid.RecoveryVehiclePosition,point)>grid.cellSize*.29f)return;
        PickupCollected=true;director.PickupCollected();GameAudio.Play(GameSound.Select);
    }
    public void ReturnedToCenter()
    {
        if(Kind!=UrbanEventKind.OptionalPickup){if(HasRoadBlock)director.ClearEvent();return;}
        bool paid=PickupCollected;
        if(paid){LastPickupReward=25;delivery.moneyManager.AddMoney(25);delivery.Learning?.RecordPickupRevenue(25);}
        director.ClearEvent();
        delivery.ShowOperationNotice(paid?"<b>Coleta concluída no Centro</b> • Bônus de R$ 25,00 creditado. O espaço do veículo foi liberado."
            :"Coleta encerrada sem cobrança. O pacote não foi recolhido; o espaço reservado foi liberado.");
    }
    public void Clear()
    {
        if(delivery!=null&&delivery.gridManager!=null)
        {
            if(HasRoadBlock&&delivery.gridManager.Traffic!=null)delivery.gridManager.Traffic.Simulation?.SetRoadObstacles(null);
            if(PickupAccepted&&delivery.cargoManager!=null)delivery.cargoManager.ReleasePickup();
        }
        if(visual!=null)Destroy(visual.gameObject);
        Cell=null;Kind=UrbanEventKind.None;PickupAccepted=PickupCollected=false;obstacles.Clear();
    }
}
