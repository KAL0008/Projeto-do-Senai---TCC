using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(RectTransform))]
public class MapRainUI : MaskableGraphic
{
    [Header("Clima")]
    public WeatherManager weatherManager;

    [Header("Gotas")]
    [Range(10, 250)] public int dropCount = 90;
    [Min(1f)] public float fallSpeed = 420f;
    [Min(1f)] public float dropLength = 15f;
    [Min(0.1f)] public float dropWidth = 1.2f;
    public Color dropColor = new Color(0.65f, 0.82f, 0.95f, 0.32f);

    [Header("Ceu nublado")]
    public Color cloudColor = new Color(0.12f, 0.19f, 0.28f, 0.13f);
    [Min(0.01f)] public float fadeDuration = 0.6f;

    private float intensity;
    private float animationTime;
    private Vector3[] seeds;

    protected override void Awake()
    {
        base.Awake();
        raycastTarget = false;
        if (weatherManager == null)
            weatherManager = FindFirstObjectByType<WeatherManager>();
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        raycastTarget = false;
        SetVerticesDirty();
    }

    void Update()
    {
        float target = weatherManager != null && weatherManager.IsRaining() ? 1f : 0f;
        float previous = intensity;
        intensity = Mathf.MoveTowards(intensity, target,
            Time.deltaTime / Mathf.Max(0.01f, fadeDuration));

        if (intensity > 0f)
        {
            animationTime += Time.deltaTime;
            SetVerticesDirty();
        }
        else if (previous > 0f)
        {
            SetVerticesDirty();
        }
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        if (intensity <= 0f) return;

        Rect area = rectTransform.rect;
        if (area.width <= 0f || area.height <= 0f) return;

        Color shade = cloudColor;
        shade.a *= intensity;
        AddQuad(vh, new Vector2(area.xMin, area.yMin),
            new Vector2(area.xMin, area.yMax),
            new Vector2(area.xMax, area.yMax),
            new Vector2(area.xMax, area.yMin), shade);

        int count = Mathf.Clamp(dropCount, 10, 250);
        EnsureSeeds(count);
        float halfWidth = Mathf.Min(Mathf.Max(0.1f, dropWidth) * 0.5f,
            Mathf.Min(area.width, area.height) * 0.25f);
        Rect inner = Rect.MinMaxRect(area.xMin + halfWidth, area.yMin + halfWidth,
            area.xMax - halfWidth, area.yMax - halfWidth);

        for (int i = 0; i < count; i++)
        {
            Vector3 seed = seeds[i];
            float speed = Mathf.Max(1f, fallSpeed) * seed.z;
            float x = Mathf.Repeat(seed.x - animationTime * speed * 0.35f / area.width, 1f);
            float y = Mathf.Repeat(seed.y - animationTime * speed / area.height, 1f);
            Vector2 start = new Vector2(area.xMin + x * area.width, area.yMin + y * area.height);
            Vector2 direction = new Vector2(-0.35f, -1f).normalized;
            Vector2 end = start + direction * Mathf.Max(1f, dropLength) * seed.z;
            if (!ClipSegment(ref start, ref end, inner)) continue;

            Vector2 side = new Vector2(-direction.y, direction.x) * halfWidth;
            Color tint = dropColor;
            tint.a *= intensity;
            AddQuad(vh, start - side, start + side, end + side, end - side, tint);
        }
    }

    void EnsureSeeds(int count)
    {
        if (seeds != null && seeds.Length == count) return;
        seeds = new Vector3[count];
        // Nao altera o sorteio de clima, pedidos ou eventos do jogo.
        var random = new System.Random(1741);
        for (int i = 0; i < count; i++)
        {
            seeds[i] = new Vector3((float)random.NextDouble(),
                (float)random.NextDouble(), 0.75f + (float)random.NextDouble() * 0.5f);
        }
    }

    static bool ClipSegment(ref Vector2 start, ref Vector2 end, Rect area)
    {
        Vector2 delta = end - start;
        float enter = 0f;
        float leave = 1f;
        if (!ClipAxis(start.x, delta.x, area.xMin, area.xMax, ref enter, ref leave) ||
            !ClipAxis(start.y, delta.y, area.yMin, area.yMax, ref enter, ref leave))
            return false;
        end = start + delta * leave;
        start += delta * enter;
        return leave > enter;
    }

    static bool ClipAxis(float origin, float delta, float min, float max,
        ref float enter, ref float leave)
    {
        if (Mathf.Abs(delta) < 0.00001f) return origin >= min && origin <= max;
        float a = (min - origin) / delta;
        float b = (max - origin) / delta;
        enter = Mathf.Max(enter, Mathf.Min(a, b));
        leave = Mathf.Min(leave, Mathf.Max(a, b));
        return enter <= leave;
    }

    static void AddQuad(VertexHelper vh, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color tint)
    {
        int index = vh.currentVertCount;
        vh.AddVert(a, tint, Vector2.zero);
        vh.AddVert(b, tint, Vector2.zero);
        vh.AddVert(c, tint, Vector2.zero);
        vh.AddVert(d, tint, Vector2.zero);
        vh.AddTriangle(index, index + 1, index + 2);
        vh.AddTriangle(index, index + 2, index + 3);
    }
}
