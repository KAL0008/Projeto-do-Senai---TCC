using System.Collections.Generic;

// Consulta de planejamento; não altera a seleção, o prazo ou a carga.
public sealed class DeliveryTourPlan
{
    public readonly List<int> stops = new List<int>();
    // Path prefix ending at each stop actually served by the existing navigator.
    public readonly List<int> stopPathCounts = new List<int>();
    public readonly List<GridCell> path = new List<GridCell>();
    public RouteEstimate deliveries, withReturn;
    public bool complete, returnAvailable;
}
