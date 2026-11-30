using UnityEngine;

// Used only by the independent visual study scene; never changes gameplay routes.
public sealed class ReadabilityStudyMotion : MonoBehaviour
{
    public RectTransform[] vans;
    float elapsed;
    void Update()
    {
        elapsed += Time.unscaledDeltaTime;
        float y = Mathf.Repeat(elapsed * 30f + 110f, 430f) - 215f;
        foreach (var van in vans)
            if (van != null) van.anchoredPosition = new Vector2(24f, y);
    }
}
