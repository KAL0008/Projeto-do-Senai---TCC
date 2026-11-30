using System;
using System.Collections.Generic;
using UnityEngine;

// Dados da rede de NPCs. Não instancia objetos, não movimenta entregas e não altera células.
public sealed class TrafficRoadNetwork
{
    public sealed class Node
    {
        public int Id { get; internal set; }
        public int Row { get; internal set; }
        public int Column { get; internal set; }
        public Vector2 Position { get; internal set; }
        public int Component { get; internal set; }
        public bool HasExternalRoute { get; internal set; }
        public bool IsIntersection => neighbours.Count >= 3;
        public bool IsDeadEnd => neighbours.Count == 1;
        public IReadOnlyList<int> Neighbours => neighbours;
        internal readonly List<int> neighbours = new List<int>(4);
    }

    public sealed class Portal
    {
        public int NodeId { get; internal set; }
        public Vector2 Outward { get; internal set; }
        public bool IsUsable { get; internal set; }
        public Vector2 EntryPosition { get; internal set; }
        public Vector2 ExitPosition { get; internal set; }
    }

    public readonly struct LaneSegment
    {
        public readonly Vector2 Start, End;
        public LaneSegment(Vector2 start, Vector2 end) { Start = start; End = end; }
    }

    readonly List<Node> nodes = new List<Node>();
    readonly List<Portal> portals = new List<Portal>();
    int[,] ids;
    public IReadOnlyList<Node> Nodes => nodes;
    public IReadOnlyList<Portal> Portals => portals;
    public float CellSize { get; private set; }
    public int ComponentCount { get; private set; }
    public int UnservedNodeCount { get; private set; }
    public int UsablePortalCount { get; private set; }
    public int LinkCount { get; private set; }
    public int IntersectionCount { get; private set; }

    public static bool IsNpcRoad(GridCell.CellType type)
    {
        return type == GridCell.CellType.Road || type == GridCell.CellType.Congested
            || type == GridCell.CellType.TrafficAccess;
    }

    public static TrafficRoadNetwork Build(int rows, int columns, float cellSize,
        Func<int, int, GridCell.CellType> typeAt)
    {
        if (rows < 1 || columns < 1 || cellSize <= 0 || float.IsNaN(cellSize)
            || float.IsInfinity(cellSize) || typeAt == null) throw new ArgumentException("Grade viária inválida.");
        var network = new TrafficRoadNetwork { CellSize = cellSize, ids = new int[rows, columns] };
        for (int r = 0; r < rows; r++)
            for (int c = 0; c < columns; c++)
            {
                network.ids[r, c] = -1;
                GridCell.CellType type = typeAt(r, c);
                if (!IsNpcRoad(type)) continue;
                var node = new Node { Id = network.nodes.Count, Row = r, Column = c,
                    Component = -1, Position = new Vector2(c - (columns - 1) * .5f, r - (rows - 1) * .5f) * cellSize };
                network.nodes.Add(node); network.ids[r, c] = node.Id;
                if (type != GridCell.CellType.TrafficAccess) continue;
                Vector2 outward = c == 0 ? Vector2.left : c == columns - 1 ? Vector2.right
                    : r == 0 ? Vector2.down : r == rows - 1 ? Vector2.up : Vector2.zero;
                if (outward == Vector2.zero) continue;
                Vector2 outside = node.Position + outward * cellSize * .85f;
                network.portals.Add(new Portal { NodeId = node.Id, Outward = outward,
                    EntryPosition = outside + RightLane(-outward, cellSize),
                    ExitPosition = outside + RightLane(outward, cellSize) });
            }
        foreach (Node node in network.nodes)
        {
            network.Connect(node, node.Row + 1, node.Column);
            network.Connect(node, node.Row, node.Column + 1);
            network.Connect(node, node.Row - 1, node.Column);
            network.Connect(node, node.Row, node.Column - 1);
            network.LinkCount += node.neighbours.Count;
            if (node.IsIntersection) network.IntersectionCount++;
        }
        network.LinkCount /= 2;
        network.ValidateComponents();
        return network;
    }

    void Connect(Node node, int row, int column)
    {
        if (TryGetNode(row, column, out Node neighbour)) node.neighbours.Add(neighbour.Id);
    }

    public bool TryGetNode(int row, int column, out Node node)
    {
        node = null;
        if (row < 0 || column < 0 || row >= ids.GetLength(0) || column >= ids.GetLength(1)) return false;
        int id = ids[row, column];
        if (id < 0) return false;
        node = nodes[id]; return true;
    }

    void ValidateComponents()
    {
        var pending = new Queue<int>();
        foreach (Node root in nodes)
        {
            if (root.Component >= 0) continue;
            int component = ComponentCount++;
            root.Component = component; pending.Enqueue(root.Id);
            while (pending.Count > 0)
            {
                Node node = nodes[pending.Dequeue()];
                foreach (int id in node.neighbours)
                {
                    if (nodes[id].Component >= 0) continue;
                    nodes[id].Component = component; pending.Enqueue(id);
                }
            }
        }
        var count = new int[ComponentCount];
        foreach (Portal portal in portals)
            if (nodes[portal.NodeId].neighbours.Count > 0) count[nodes[portal.NodeId].Component]++;
        foreach (Portal portal in portals)
        {
            portal.IsUsable = nodes[portal.NodeId].neighbours.Count > 0 && count[nodes[portal.NodeId].Component] >= 2;
            if (portal.IsUsable) UsablePortalCount++;
        }
        foreach (Node node in nodes)
        {
            node.HasExternalRoute = count[node.Component] >= 2;
            if (!node.HasExternalRoute) UnservedNodeCount++;
        }
    }

    public static Vector2 RightLane(Vector2 direction, float cellSize)
    {
        Vector2 forward = direction.normalized;
        return new Vector2(forward.y, -forward.x) * cellSize * .225f;
    }

    public bool TryGetLaneSegment(int from, int to, out LaneSegment lane)
    {
        lane = default;
        if (from < 0 || to < 0 || from >= nodes.Count || to >= nodes.Count
            || !nodes[from].neighbours.Contains(to)) return false;
        Vector2 offset = RightLane(nodes[to].Position - nodes[from].Position, CellSize);
        lane = new LaneSegment(nodes[from].Position + offset, nodes[to].Position + offset);
        return true;
    }

    // Uma busca somente quando uma rota é solicitada; nenhuma busca por frame.
    public bool TryFindPortalRoute(int entry, int exit, List<int> route)
    {
        if (route == null) throw new ArgumentNullException(nameof(route));
        route.Clear();
        if (entry == exit || entry < 0 || exit < 0 || entry >= portals.Count || exit >= portals.Count
            || !portals[entry].IsUsable || !portals[exit].IsUsable) return false;
        return TryFindNodeRoute(portals[entry].NodeId, portals[exit].NodeId, route);
    }

    public bool TryFindNodeRoute(int start, int end, List<int> route)
    {
        if (route == null) throw new ArgumentNullException(nameof(route));
        route.Clear();
        if (start < 0 || end < 0 || start >= nodes.Count || end >= nodes.Count
            || nodes[start].Component != nodes[end].Component) return false;
        var previous = new int[nodes.Count];
        for (int i = 0; i < previous.Length; i++) previous[i] = -1;
        var pending = new Queue<int>(); previous[start] = start; pending.Enqueue(start);
        while (pending.Count > 0 && previous[end] < 0)
        {
            int id = pending.Dequeue();
            foreach (int next in nodes[id].neighbours)
                if (previous[next] < 0) { previous[next] = id; pending.Enqueue(next); }
        }
        if (previous[end] < 0) return false;
        for (int id = end; ; id = previous[id]) { route.Add(id); if (id == start) break; }
        route.Reverse(); return true;
    }

    public string Summary => "Nós: " + nodes.Count + " | Ligações: " + LinkCount
        + " | Cruzamentos: " + IntersectionCount + " | Acessos válidos: " + UsablePortalCount + "/" + portals.Count
        + " | Componentes: " + ComponentCount + " | Nós sem entrada/saída: " + UnservedNodeCount;
}
