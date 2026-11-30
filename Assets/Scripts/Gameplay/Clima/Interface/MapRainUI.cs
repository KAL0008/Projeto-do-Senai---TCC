using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(RectTransform))]
public class MapRainUI : Image
{
    [Header("Clima")]
    public WeatherManager weatherManager;

    [Header("Gotas")]
    [Range(10, 250)] public int dropCount = 90;
    [Min(1f)] public float fallSpeed = 420f;
    [Min(1f)] public float dropLength = 18f;
    [Min(0.1f)] public float dropWidth = 1.8f;
    public Color dropColor = new Color(0.65f, 0.82f, 0.95f, 0.52f);

    [Header("Ceu nublado")]
    public Color cloudColor = new Color(0.10f, 0.16f, 0.23f, 0.26f);
    [Min(0.01f)] public float fadeDuration = 1.6f;

    private float intensity;
    private float animationTime;
    private Vector3[] seeds;

    protected override void Awake()
    {
        base.Awake();
        raycastTarget = false;
        sprite = SpriteArt.Get("clear");
        if (weatherManager == null)
            weatherManager = FindAnyObjectByType<WeatherManager>();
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
        intensity = Mathf.MoveTowards(intensity, target,
            Time.deltaTime / Mathf.Max(0.01f, fadeDuration));

        if (intensity > 0f)
            animationTime += Time.deltaTime;
    }

    SpriteParts parts;
    void LateUpdate()
    {
        var area = rectTransform.rect;
        if (intensity <= 0f || area.width <= dropWidth || area.height <= dropWidth)
        {
            parts?.Begin();
            parts?.End();
            return;
        }

        // Keep weather above map tiles and markers, within the map's clipping area.
        if (transform.parent != null && transform.GetSiblingIndex() != transform.parent.childCount - 1)
            transform.SetAsLastSibling();
        parts ??= new SpriteParts(rectTransform);
        parts.Begin();

        float blend = Mathf.SmoothStep(0f, 1f, intensity);
        var shade = cloudColor;
        shade.a *= blend;
        parts.Put(SpriteArt.Get("line"), area, shade);

        bool reducedEffects = GamePreferences.ReducedEffects;
        int count = reducedEffects ? Mathf.Max(10, dropCount / 4) : dropCount;
        EnsureSeeds(Mathf.Clamp(count, 10, 250));
        float width = Mathf.Max(.1f, dropWidth);
        float half = width * .5f;
        var inner = Rect.MinMaxRect(area.xMin + half, area.yMin + half, area.xMax - half, area.yMax - half);
        Vector2 direction = new Vector2(-.35f, -1f).normalized;
        var tint = dropColor;
        tint.a *= blend * (reducedEffects ? .7f : 1f);
        foreach (var seed in seeds)
        {
            float travel = animationTime * fallSpeed * seed.z;
            float x = Mathf.Repeat(seed.x - travel * .35f / area.width, 1f);
            float y = Mathf.Repeat(seed.y - travel / area.height, 1f);
            var start = new Vector2(area.xMin + x * area.width, area.yMin + y * area.height);
            var end = start + direction * dropLength * seed.z;
            if (ClipSegment(ref start, ref end, inner))
                parts.Line(start, end, width, tint);
        }
        parts.End();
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

}
