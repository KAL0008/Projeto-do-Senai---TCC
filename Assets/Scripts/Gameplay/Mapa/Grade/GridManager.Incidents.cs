public partial class GridManager
{
    public bool IncidentDetoursAvailable()
    {
        if(!HasMap||VehicleCell==null||distributionCenterCell==null)return false;
        if(FindPath(VehicleCell,distributionCenterCell,true)==null)return false;
        foreach(var target in deliveryDestinations)
            if(FindPath(VehicleCell,target,true)==null||FindPath(distributionCenterCell,target,true)==null||FindPath(target,distributionCenterCell,true)==null)return false;
        return true;
    }
}
