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
        Empty = 0, Road = 1, Origin = 2, Destination = 3, Workshop = 4,
        DistributionCenter = 5, Congested = 7, Blocked = 8, FuelStation = 9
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
    public bool IsFuelStation() { return baseCellType == CellType.FuelStation; }
    public bool IsWorkshop() { return baseCellType == CellType.Workshop; }
    public bool IsDistributionCenter() { return baseCellType == CellType.DistributionCenter; }
    public bool IsBlocked() { return baseCellType == CellType.Blocked; }
    public bool IsWalkable()
    {
        return baseCellType == CellType.Road || IsWorkshop() || IsFuelStation()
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
        if (IsWorkshop() || IsFuelStation())
        {
            RectTransform labelRect = cellLabel.rectTransform;
            labelRect.anchorMin = new Vector2(.08f, .81f);
            labelRect.anchorMax = new Vector2(.92f, .98f);
            labelRect.offsetMin = labelRect.offsetMax = Vector2.zero;
            cellLabel.fontSizeMax = 9f;
        }
        cellLabel.text = IsFuelStation() ? "POSTO"
            : baseCellType == CellType.Workshop ? "OFICINA"
            : baseCellType == CellType.DistributionCenter ? "CENTRO" : "";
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
        if (baseType == GridCell.CellType.Workshop || baseType == GridCell.CellType.FuelStation)
        {
            if (baseType == GridCell.CellType.Workshop) DrawWorkshopLot(mesh);
            else DrawFuelStationLot(mesh);
            OrientEntranceToRoad(mesh);
            // As conexoes ja estao em coordenadas do mapa: nao girar a rota novamente.
            if (route)
            {
                DrawRoute(mesh, .06f, Hex(29, 39, 30));
                DrawRoute(mesh, .025f, Lime);
            }
            // Placa legivel no topo, independente da orientacao da entrada.
            Box(mesh, .06f, .80f, .94f, .99f,
                baseType == GridCell.CellType.Workshop ? Hex(28, 93, 107) : Hex(30, 85, 140));
        }
        else if (baseType == GridCell.CellType.Empty)
        {
            DrawNeighborhood(mesh);
            OrientEntranceToRoad(mesh);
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
                DrawCongestion(mesh);
            }
            else if (baseType == GridCell.CellType.Blocked)
            {
                DrawRoadworks(mesh);
            }
            else if (baseType == GridCell.CellType.DistributionCenter)
            {
                Box(mesh, .16f, .18f, .88f, .84f, Hex(24, 28, 37));
                Box(mesh, .12f, .23f, .84f, .87f, Purple);
                Box(mesh, .12f, .79f, .84f, .87f, Lime);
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

    void DrawWorkshopLot(VertexHelper mesh)
    {
        Box(mesh, 0, 0, 1, 1, Pavement);
        Box(mesh, .04f, .04f, .96f, .96f, Hex(136, 154, 124));
        Box(mesh, .20f, 0, .80f, .55f, Hex(163, 173, 173));
        // Galpao e portao largos para leitura nas fases maiores.
        Box(mesh, .12f, .49f, .88f, .90f, Hex(65, 89, 105));
        Box(mesh, .15f, .69f, .85f, .90f, Hex(102, 139, 150));
        Box(mesh, .23f, .49f, .77f, .69f, Hex(33, 45, 53));
        for (int i = 0; i < 3; i++)
            Box(mesh, .26f, .52f + i * .05f, .74f, .54f + i * .05f, Hex(181, 195, 197));
        Box(mesh, .20f, .46f, .80f, .50f, Hex(240, 192, 81));
        Disk(mesh, .11f, .35f, .06f, .06f, Hex(34, 42, 49));
        Disk(mesh, .11f, .35f, .026f, .026f, Hex(185, 194, 191));
        Disk(mesh, .88f, .35f, .06f, .06f, Hex(34, 42, 49));
        Disk(mesh, .88f, .35f, .026f, .026f, Hex(185, 194, 191));
    }

    void DrawFuelStationLot(VertexHelper mesh)
    {
        Box(mesh, 0, 0, 1, 1, Pavement);
        Box(mesh, .05f, .05f, .95f, .95f, Hex(159, 176, 169));
        Box(mesh, .18f, 0, .82f, .66f, Hex(111, 127, 133));
        // Cobertura azul; bomba vermelha e carregador verde nas laterais.
        Box(mesh, .09f, .62f, .91f, .86f, Hex(38, 104, 167));
        Box(mesh, .09f, .62f, .91f, .68f, Hex(239, 239, 224));
        Box(mesh, .20f, .28f, .36f, .56f, Hex(222, 88, 64));
        Box(mesh, .64f, .28f, .80f, .56f, Hex(91, 165, 111));
        Box(mesh, .22f, .43f, .34f, .53f, Hex(29, 44, 55));
        Box(mesh, .66f, .43f, .78f, .53f, Hex(29, 44, 55));
        Box(mesh, .35f, .30f, .39f, .48f, Hex(31, 43, 50));
        Box(mesh, .61f, .30f, .65f, .48f, Hex(31, 43, 50));
        Box(mesh, .16f, .06f, .19f, .21f, Hex(238, 213, 144));
        Box(mesh, .81f, .06f, .84f, .21f, Hex(238, 213, 144));
    }

    // Hash local: a decoracao fica estavel e nao consome o Random do jogo.
    uint DetailSeed(int salt)
    {
        unchecked
        {
            uint h = (uint)(row * 73856093) ^ (uint)(column * 19349663) ^ (uint)salt;
            h ^= h >> 16; h *= 0x7feb352du;
            h ^= h >> 15; h *= 0x846ca68bu;
            return h ^ (h >> 16);
        }
    }

    void DrawNeighborhood(VertexHelper mesh)
    {
        uint seed = DetailSeed(417);
        int kind = (int)(seed % 10u);
        Color lawn = (seed & 16u) == 0 ? Hex(130, 159, 106) : Hex(119, 151, 101);
        Box(mesh, 0, 0, 1, 1, Pavement);
        Box(mesh, .045f, .045f, .955f, .955f, lawn);
        // Cantos e lotes internos sem rua vizinha viram areas verdes.
        if (!(north || east || south || west)) DrawGarden(mesh);
        else if (kind <= 2) DrawHouse(mesh, seed);
        else if (kind == 3) DrawApartments(mesh, seed);
        else if (kind == 4) DrawShop(mesh, seed);
        else if (kind == 5) DrawPlaza(mesh);
        else if (kind == 6) DrawGarden(mesh);
        else if (kind == 7) DrawCourt(mesh);
        else if (kind == 8) DrawOffices(mesh);
        else DrawTwinHouses(mesh, seed);
    }

    Color RoofColor(uint seed)
    {
        switch ((seed >> 8) % 5u)
        {
            case 0: return Hex(171, 105, 76);
            case 1: return Hex(102, 130, 140);
            case 2: return Hex(156, 133, 92);
            case 3: return Hex(130, 123, 143);
            default: return Hex(115, 133, 118);
        }
    }

    void Building(VertexHelper mesh, float x, float y, float w, float h, Color roof)
    {
        Box(mesh, x + .045f, y - .055f, x + w + .045f, y + h - .055f, Hex(85, 105, 83));
        Box(mesh, x, y, x + w, y + h, Hex(233, 224, 204));
        Box(mesh, x + .035f, y + .035f, x + w - .035f, y + h - .035f, roof);
    }

    void DrawHouse(VertexHelper mesh, uint seed)
    {
        float x = (seed & 32u) == 0 ? .16f : .29f;
        Color roof = RoofColor(seed);
        Box(mesh, x + .19f, .045f, x + .31f, .31f, Hex(209, 201, 177));
        Building(mesh, x, .29f, .52f, .51f, roof);
        // Dois planos do telhado e cumeeira, em vez de janelas no teto.
        Box(mesh, x + .04f, .545f, x + .48f, .76f, Color.Lerp(roof, Color.white, .16f));
        Box(mesh, x + .025f, .535f, x + .495f, .56f, Color.Lerp(roof, Color.black, .20f));
        Box(mesh, x + .36f, .63f, x + .42f, .73f, Hex(107, 91, 78));
        Box(mesh, x + .20f, .265f, x + .31f, .31f, Hex(115, 93, 73));
        Tree(mesh, x < .2f ? .83f : .15f, .72f);
        Box(mesh, .16f, .12f, .28f, .17f, Hex(76, 126, 79));
        Box(mesh, .18f, .15f, .22f, .19f, Hex(227, 197, 133));
    }

    void DrawApartments(VertexHelper mesh, uint seed)
    {
        Box(mesh, .42f, .045f, .55f, .24f, Hex(209, 201, 177));
        Building(mesh, .16f, .20f, .65f, .62f, Hex(150, 157, 158));
        Box(mesh, .21f, .26f, .76f, .75f, Hex(186, 190, 183));
        for (int i = 0; i < 3; i++)
        {
            float x = .24f + i * .17f;
            Box(mesh, x, .64f, x + .10f, .70f, Hex(111, 141, 154));
            Box(mesh, x, .29f, x + .10f, .35f, Hex(111, 141, 154));
        }
        Box(mesh, .30f, .43f, .48f, .55f, Hex(132, 145, 145));
        Box(mesh, .32f, .48f, .46f, .53f, Hex(217, 218, 199));
        Box(mesh, .52f, .43f, .68f, .55f, Hex(110, 129, 137));
        Tree(mesh, .83f, .15f);
    }

    void DrawShop(VertexHelper mesh, uint seed)
    {
        Box(mesh, .10f, 0, .90f, .43f, Hex(219, 210, 186));
        Building(mesh, .14f, .39f, .69f, .43f, Hex(169, 155, 126));
        Color awning = (seed & 64u) == 0 ? Hex(139, 161, 136) : Hex(181, 135, 104);
        for (int i = 0; i < 6; i++)
            Box(mesh, .15f + i * .11f, .33f, .26f + i * .11f, .47f,
                i % 2 == 0 ? awning : Hex(239, 228, 201));
        Box(mesh, .28f, .58f, .65f, .69f, Hex(203, 201, 177));
        Disk(mesh, .29f, .20f, .08f, .07f, Hex(157, 128, 93));
        Disk(mesh, .64f, .20f, .08f, .07f, Hex(157, 128, 93));
        Tree(mesh, .87f, .69f);
    }

    void DrawPlaza(VertexHelper mesh)
    {
        Box(mesh, .42f, 0, .58f, .20f, Hex(209, 201, 177));
        Box(mesh, .10f, .10f, .90f, .90f, Hex(209, 201, 177));
        Disk(mesh, .50f, .51f, .25f, .25f, Hex(153, 168, 158));
        Disk(mesh, .50f, .51f, .19f, .19f, Hex(119, 166, 179));
        Disk(mesh, .47f, .54f, .09f, .09f, Hex(172, 205, 208));
        Box(mesh, .36f, .15f, .64f, .20f, Hex(139, 104, 72));
        Box(mesh, .36f, .81f, .64f, .86f, Hex(139, 104, 72));
        Tree(mesh, .19f, .71f);
        Tree(mesh, .81f, .21f);
    }

    void DrawGarden(VertexHelper mesh)
    {
        Box(mesh, .43f, .045f, .56f, .955f, Hex(205, 193, 163));
        Box(mesh, .045f, .44f, .955f, .55f, Hex(205, 193, 163));
        Tree(mesh, .22f, .72f);
        Tree(mesh, .76f, .71f);
        Tree(mesh, .22f, .19f);
        for (int i = 0; i < 3; i++)
        {
            float y = .13f + .085f * i;
            Box(mesh, .65f, y, .87f, y + .05f, Hex(95, 129, 75));
            Box(mesh, .69f, y + .015f, .73f, y + .045f, Hex(219, 180, 119));
            Box(mesh, .80f, y + .015f, .84f, y + .045f, Hex(186, 133, 132));
        }
    }

    void DrawCourt(VertexHelper mesh)
    {
        Box(mesh, .43f, 0, .57f, .15f, Pavement);
        Box(mesh, .12f, .10f, .88f, .89f, Hex(94, 119, 112));
        Box(mesh, .17f, .15f, .83f, .84f, Hex(166, 131, 103));
        Color marking = Hex(228, 221, 192);
        Box(mesh, .20f, .18f, .22f, .81f, marking);
        Box(mesh, .78f, .18f, .80f, .81f, marking);
        Box(mesh, .20f, .18f, .80f, .20f, marking);
        Box(mesh, .20f, .79f, .80f, .81f, marking);
        Box(mesh, .20f, .49f, .80f, .51f, marking);
        Box(mesh, .20f, .32f, .80f, .34f, marking);
        Box(mesh, .20f, .66f, .80f, .68f, marking);
        Box(mesh, .49f, .33f, .51f, .67f, marking);
        Box(mesh, .14f, .495f, .86f, .52f, Hex(78, 93, 92));
    }

    void DrawOffices(VertexHelper mesh)
    {
        Box(mesh, .30f, 0, .46f, .24f, Hex(199, 198, 182));
        Box(mesh, .09f, .10f, .90f, .90f, Hex(199, 198, 182));
        Building(mesh, .16f, .24f, .45f, .61f, Hex(132, 151, 158));
        Building(mesh, .57f, .24f, .22f, .39f, Hex(160, 172, 169));
        for (int i = 0; i < 3; i++)
        {
            float y = .35f + .13f * i;
            Box(mesh, .24f, y, .51f, y + .09f, Hex(80, 114, 135));
            Box(mesh, .365f, y, .38f, y + .09f, Hex(171, 197, 201));
        }
        Tree(mesh, .80f, .73f);
    }

    void DrawTwinHouses(VertexHelper mesh, uint seed)
    {
        Color roof = RoofColor(seed);
        Box(mesh, .08f, .14f, .91f, .25f, Hex(209, 201, 177));
        Box(mesh, .22f, 0, .33f, .35f, Hex(209, 201, 177));
        Box(mesh, .63f, 0, .74f, .35f, Hex(209, 201, 177));
        Building(mesh, .12f, .32f, .32f, .43f, roof);
        Building(mesh, .53f, .32f, .32f, .43f, Color.Lerp(roof, Color.white, .13f));
        Box(mesh, .26f, .34f, .285f, .73f, Hex(116, 100, 84));
        Box(mesh, .67f, .34f, .695f, .73f, Hex(116, 100, 84));
        Tree(mesh, .46f, .77f);
    }

    void Disk(VertexHelper mesh, float x, float y, float rx, float ry, Color paint)
    {
        const int segments = 12;
        int start = mesh.currentVertCount;
        mesh.AddVert(new Vector3(area.xMin + x * area.width,
            area.yMin + y * area.height), paint, Vector2.zero);
        for (int i = 0; i < segments; i++)
        {
            float angle = -i * Mathf.PI * 2f / segments;
            mesh.AddVert(new Vector3(area.xMin + (x + Mathf.Cos(angle) * rx) * area.width,
                area.yMin + (y + Mathf.Sin(angle) * ry) * area.height), paint, Vector2.zero);
        }
        for (int i = 0; i < segments; i++)
            mesh.AddTriangle(start, start + 1 + i, start + 1 + (i + 1) % segments);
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
    void OrientEntranceToRoad(VertexHelper mesh)
    {
        // Todas as entradas sao desenhadas para baixo inicialmente.
        int count = (south ? 1 : 0) + (east ? 1 : 0) + (north ? 1 : 0) + (west ? 1 : 0);
        if (count == 0) return;
        int choice = (int)(DetailSeed(731) % (uint)count);
        int turns = 0;
        if (south && choice-- == 0) turns = 0;
        else if (east && choice-- == 0) turns = 1;
        else if (north && choice-- == 0) turns = 2;
        else turns = 3;
        RotateArtwork(mesh, 0, turns);
    }

    void RotateArtwork(VertexHelper mesh, int firstVertex, int quarterTurns)
    {
        if (quarterTurns == 0 || area.width <= 0 || area.height <= 0) return;
        UIVertex vertex = UIVertex.simpleVert;
        for (int i = firstVertex; i < mesh.currentVertCount; i++)
        {
            mesh.PopulateUIVertex(ref vertex, i);
            float x = (vertex.position.x - area.xMin) / area.width;
            float y = (vertex.position.y - area.yMin) / area.height;
            for (int t = 0; t < quarterTurns; t++)
            {
                float oldX = x;
                x = 1f - y;
                y = oldX;
            }
            vertex.position = new Vector3(area.xMin + x * area.width,
                area.yMin + y * area.height, vertex.position.z);
            mesh.SetUIVertex(vertex, i);
        }
    }

    bool HorizontalStreet()
    {
        if (east && west) return true;
        if (north && south) return false;
        return east || west;
    }

    void DrawCongestion(VertexHelper mesh)
    {
        int first = mesh.currentVertCount;
        // Duas filas curtas. O centro fica livre para a linha da rota.
        Box(mesh, .17f, .06f, .40f, .94f, Hex(66, 65, 61));
        Box(mesh, .60f, .06f, .83f, .94f, Hex(66, 65, 61));
        TrafficCar(mesh, .29f, .27f, Hex(207, 178, 111), false);
        TrafficCar(mesh, .29f, .72f, Hex(157, 182, 193), false);
        TrafficCar(mesh, .71f, .28f, Hex(190, 113, 100), true);
        TrafficCar(mesh, .71f, .73f, Hex(213, 216, 204), true);
        if (HorizontalStreet()) RotateArtwork(mesh, first, 1);
    }

    void TrafficCar(VertexHelper mesh, float x, float y, Color paint, bool reverse)
    {
        int first = mesh.currentVertCount;
        Box(mesh, x - .085f, y - .17f, x + .105f, y + .16f, Hex(27, 32, 39));
        // Rodas, carroceria, vidros, teto e lanternas.
        Box(mesh, x - .10f, y - .115f, x + .10f, y - .075f, Hex(23, 28, 33));
        Box(mesh, x - .10f, y + .075f, x + .10f, y + .115f, Hex(23, 28, 33));
        Box(mesh, x - .075f, y - .16f, x + .075f, y + .16f, paint);
        Box(mesh, x - .056f, y + .04f, x + .056f, y + .095f, Hex(61, 88, 104));
        Box(mesh, x - .053f, y - .092f, x + .053f, y - .055f, Hex(69, 94, 105));
        Box(mesh, x - .049f, y - .04f, x + .049f, y + .025f, Color.Lerp(paint, Color.white, .18f));
        Box(mesh, x - .06f, y + .13f, x - .025f, y + .16f, Hex(247, 230, 168));
        Box(mesh, x + .025f, y + .13f, x + .06f, y + .16f, Hex(247, 230, 168));
        Box(mesh, x - .062f, y - .16f, x - .027f, y - .14f, Hex(174, 61, 55));
        Box(mesh, x + .027f, y - .16f, x + .062f, y - .14f, Hex(174, 61, 55));
        if (!reverse) return;
        UIVertex vertex = UIVertex.simpleVert;
        float cx = area.xMin + x * area.width;
        float cy = area.yMin + y * area.height;
        for (int i = first; i < mesh.currentVertCount; i++)
        {
            mesh.PopulateUIVertex(ref vertex, i);
            vertex.position = new Vector3(2f * cx - vertex.position.x,
                2f * cy - vertex.position.y, vertex.position.z);
            mesh.SetUIVertex(vertex, i);
        }
    }

    void DrawRoadworks(VertexHelper mesh)
    {
        int first = mesh.currentVertCount;
        // Area de obra e barreiras atravessadas sobre as duas faixas.
        Box(mesh, .17f, .27f, .83f, .73f, Hex(91, 78, 64));
        Box(mesh, .30f, .38f, .68f, .63f, Hex(52, 48, 43));
        Box(mesh, .34f, .43f, .59f, .58f, Hex(69, 59, 47));
        Disk(mesh, .75f, .50f, .065f, .055f, Hex(153, 128, 91));
        Disk(mesh, .24f, .51f, .045f, .04f, Hex(176, 148, 105));
        Barricade(mesh, .25f);
        Barricade(mesh, .75f);
        Cone(mesh, .18f, .11f);
        Cone(mesh, .82f, .11f);
        Cone(mesh, .18f, .89f);
        Cone(mesh, .82f, .89f);
        if (HorizontalStreet()) RotateArtwork(mesh, first, 1);
    }

    void Barricade(VertexHelper mesh, float y)
    {
        Box(mesh, .20f, y - .09f, .26f, y + .09f, Hex(32, 35, 38));
        Box(mesh, .74f, y - .09f, .80f, y + .09f, Hex(32, 35, 38));
        Box(mesh, .13f, y - .04f, .87f, y + .04f, Hex(235, 157, 53));
        for (int i = 0; i < 6; i++)
            Box(mesh, .15f + i * .12f, y - .04f, .20f + i * .12f, y + .04f, Hex(57, 55, 49));
    }

    void Cone(VertexHelper mesh, float x, float y)
    {
        Box(mesh, x - .057f, y - .05f, x + .057f, y + .05f, Hex(39, 41, 42));
        Disk(mesh, x, y, .043f, .043f, Hex(234, 139, 48));
        Disk(mesh, x, y, .027f, .027f, Hex(243, 223, 182));
        Disk(mesh, x, y, .015f, .015f, Hex(234, 139, 48));
    }
    void Tree(VertexHelper mesh, float x, float y)
    {
        Disk(mesh, x + .025f, y - .015f, .115f, .12f, Hex(85, 114, 76));
        Box(mesh, x - .025f, y - .09f, x + .025f, y + .015f, Hex(117, 94, 66));
        Disk(mesh, x, y + .05f, .105f, .12f, Hex(65, 119, 77));
        Disk(mesh, x - .025f, y + .085f, .073f, .076f, Hex(96, 144, 83));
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
