using UnityEngine;
using UnityEngine.UI;

// Veiculos vetoriais vistos de cima, com a frente apontando para +Y.
public class VehicleArtwork : MaskableGraphic
{
    private VehicleManager.VehicleType vehicleType;
    private Rect area;
    private static readonly Color Ink = new Color32(26, 29, 44, 255);
    private static readonly Color Cream = new Color32(254, 249, 240, 255);
    private static readonly Color Glass = new Color32(127, 203, 219, 255);

    public void SetVehicle(VehicleManager.VehicleType type)
    {
        vehicleType = type;
        raycastTarget = false;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        area = rectTransform.rect;
        if (vehicleType == VehicleManager.VehicleType.Bicycle) DrawBicycle(mesh);
        else DrawVan(mesh, vehicleType == VehicleManager.VehicleType.ElectricVan);
    }

    void DrawBicycle(VertexHelper mesh)
    {
        Color frame = new Color32(190, 48, 45, 255);
        Color clothing = new Color32(45, 68, 98, 255);
        Color backpack = new Color32(139, 99, 64, 255);
        Color metal = new Color32(177, 185, 194, 255);
        Color helmet = new Color32(218, 222, 226, 255);
        // Pneus, aro, quadro e guidao.
        Box(mesh, .46f, .06f, .54f, .29f, Ink);
        Box(mesh, .46f, .72f, .54f, .95f, Ink);
        Box(mesh, .488f, .08f, .512f, .27f, metal);
        Box(mesh, .488f, .75f, .512f, .93f, metal);
        Box(mesh, .47f, .22f, .53f, .80f, frame);
        Box(mesh, .27f, .73f, .73f, .78f, Ink);
        Box(mesh, .27f, .73f, .36f, .78f, metal);
        Box(mesh, .64f, .73f, .73f, .78f, metal);
        // Entregador e mochila, para uma silhueta legivel no mapa.
        Box(mesh, .33f, .43f, .43f, .59f, Ink);
        Box(mesh, .57f, .43f, .67f, .59f, Ink);
        Box(mesh, .34f, .59f, .41f, .75f, clothing);
        Box(mesh, .59f, .59f, .66f, .75f, clothing);
        Box(mesh, .37f, .40f, .63f, .68f, Ink);
        Box(mesh, .40f, .43f, .60f, .66f, clothing);
        Box(mesh, .36f, .31f, .64f, .48f, Ink);
        Box(mesh, .39f, .34f, .61f, .47f, backpack);
        Box(mesh, .48f, .35f, .52f, .46f, Ink);
        Disc(mesh, .50f, .69f, .12f, Ink);
        Disc(mesh, .50f, .70f, .095f, helmet);
        Box(mesh, .48f, .63f, .52f, .78f, Ink);
    }

    void DrawVan(VertexHelper mesh, bool electric)
    {
        Color paint = electric ? new Color32(110, 183, 213, 255)
            : new Color32(233, 235, 232, 255);
        Color roof = electric ? new Color32(175, 218, 233, 255)
            : new Color32(249, 248, 243, 255);
        Color trim = new Color32(100, 114, 124, 255);
        Color seam = electric ? new Color32(67, 132, 158, 255)
            : new Color32(168, 176, 178, 255);
        Color headlight = new Color32(255, 240, 174, 255);
        Color brakeLight = new Color32(224, 67, 53, 255);
        Color badge = new Color32(31, 105, 74, 255);

        // Pneus e retrovisores. O topo do desenho e a frente.
        Box(mesh, .21f, .20f, .30f, .37f, Ink);
        Box(mesh, .70f, .20f, .79f, .37f, Ink);
        Box(mesh, .21f, .65f, .30f, .81f, Ink);
        Box(mesh, .70f, .65f, .79f, .81f, Ink);
        Box(mesh, .16f, .68f, .29f, .74f, Ink);
        Box(mesh, .71f, .68f, .84f, .74f, Ink);
        Box(mesh, .17f, .70f, .25f, .74f, trim);
        Box(mesh, .75f, .70f, .83f, .74f, trim);

        // Carroceria com cantos dianteiros recuados.
        Box(mesh, .25f, .10f, .75f, .87f, Ink);
        Box(mesh, .29f, .87f, .71f, .91f, Ink);
        Box(mesh, .28f, .14f, .72f, .86f, paint);
        Box(mesh, .32f, .86f, .68f, .88f, paint);
        Box(mesh, .28f, .19f, .31f, .64f, seam);
        Box(mesh, .69f, .19f, .72f, .64f, seam);

        // Teto de carga, nervuras e separacao da cabine.
        Box(mesh, .33f, .24f, .67f, .64f, roof);
        Box(mesh, .36f, .28f, .375f, .59f, seam);
        Box(mesh, .625f, .28f, .64f, .59f, seam);
        Box(mesh, .33f, .63f, .67f, .65f, seam);

        // Para-brisa e janelas laterais.
        Box(mesh, .32f, .67f, .68f, .80f, Ink);
        Box(mesh, .35f, .69f, .65f, .78f, Glass);
        Box(mesh, .36f, .755f, .62f, .775f, roof);
        Box(mesh, .28f, .66f, .305f, .78f, Glass);
        Box(mesh, .695f, .66f, .72f, .78f, Glass);
        Box(mesh, .34f, .81f, .66f, .83f, seam);

        // Portas traseiras e macanetas.
        Box(mesh, .32f, .17f, .68f, .19f, seam);
        Box(mesh, .49f, .14f, .51f, .23f, seam);
        Box(mesh, .43f, .19f, .47f, .21f, trim);
        Box(mesh, .53f, .19f, .57f, .21f, trim);
        Box(mesh, .28f, .60f, .32f, .62f, trim);
        Box(mesh, .68f, .60f, .72f, .62f, trim);

        // Para-choques, placa, farois e lanternas.
        Box(mesh, .30f, .10f, .70f, .135f, trim);
        Box(mesh, .35f, .875f, .65f, .91f, trim);
        Box(mesh, .44f, .105f, .56f, .13f, Cream);
        Box(mesh, .30f, .85f, .39f, .885f, headlight);
        Box(mesh, .61f, .85f, .70f, .885f, headlight);
        Box(mesh, .29f, .135f, .36f, .18f, brakeLight);
        Box(mesh, .64f, .135f, .71f, .18f, brakeLight);
        if (electric)
        {
            // Simbolo eletrico legivel mesmo sem distinguir a cor da carroceria.
            Triangle(mesh, new Vector2(.54f,.58f), new Vector2(.39f,.42f), new Vector2(.56f,.42f), badge);
            Triangle(mesh, new Vector2(.44f,.47f), new Vector2(.61f,.47f), new Vector2(.46f,.30f), badge);
        }
        else
        {
            // Emblema de encomenda no teto da van comum.
            Box(mesh, .40f, .35f, .60f, .53f, new Color32(160, 115, 70, 255));
            Box(mesh, .48f, .35f, .52f, .53f, new Color32(229, 198, 150, 255));
            Box(mesh, .40f, .44f, .60f, .46f, new Color32(229, 198, 150, 255));
        }
    }

    Vector3 Point(float x, float y)
    {
        return new Vector3(area.xMin + x * area.width, area.yMin + y * area.height, 0);
    }
    void Box(VertexHelper mesh, float x0, float y0, float x1, float y1, Color paint)
    {
        int i = mesh.currentVertCount;
        mesh.AddVert(Point(x0,y0),paint,Vector2.zero);
        mesh.AddVert(Point(x0,y1),paint,Vector2.zero);
        mesh.AddVert(Point(x1,y1),paint,Vector2.zero);
        mesh.AddVert(Point(x1,y0),paint,Vector2.zero);
        mesh.AddTriangle(i,i+1,i+2);
        mesh.AddTriangle(i+2,i+3,i);
    }
    void Triangle(VertexHelper mesh, Vector2 a, Vector2 b, Vector2 c, Color paint)
    {
        int i = mesh.currentVertCount;
        mesh.AddVert(Point(a.x,a.y),paint,Vector2.zero);
        mesh.AddVert(Point(b.x,b.y),paint,Vector2.zero);
        mesh.AddVert(Point(c.x,c.y),paint,Vector2.zero);
        mesh.AddTriangle(i,i+1,i+2);
    }
    void Disc(VertexHelper mesh, float x, float y, float radius, Color paint)
    {
        const int segments = 16;
        for (int i = 0; i < segments; i++)
        {
            float a = -i * Mathf.PI * 2f / segments;
            float b = -(i + 1) * Mathf.PI * 2f / segments;
            Triangle(mesh, new Vector2(x,y),
                new Vector2(x + Mathf.Cos(a)*radius,y + Mathf.Sin(a)*radius),
                new Vector2(x + Mathf.Cos(b)*radius,y + Mathf.Sin(b)*radius),paint);
        }
    }
}
