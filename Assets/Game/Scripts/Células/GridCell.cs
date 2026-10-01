using UnityEngine;
using UnityEngine.UI;
using TMPro;

[RequireComponent(typeof(Image), typeof(Button))]
public class GridCell : MonoBehaviour
{
    public int row;
    public int column;
    public enum CellType
    {
        Empty, Road, Origin, Destination, Workshop,
        DistributionCenter, MiniCenterLocked, Congested, Blocked
    }
    public CellType cellType = CellType.Empty;
    public CellType baseCellType = CellType.Empty;
    [Header("Interface")]
    public TMP_Text cellLabel;
    private Button button;
    private GridManager gridManager;
    private GridCellArtwork artwork;
    private bool isRouteHighlighted;
    private bool isSelected;
    private int routeConnections;
    private bool north, east, south, west;

    void Awake()
    {
        Image background = GetComponent<Image>();
        background.color = Color.clear;
        background.raycastTarget = true;
        button = GetComponent<Button>();
        button.transition = Selectable.Transition.None;
        button.onClick.AddListener(OnCellClicked);
        gridManager = FindFirstObjectByType<GridManager>();

        GameObject visual = new GameObject("VisualCelula", typeof(RectTransform),
            typeof(CanvasRenderer), typeof(GridCellArtwork));
        visual.transform.SetParent(transform, false);
        visual.transform.SetAsFirstSibling();
        RectTransform rect = visual.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        artwork = visual.GetComponent<GridCellArtwork>();
        artwork.raycastTarget = false;
        if (cellLabel != null)
        {
            cellLabel.raycastTarget = false;
            cellLabel.enableAutoSizing = true;
            cellLabel.fontSizeMin = 5;
            cellLabel.fontSizeMax = 10;
            cellLabel.alignment = TextAlignmentOptions.Center;
            cellLabel.color = Color.white;
        }
        UpdateVisual();
    }

    void OnDestroy()
    {
        if (button != null) button.onClick.RemoveListener(OnCellClicked);
    }

    void OnCellClicked()
    {
        if (gridManager != null) gridManager.SelectCell(this);
    }

    // Conexoes geometricas: bloqueios continuam desenhados sobre uma rua.
    public void ConfigureRoadVisual(bool up, bool right, bool down, bool left)
    {
        north = up; east = right; south = down; west = left;
        UpdateVisual();
    }
    public void SetBaseType(CellType type) { baseCellType = cellType = type; UpdateVisual(); }
    public void SetTemporaryType(CellType type) { cellType = type; UpdateVisual(); }
    public void RestoreBaseType() { cellType = baseCellType; UpdateVisual(); }
    public void SetType(CellType type) { SetTemporaryType(type); }
    public bool IsCongested() { return baseCellType == CellType.Congested; }
    public bool IsWorkshop() { return baseCellType == CellType.Workshop; }
    public bool IsDistributionCenter() { return baseCellType == CellType.DistributionCenter; }
    public bool IsMiniCenterLocked() { return baseCellType == CellType.MiniCenterLocked; }
    public bool IsBlocked() { return baseCellType == CellType.Blocked; }
    public bool IsWalkable()
    {
        return baseCellType == CellType.Road || IsWorkshop()
            || IsDistributionCenter() || IsCongested();
    }
    public void Select() { isSelected = true; UpdateVisual(); }
    public void Deselect() { isSelected = false; UpdateVisual(); }
    // Bits: norte=1, leste=2, sul=4, oeste=8. Somente os passos reais da rota.
    public void HighlightRoute(GridCell previous, GridCell next)
    {
        routeConnections = DirectionTo(previous) | DirectionTo(next);
        isRouteHighlighted = true;
        UpdateVisual();
    }
    int DirectionTo(GridCell neighbour)
    {
        if (neighbour == null) return 0;
        if (neighbour.column == column && neighbour.row == row + 1) return 1;
        if (neighbour.row == row && neighbour.column == column + 1) return 2;
        if (neighbour.column == column && neighbour.row == row - 1) return 4;
        if (neighbour.row == row && neighbour.column == column - 1) return 8;
        return 0;
    }
    public void RemoveRouteHighlight() { isRouteHighlighted = false; routeConnections = 0; UpdateVisual(); }

    public void UpdateVisual()
    {
        if (artwork != null)
            artwork.Configure(row, column, baseCellType, cellType,
                north, east, south, west, isRouteHighlighted, isSelected, routeConnections);
        if (cellLabel == null) return;
        cellLabel.text = baseCellType == CellType.Workshop ? "OFICINA"
            : baseCellType == CellType.DistributionCenter ? "CENTRO"
            : baseCellType == CellType.MiniCenterLocked ? "BASE\nBLOQUEADA" : "";
    }
}

// Desenho vetorial de UI: uma malha por celula, sem texturas externas.
public class GridCellArtwork : MaskableGraphic
{
    private int row, column;
    private GridCell.CellType baseType, currentType;
    private bool north, east, south, west, route, selected;
    private Rect area;
    private int routeConnections;
    private static Color Hex(byte r, byte g, byte b) { return new Color32(r, g, b, 255); }
    private static readonly Color Asphalt = Hex(48, 55, 69);
    private static readonly Color Pavement = Hex(205, 214, 213);
    private static readonly Color Grass = Hex(111, 151, 91);
    private static readonly Color Lime = Hex(178, 217, 37);
    private static readonly Color Purple = Hex(50, 15, 143);

    public void Configure(int r, int c, GridCell.CellType b, GridCell.CellType current,
        bool n, bool e, bool s, bool w, bool highlighted, bool chosen, int connections)
    {
        row = r; column = c; baseType = b; currentType = current;
        north = n; east = e; south = s; west = w;
        route = highlighted; selected = chosen; routeConnections = connections;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        area = rectTransform.rect;
        if (baseType == GridCell.CellType.Empty)
        {
            Box(mesh, 0, 0, 1, 1, Pavement);
            Box(mesh, .08f, .08f, .92f, .92f, Grass);
            if ((row * 7 + column * 11) % 4 == 0)
            {
                Box(mesh, .44f, .08f, .56f, .92f, Pavement);
                Tree(mesh, .25f, .32f);
                Tree(mesh, .73f, .69f);
            }
            else
            {
                Box(mesh, .24f, .18f, .86f, .78f, Hex(69, 94, 71));
                Box(mesh, .18f, .25f, .78f, .85f, Hex(233, 230, 216));
                Color roof = (row + column) % 2 == 0 ? Hex(112, 99, 158) : Hex(81, 123, 147);
                Box(mesh, .23f, .30f, .73f, .80f, roof);
                Box(mesh, .31f, .48f, .44f, .66f, Hex(196, 222, 225));
                Box(mesh, .51f, .48f, .64f, .66f, Hex(196, 222, 225));
                Tree(mesh, .82f, .17f);
            }
        }
        else
        {
            Box(mesh, 0, 0, 1, 1, Pavement);
            Box(mesh, .10f, .10f, .90f, .90f, Asphalt);
            if (north) Box(mesh, .10f, .5f, .90f, 1, Asphalt);
            if (south) Box(mesh, .10f, 0, .90f, .5f, Asphalt);
            if (east) Box(mesh, .5f, .10f, 1, .90f, Asphalt);
            if (west) Box(mesh, 0, .10f, .5f, .90f, Asphalt);
            Color line = Hex(243, 218, 133);
            if (north) Box(mesh, .48f, .76f, .52f, .96f, line);
            if (south) Box(mesh, .48f, .04f, .52f, .24f, line);
            if (east) Box(mesh, .76f, .48f, .96f, .52f, line);
            if (west) Box(mesh, .04f, .48f, .24f, .52f, line);

            // A linha fica acima do asfalto e abaixo dos eventos e edificios.
            if (route)
            {
                DrawRoute(mesh, .095f, Hex(29, 39, 30));
                DrawRoute(mesh, .05f, Lime);
            }

            if (baseType == GridCell.CellType.Congested)
            {
                bool horizontal = east && west;
                if (!(north && south) && !horizontal) horizontal = east || west;
                Car(mesh, horizontal ? .40f : .28f, horizontal ? .28f : .40f,
                    Hex(239, 153, 48), horizontal);
                Car(mesh, horizontal ? .59f : .63f, horizontal ? .63f : .59f,
                    Hex(221, 108, 59), horizontal);
            }
            else if (baseType == GridCell.CellType.Blocked)
            {
                Box(mesh, .2f, .23f, .27f, .73f, Hex(33, 37, 45));
                Box(mesh, .73f, .23f, .80f, .73f, Hex(33, 37, 45));
                Box(mesh, .13f, .4f, .87f, .65f, Hex(240, 141, 35));
                for (int i = 0; i < 3; i++)
                    Box(mesh, .18f + i * .24f, .4f, .28f + i * .24f, .65f, Color.white);
            }
            else if (baseType == GridCell.CellType.Workshop
                || baseType == GridCell.CellType.DistributionCenter
                || baseType == GridCell.CellType.MiniCenterLocked)
            {
                Color building = baseType == GridCell.CellType.Workshop ? Hex(33, 121, 134)
                    : baseType == GridCell.CellType.DistributionCenter ? Purple : Hex(74, 77, 89);
                Box(mesh, .16f, .18f, .88f, .84f, Hex(24, 28, 37));
                Box(mesh, .12f, .23f, .84f, .87f, building);
                Box(mesh, .12f, .79f, .84f, .87f,
                    baseType == GridCell.CellType.MiniCenterLocked ? Pavement : Lime);
            }
        }
        if (currentType == GridCell.CellType.Destination)
        {
            Box(mesh, .32f, .27f, .68f, .69f, Hex(255, 109, 104));
            Box(mesh, .46f, .27f, .54f, .69f, Hex(255, 233, 192));
            Frame(mesh, .07f, .045f, Hex(255, 109, 104));
        }
        if (currentType == GridCell.CellType.Origin) Frame(mesh, .10f, .04f, Lime);
        if (selected) Frame(mesh, .09f, .035f, Color.white);
    }

    void DrawRoute(VertexHelper mesh, float halfWidth, Color paint)
    {
        float lo = .5f - halfWidth;
        float hi = .5f + halfWidth;
        Box(mesh, lo, lo, hi, hi, paint);
        if ((routeConnections & 1) != 0) Box(mesh, lo, .5f, hi, 1, paint);
        if ((routeConnections & 2) != 0) Box(mesh, .5f, lo, 1, hi, paint);
        if ((routeConnections & 4) != 0) Box(mesh, lo, 0, hi, .5f, paint);
        if ((routeConnections & 8) != 0) Box(mesh, 0, lo, .5f, hi, paint);
    }
    void Car(VertexHelper mesh, float x, float y, Color paint, bool horizontal)
    {
        if (horizontal)
        {
            Box(mesh, x - .21f, y - .12f, x + .21f, y + .12f, Hex(23, 29, 38));
            Box(mesh, x - .21f, y - .09f, x + .21f, y + .09f, paint);
            Box(mesh, x + .03f, y - .07f, x + .11f, y + .07f, Hex(180, 221, 231));
        }
        else
        {
            Box(mesh, x - .12f, y - .21f, x + .12f, y + .21f, Hex(23, 29, 38));
            Box(mesh, x - .09f, y - .21f, x + .09f, y + .21f, paint);
            Box(mesh, x - .07f, y + .03f, x + .07f, y + .11f, Hex(180, 221, 231));
        }
    }
    void Tree(VertexHelper mesh, float x, float y)
    {
        Box(mesh, x - .035f, y - .13f, x + .035f, y, Hex(108, 85, 57));
        Box(mesh, x - .12f, y - .04f, x + .12f, y + .13f, Hex(44, 104, 71));
        Box(mesh, x - .08f, y + .01f, x + .07f, y + .16f, Hex(74, 139, 78));
    }
    void Frame(VertexHelper mesh, float inset, float thickness, Color paint)
    {
        float end = 1 - inset;
        Box(mesh, inset, inset, end, inset + thickness, paint);
        Box(mesh, inset, end - thickness, end, end, paint);
        Box(mesh, inset, inset + thickness, inset + thickness, end - thickness, paint);
        Box(mesh, end - thickness, inset + thickness, end, end - thickness, paint);
    }
    void Box(VertexHelper mesh, float x0, float y0, float x1, float y1, Color paint)
    {
        int start = mesh.currentVertCount;
        mesh.AddVert(new Vector3(area.xMin + x0 * area.width, area.yMin + y0 * area.height), paint, Vector2.zero);
        mesh.AddVert(new Vector3(area.xMin + x0 * area.width, area.yMin + y1 * area.height), paint, Vector2.zero);
        mesh.AddVert(new Vector3(area.xMin + x1 * area.width, area.yMin + y1 * area.height), paint, Vector2.zero);
        mesh.AddVert(new Vector3(area.xMin + x1 * area.width, area.yMin + y0 * area.height), paint, Vector2.zero);
        mesh.AddTriangle(start, start + 1, start + 2);
        mesh.AddTriangle(start + 2, start + 3, start);
    }
}
