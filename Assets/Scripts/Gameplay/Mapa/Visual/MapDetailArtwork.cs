using UnityEngine;using UnityEngine.UI;
public class MapDetailArtwork : Image {
 GridCell.CellType service;int turns;
 public static bool HasSprite(GridCell.CellType type){var t=UrbanVisualTheme.Current;return t!=null&&(type==GridCell.CellType.Blocked?t.roadworks!=null:type==GridCell.CellType.DistributionCenter?t.distributionCenter!=null:type==GridCell.CellType.Workshop?t.workshop!=null:type==GridCell.CellType.FuelStation&&t.fuelStation!=null);}
 public void Configure(GridCell.CellType value,int rotation){service=value;turns=rotation;Refresh();}
 void LateUpdate()=>Refresh();
 void Refresh()
 {
    var theme = UrbanVisualTheme.Current;
    var modern = theme != null && theme.useCityOverhaul ? theme.CityService(service, turns) : null;
    sprite = service == GridCell.CellType.Blocked
        ? SpriteArt.Get("service-8-" + turns)
        : modern ?? theme?.Service(service, turns);
    material = null;
    raycastTarget = false;
    preserveAspect = modern != null;
 }
}
