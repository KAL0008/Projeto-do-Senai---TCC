using System.Collections.Generic;
using UnityEngine;

public partial class GridManager
{
    // A query only: do not call ApplyDeliveryTour, select cells or change deadlines.
    // All current orders share one cargo deadline. Greedy arrival time takes the
    // current vehicle, rain and congestion into account; it is not an optimum.
    public List<GridCell> SuggestDeliverySequence(IReadOnlyList<GridCell> existing)
    {
        if(!HasMap||IsMoving())return null;
        var pending=GetPendingDestinations();var result=new List<GridCell>();
        var current=VehicleCell;
        while(pending.Count>0)
        {
            GridCell best=null;float score=float.PositiveInfinity;
            foreach(var destination in pending)
            {
                var candidate=FindPath(current,destination,preferShortestRoute);
                if(candidate==null||candidate.Count==0)continue;
                float value=EstimateFrom(current,candidate);
                if(value<score){score=value;best=destination;}
            }
            if(best==null)return null;
            result.Add(best);pending.Remove(best);current=best;
            // Match the existing vehicle's departure lane after a delivery.
            if(best.DeliveryAddressLot!=null)
            {
                var h=best.DeliveryHeading;var departure=GetCell(best.row+Mathf.RoundToInt(h.y),best.column+Mathf.RoundToInt(h.x));
                if(departure!=null&&GetNeighbours(best).Contains(departure))current=departure;
            }
        }
        return result;
    }
}
