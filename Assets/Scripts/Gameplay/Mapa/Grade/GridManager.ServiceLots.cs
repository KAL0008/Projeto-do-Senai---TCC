using System.Collections.Generic;
using UnityEngine;

public partial class GridManager
{
    struct ServiceLot { public int Row, Column; public GridCell Anchor, Entrance; }

    void AllocateServiceLot(GridCell.CellType type, out GridCell service, out GridCell entrance)
    {
        var candidates = new List<ServiceLot>();
        float closest = float.MaxValue;
        for (int r = 0; r < rows - 1; r++)
        for (int c = 0; c < columns - 1; c++)
        {
            bool empty = true;
            for (int y = r; y <= r + 1; y++)
            for (int x = c; x <= c + 1; x++)
                empty &= gridCells[y,x].baseCellType == GridCell.CellType.Empty;
            if (!empty) continue;
            float distance = Mathf.Abs(r + .5f - rows / 2f) + Mathf.Abs(c + .5f - columns / 2f);
            if (type == GridCell.CellType.DistributionCenter && distance > closest) continue;
            for (int y = r; y <= r + 1; y++)
            for (int x = c; x <= c + 1; x++)
            foreach (var delta in new[]{Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left})
            {
                // A célula de acesso fica junto à vaga central, sem atravessar uma rua vizinha.
                if (delta == Vector2Int.down && x != c+1 || delta == Vector2Int.up && x != c
                    || delta == Vector2Int.right && y != r+1 || delta == Vector2Int.left && y != r) continue;
                int ey = y + delta.y, ex = x + delta.x;
                if (!IsServiceEntrancePosition(ey, ex)) continue;
                if (type == GridCell.CellType.DistributionCenter && distance < closest)
                { candidates.Clear(); closest = distance; }
                candidates.Add(new ServiceLot { Row=r, Column=c, Anchor=gridCells[y,x], Entrance=gridCells[ey,ex] });
            }
        }
        service = entrance = null;
        if (candidates.Count == 0) { Debug.LogError("Sem lote 2x2 disponível para " + type); return; }
        var lot = candidates[Random.Range(0,candidates.Count)];
        service = lot.Anchor; entrance = lot.Entrance;
        for (int y=lot.Row;y<=lot.Row+1;y++)
        for (int x=lot.Column;x<=lot.Column+1;x++)
        {
            var tile=gridCells[y,x]; tile.ServiceOwner=service;
            tile.SetBaseType(tile==service ? type : GridCell.CellType.ServiceGround);
        }
        service.ServiceEntrance=entrance;
        service.ConfigureRoadVisual(entrance.row>service.row, entrance.column>service.column,
            entrance.row<service.row, entrance.column<service.column);
        service.SetServiceFootprint(lot.Row,lot.Column);
        service.transform.SetAsLastSibling();
    }
}
