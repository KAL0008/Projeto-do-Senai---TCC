using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// Verificações repetíveis do modelo; não modificam a cena nem o progresso do jogador.
public static class TrafficRoadNetworkChecks
{

    public static void Run()
    {
        List<string> results = RunModelChecks();
        Debug.Log("Rede viária: " + results.Count + " verificações aprovadas.\n" + string.Join("\n", results));
    }

    public static List<string> RunModelChecks()
    {
        var results = new List<string>();
        Action<bool, string> check = (ok, message) => { if (!ok) throw new Exception(message); results.Add(message); };
        var cells = new GridCell.CellType[5, 7];
        Func<TrafficRoadNetwork> build = () => TrafficRoadNetwork.Build(5, 7, 70, (r, c) => cells[r, c]);
        var path = new List<int>();
        var net = build();
        check(net.Nodes.Count == 0 && net.Portals.Count == 0 && !net.TryFindPortalRoute(0, 1, path), "Mapa sem ruas não gera rotas fantasmas.");
        for (int c = 0; c < 7; c++) cells[2, c] = GridCell.CellType.Road;
        cells[2, 0] = cells[2, 6] = GridCell.CellType.TrafficAccess;
        net = build();
        check(net.ComponentCount == 1 && net.UsablePortalCount == 2 && net.LinkCount == 6, "Rua liga duas bordas na mesma componente.");
        check(net.TryFindPortalRoute(0, 1, path) && path.Count == 7, "Entrada encontra saída pela rua real.");
        int first = path[0], next = path[1];
        check(net.TryGetLaneSegment(first, next, out var forward)
            && net.TryGetLaneSegment(next, first, out var reverse)
            && forward.Start.y < net.Nodes[first].Position.y && reverse.End.y > net.Nodes[first].Position.y,
            "Os dois sentidos usam faixas distintas pela direita.");
        check(!net.TryGetLaneSegment(first, path[3], out _) && !net.TryFindNodeRoute(-1, next, path), "Sem atalhos diagonais, saltos ou índices inválidos.");
        path.Add(999);
        check(!net.TryFindPortalRoute(0, 0, path) && path.Count == 0, "Entrada e saída iguais rejeitadas sem rota antiga residual.");
        cells[1, 3] = GridCell.CellType.Road; cells[0, 3] = GridCell.CellType.Road;
        net = build(); net.TryGetNode(0, 3, out var deadEnd); net.TryGetNode(2, 3, out var junction);
        check(deadEnd.IsDeadEnd && junction.IsIntersection, "Reconhece rua sem saída e cruzamento.");
        check(net.TryFindNodeRoute(deadEnd.Id, net.Portals[0].NodeId, path), "Rua sem saída consegue voltar à rede.");
        cells[2, 1] = GridCell.CellType.Blocked; net = build();
        check(!net.TryGetNode(2, 1, out _) && net.UsablePortalCount == 0
            && !net.TryFindPortalRoute(0, 1, path), "Entrada bloqueada fica indisponível e não atravessa interdição.");
        cells[2, 1] = GridCell.CellType.Road; cells[2, 3] = GridCell.CellType.DistributionCenter;
        cells[1, 3] = GridCell.CellType.Workshop; cells[0, 3] = GridCell.CellType.FuelStation;
        net = build();
        check(!net.TryGetNode(2, 3, out _) && !net.TryGetNode(1, 3, out _)
            && !net.TryGetNode(0, 3, out _) && !net.TryFindPortalRoute(0, 1, path),
            "NPCs não atravessam Centro, oficina ou posto para fechar uma rota.");
        cells[2, 3] = GridCell.CellType.Congested; net = build();
        check(net.TryFindPortalRoute(0, 1, path) && net.UnservedNodeCount == 0, "Congestionamento continua transitável e permite recuperação da rede.");
        check(net.Portals[0].EntryPosition != net.Portals[0].ExitPosition,
            "Acesso tem pontos externos distintos de entrada e saída.");
        return results;
    }
}
