using UnityEngine;

// Coloque no MapArea, filho direto do Canvas ou de um painel que ocupe a tela inteira.
[RequireComponent(typeof(RectTransform))]
public class MapAreaPhaseSizer : MonoBehaviour
{
    public DeliveryManager deliveryManager;

    [Header("Area maxima da tela - coordenadas de 0 a 1")]
    public Vector2 safeAnchorMin = new Vector2(0.11f, 0.09f);
    public Vector2 safeAnchorMax = new Vector2(0.89f, 0.84f);

    [Header("Fracao da area maxima em cada fase")]
    [Range(0.1f, 1f)] public float phase1Size = 0.90f;
    [Range(0.1f, 1f)] public float phase2Size = 0.925f;
    [Range(0.1f, 1f)] public float phase3Size = 0.95f;
    [Range(0.1f, 1f)] public float phase4Size = 0.975f;
    [Range(0.1f, 1f)] public float phase5Size = 1f;

    private RectTransform area;

    void Awake()
    {
        area = GetComponent<RectTransform>();
        if (deliveryManager == null)
            deliveryManager = FindFirstObjectByType<DeliveryManager>();
    }

    void Update()
    {
        if (deliveryManager == null) return;
        ApplySize(Mathf.Clamp(deliveryManager.FaseAtual, 1, 5));
    }

    void ApplySize(int phase)
    {
        float fraction;
        switch (phase)
        {
            case 1: fraction = phase1Size; break;
            case 2: fraction = phase2Size; break;
            case 3: fraction = phase3Size; break;
            case 4: fraction = phase4Size; break;
            default: fraction = phase5Size; break;
        }
        Vector2 min = new Vector2(
            Mathf.Clamp01(Mathf.Min(safeAnchorMin.x, safeAnchorMax.x)),
            Mathf.Clamp01(Mathf.Min(safeAnchorMin.y, safeAnchorMax.y)));
        Vector2 max = new Vector2(
            Mathf.Clamp01(Mathf.Max(safeAnchorMin.x, safeAnchorMax.x)),
            Mathf.Clamp01(Mathf.Max(safeAnchorMin.y, safeAnchorMax.y)));
        Vector2 center = (min + max) * 0.5f;
        Vector2 halfSize = (max - min) * 0.5f * Mathf.Clamp(fraction, 0.1f, 1f);
        Vector2 targetMin = center - halfSize;
        Vector2 targetMax = center + halfSize;
        if (area.anchorMin != targetMin) area.anchorMin = targetMin;
        if (area.anchorMax != targetMax) area.anchorMax = targetMax;
        if (area.offsetMin != Vector2.zero) area.offsetMin = Vector2.zero;
        if (area.offsetMax != Vector2.zero) area.offsetMax = Vector2.zero;
    }
}
