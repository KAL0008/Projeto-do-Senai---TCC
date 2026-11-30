#if UNITY_EDITOR
using System.Collections.Generic;
#endif
using UnityEngine;

[RequireComponent(typeof(GridManager))]
[DisallowMultipleComponent]
public class TrafficRoadNetworkView : MonoBehaviour
{
    [Header("Referência à grade existente")]
    [SerializeField] private GridManager gridManager;
#if UNITY_EDITOR
    [Header("Diagnóstico na Scene — somente no Editor")]
    [SerializeField] private bool showNetworkGizmos = true;
    [SerializeField] private bool showLaneDirections;
    [SerializeField] private bool showNodeLabels;
    [SerializeField] private bool showTestRoute = true;
    [Min(0), SerializeField] private int debugEntry;
    [Min(0), SerializeField] private int debugExit = 1;
#endif
    private TrafficRoadNetwork network;
    private bool dirty = true;
    public int Revision { get; private set; }
    public TrafficRoadNetwork Network { get { EnsureNetwork(); return network; } }

    void OnEnable()
    {
        if (gridManager == null) gridManager = GetComponent<GridManager>();
        if (gridManager != null) gridManager.RoadLayoutChanged += MarkDirty;
        dirty = true;
    }
    void OnDisable()
    {
        if (gridManager != null) gridManager.RoadLayoutChanged -= MarkDirty;
        network = null; dirty = true;
    }
    void MarkDirty() { dirty = true; }
    void LateUpdate() { EnsureNetwork(); }
    void EnsureNetwork()
    {
        if (!dirty) return;
        if (gridManager == null || !gridManager.HasMap) { network = null; return; }
        network = TrafficRoadNetwork.Build(gridManager.rows, gridManager.columns, gridManager.cellSize,
            (r, c) => gridManager.GetCell(r, c).baseCellType);
        dirty = false; Revision++;
    }

    [ContextMenu("Diagnóstico/Atualizar e validar rede")]
    void ValidateNetwork()
    {
        MarkDirty(); EnsureNetwork();
        Debug.Log(network != null ? network.Summary : "Inicie a partida para gerar a rede viária.", this);
    }

#if UNITY_EDITOR
    readonly List<int> debugRoute = new List<int>();
    Vector3 World(Vector2 point) => gridManager.gridParent.TransformPoint(new Vector3(point.x, point.y, 0));
    void OnDrawGizmos()
    {
        if (!Application.isPlaying || !showNetworkGizmos || !isActiveAndEnabled) return;
        EnsureNetwork();
        if (network == null || gridManager.gridParent == null) return;
        float scale = gridManager.gridParent.lossyScale.x;
        float radius = network.CellSize * .045f * Mathf.Abs(scale);
        foreach (var node in network.Nodes)
        {
            Gizmos.color = new Color(.25f, .75f, .85f, .6f);
            foreach (int next in node.Neighbours)
            {
                if (next > node.Id) Gizmos.DrawLine(World(node.Position), World(network.Nodes[next].Position));
                if (showLaneDirections && network.TryGetLaneSegment(node.Id, next, out var lane))
                {
                    Vector2 a = Vector2.Lerp(lane.Start, lane.End, .38f), b = Vector2.Lerp(lane.Start, lane.End, .62f);
                    Vector2 back = (a - b).normalized * network.CellSize * .08f;
                    Vector2 side = new Vector2(-back.y, back.x) * .5f;
                    Gizmos.DrawLine(World(a), World(b)); Gizmos.DrawLine(World(b), World(b + back + side)); Gizmos.DrawLine(World(b), World(b + back - side));
                }
            }
            Gizmos.color = !node.HasExternalRoute ? Color.magenta : node.IsIntersection
                ? new Color(1, .65f, .15f) : node.IsDeadEnd ? Color.yellow : Color.cyan;
            Gizmos.DrawSphere(World(node.Position), radius);
            if (showNodeLabels) UnityEditor.Handles.Label(World(node.Position), node.Row + "," + node.Column);
        }
        for (int i = 0; i < network.Portals.Count; i++)
        {
            var portal = network.Portals[i];
            Gizmos.color = portal.IsUsable ? Color.green : Color.red;
            Gizmos.DrawCube(World(portal.EntryPosition), Vector3.one * radius * 2f);
            Gizmos.DrawLine(World(portal.EntryPosition), World(network.Nodes[portal.NodeId].Position));
            UnityEditor.Handles.Label(World(portal.EntryPosition), "Entrada " + i + (portal.IsUsable ? "" : " indisponível"));
            Gizmos.color = portal.IsUsable ? Color.cyan : Color.red;
            Gizmos.DrawSphere(World(portal.ExitPosition), radius);
        }
        Gizmos.color = Color.red;
        for (int r = 0; r < gridManager.rows; r++) for (int c = 0; c < gridManager.columns; c++)
        {
            GridCell cell = gridManager.GetCell(r, c);
            if (cell == null || !cell.IsBlocked()) continue;
            Vector2 p = cell.GetComponent<RectTransform>().anchoredPosition;
            Vector2 d = Vector2.one * network.CellSize * .16f;
            Gizmos.DrawLine(World(p - d), World(p + d));
            d.x = -d.x; Gizmos.DrawLine(World(p - d), World(p + d));
        }
        if (showTestRoute && network.TryFindPortalRoute(debugEntry, debugExit, debugRoute))
        {
            Gizmos.color = new Color(.7f, 1, .15f);
            for (int i = 1; i < debugRoute.Count; i++)
                Gizmos.DrawLine(World(network.Nodes[debugRoute[i - 1]].Position), World(network.Nodes[debugRoute[i]].Position));
        }
    }
#endif
}
