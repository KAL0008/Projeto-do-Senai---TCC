using UnityEngine;
using TMPro;

// Referências compartilhadas: uma textura por atlas, sem duplicar imagens por célula.
public class UrbanVisualTheme : ScriptableObject
{
    [System.Serializable]
    public struct LotGroundStyle
    {
        public Sprite sprite;
        public Color sourceColor;
        public float tolerance;
    }
    [Header("Cor-base compartilhada dos lotes")]
    public Color lotGrassColor=new Color32(88,116,70,255);
    public Material lotGrassMaterial;
    public LotGroundStyle[] lotGroundStyles;
    [Header("Cidade ilustrada para câmera livre")]
    public bool useCityOverhaul;
    public Sprite[] cityLotsSouth, cityLotsEast, cityLotsNorth, cityLotsWest;
    [Header("Locais interagíveis — Centro, oficina e posto")]
    [Tooltip("Ordem por direção: Centro de distribuição, oficina, posto. Os símbolos dos telhados distinguem cada função.")]
    public Sprite[] cityServicesSouth, cityServicesEast, cityServicesNorth, cityServicesWest;
    public Sprite cityGrass, cityConcrete, cityPavers, cityCrosswalk;
    public Sprite cityLaneDash;
    public Color cityGrassTint=Color.white;
    public Material cityRoadMaterial, cityCrosswalkMaterial;
    public Sprite[] cityBikeFrames;
    public Sprite cityBikeStopped;
    [Header("Somente cenário — praças e equipamentos urbanos")]
    public Sprite[] cityNature;
    [Tooltip("Praças, pátios e equipamentos urbanos nos interiores dos quarteirões.")]
    public bool cityUrbanPlazas;
    public Sprite[] cityVerge;
    public Sprite[] cityResidential;
    [Header("Edifícios urbanos — dezoito modelos, quatro fachadas por modelo")]
    public Sprite[] cityUrbanBuildings;
    [Header("Teste de ícones ilustrados e coloridos")]
    public bool colorfulInterfaceIcons;
    [Header("Vida da cidade — quadros de animação")]
    public Sprite[] pedestrianFrames;
    public Sprite[] pedestrianDirectionalFrames;
    public bool useTinyNeighboursPedestrians;
    public Sprite[] tinyNeighboursPedestrianFrames;
    public Sprite[] waterRippleFrames;
    public Sprite busStopSign,busShelter,shopParcels,shopSign;
    public Sprite NatureLot(uint seed)
        => cityNature!=null&&cityNature.Length>0 ? cityNature[(int)(seed%(uint)cityNature.Length)] : null;
    public Sprite CityLot(int index,int turns)
    {
        int house=index==0||index==1?0:index==2||index==12?1:index==3||index==13?2:-1;
        if(house>=0&&cityResidential!=null&&cityResidential.Length==12)return cityResidential[(turns&3)*3+house];
        var list=turns==1?cityLotsEast:turns==2?cityLotsNorth:turns==3?cityLotsWest:cityLotsSouth;
        return list!=null&&list.Length==20?list[Mathf.Clamp(index,0,19)]:null;
    }
    public Sprite CityService(GridCell.CellType type,int turns)
    {
        int index=type==GridCell.CellType.DistributionCenter?0:type==GridCell.CellType.Workshop?1:type==GridCell.CellType.FuelStation?2:-1;
        var list=turns==1?cityServicesEast:turns==2?cityServicesNorth:turns==3?cityServicesWest:cityServicesSouth;
        return index>=0&&list!=null&&list.Length>=3?list[index]:null;
    }
    public TMP_FontAsset titleFont;
    public TMP_FontAsset subtitleFont;
    public TMP_FontAsset bodyFont;
    public bool reverseVanTop;
    public Sprite recoveryTruckSide;
    public Sprite[] vehiclesTop;
    public Sprite[] vehiclesSide;
    public Sprite[] neighborhood;
    public Sprite distributionCenter;
    public Sprite deliveryMarker;
    public Sprite workshop;
    public Sprite fuelStation;
    public Sprite[] trafficCars;
    public Sprite recoveryTruck;
    public Sprite buttonSurface;
    public Sprite roadworks;
    public Sprite fuelIcon, batteryIcon, maintenanceIcon, warningIcon;
    public Sprite profileAvatar, serviceMarker, supportMarker, selectedMarker;
    public Sprite deliveryMarkerActive, parcelIcon, arrivalCheck, arrivalParking;
    public Sprite starEarned, starPending, focusRing, routeArrow;
    public Sprite workshopMarker, fuelMarker;
    public Sprite[] neighborhoodEast, neighborhoodNorth, neighborhoodWest;
    public Sprite[] distributionCenterViews, workshopViews, fuelStationViews;
    public bool HasDirectionalNeighborhood => neighborhoodEast!=null&&neighborhoodEast.Length==16
        &&neighborhoodNorth!=null&&neighborhoodNorth.Length==16&&neighborhoodWest!=null&&neighborhoodWest.Length==16;
    public Sprite Neighborhood(int index,int turns)
    {
        if(useCityOverhaul)return CityLot(index,turns);
        if(index<16&&HasDirectionalNeighborhood){var list=turns==1?neighborhoodEast:turns==2?neighborhoodNorth:turns==3?neighborhoodWest:null;if(list!=null)return list[index];}
        return neighborhood!=null&&index>=0&&index<neighborhood.Length?neighborhood[index]:null;
    }
    Sprite[] ServiceViews(GridCell.CellType type) => type==GridCell.CellType.DistributionCenter?distributionCenterViews
        :type==GridCell.CellType.Workshop?workshopViews:type==GridCell.CellType.FuelStation?fuelStationViews:null;
    public bool HasDirectionalService(GridCell.CellType type){var views=ServiceViews(type);return views!=null&&views.Length==4;}
    public Sprite Service(GridCell.CellType type,int turns)
    {
        var views=ServiceViews(type);if(views!=null&&views.Length==4)return views[turns&3];
        return type==GridCell.CellType.DistributionCenter?distributionCenter:type==GridCell.CellType.Workshop?workshop:type==GridCell.CellType.FuelStation?fuelStation:null;
    }
    private static UrbanVisualTheme instance;
    public static UrbanVisualTheme Current => instance != null ? instance
        : instance = Resources.Load<UrbanVisualTheme>("Icons/UrbanVisualTheme");

    public Sprite Vehicle(int index, bool side)
    {
        var list = side ? vehiclesSide : vehiclesTop;
        return list != null && index >= 0 && index < list.Length ? list[index] : null;
    }
}



