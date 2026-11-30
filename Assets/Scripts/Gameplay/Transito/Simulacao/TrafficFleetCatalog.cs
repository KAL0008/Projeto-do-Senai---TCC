using UnityEngine;

// Mesma ordem do atlas: quatro colunas por três linhas, de cima para baixo.
// Dimensões em células, com largura limitada pela faixa.
public static class TrafficFleetCatalog
{
    public const int Count = 12;
    public const int MotorcycleModel = 10;
    static readonly int[] weights = { 18, 15, 9, 10, 5, 9, 9, 4, 4, 4, 6, 7 };
    static readonly string[] names = {
        "HatchVermelho", "SedaBranco", "PeruaAzul", "SUVVerde",
        "Taxi", "PicapePrata", "VanComercial", "MicroOnibus",
        "CaminhaoBau", "UtilitarioServico", "Moto", "HatchVinho"
    };
    static readonly Vector2[] sizes = {
        new Vector2(.22f,.38f), new Vector2(.23f,.42f),
        new Vector2(.23f,.43f), new Vector2(.24f,.42f),
        new Vector2(.23f,.42f), new Vector2(.24f,.44f),
        new Vector2(.24f,.47f), new Vector2(.26f,.58f),
        new Vector2(.26f,.54f), new Vector2(.23f,.43f),
        new Vector2(.12f,.30f), new Vector2(.22f,.38f)
    };

    // Match the painted lenses on each atlas entry, in fleet order.
    static readonly VehicleMotionEffects.BrakeMount[] brakeMounts =
    {
        new(.19f, .15f, .12f, .027f, -32f), // Hatch vermelho
        new(.20f, .12f, .14f, .027f, -22f), // Sedã
        new(.19f, .12f, .14f, .027f, -25f), // Perua
        new(.17f, .16f, .11f, .028f, -20f), // SUV
        new(.19f, .16f, .14f, .025f, -20f), // Táxi
        new(.15f, .13f, .11f, .032f, -55f), // Picape
        new(.14f, .16f, .09f, .040f, -68f), // Van
        new(.17f, .12f, .08f, .025f, -65f), // Micro-ônibus
        new(.22f, .05f, .12f, .024f),       // Caminhão baú
        new(.15f, .11f, .11f, .026f),       // Utilitário
        new(.49f, .23f, .17f, .026f),       // Moto
        new(.18f, .15f, .12f, .026f, -28f), // Hatch vinho
    };

    public static VehicleMotionEffects.BrakeMount BrakeMount(int model) => brakeMounts[model];

    public static string SpriteName(int model) => "Transito_" + model.ToString("00") + "_" + names[model];
    public static Vector2 Size(int model) => sizes[Mathf.Clamp(model,0,Count-1)];
    public static float HalfLength(int model) => Size(model).y * .5f;

    public static int SelectModel(double sample)
    {
        double value = System.Math.Max(0,System.Math.Min(.999999999,sample)) * 100;
        int accumulated = 0;
        for(int i=0;i<Count;i++) { accumulated += weights[i]; if(value<accumulated)return i; }
        return Count-1;
    }
}
