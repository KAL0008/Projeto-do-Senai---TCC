using UnityEngine;
using UnityEngine.UI;

public sealed class LoadingCourierGraphic : Image
{
    [SerializeField] Image deliveryBadge;
    [SerializeField] RectTransform[] wheels;
    [SerializeField] Vector2 roadLimits = new Vector2(.68f, .72f);
    [SerializeField, Min(0)] float wheelDegreesPerSecond = 400f;

    float age, progress;
    bool completed;

    public void SetTravelProgress(float value) => progress = Mathf.Clamp01(value);
    public void SetCompleted(bool value) => completed = value;

    public void ResetAnimation()
    {
        age = progress = 0;
        completed = false;
        if (deliveryBadge != null) deliveryBadge.gameObject.SetActive(false);
        LateUpdate();
    }

    void LateUpdate()
    {
        bool animate = !GamePreferences.ReducedEffects;
        age += Time.unscaledDeltaTime;
        var anchor = new Vector2(Mathf.Lerp(roadLimits.x, roadLimits.y, progress), rectTransform.anchorMin.y);
        rectTransform.anchorMin = rectTransform.anchorMax = anchor;
        float bounce = animate && !completed ? Mathf.Sin(age * 12f) * 2f : 0;
        rectTransform.anchoredPosition = Vector2.up * bounce;

        if (wheels != null)
        {
            float angle = animate ? -age * wheelDegreesPerSecond : 0;
            foreach (var wheel in wheels)
                if (wheel != null && !completed) wheel.localRotation = Quaternion.Euler(0, 0, angle);
        }

        if (deliveryBadge != null && deliveryBadge.gameObject.activeSelf != completed)
        {
            deliveryBadge.sprite = UrbanVisualTheme.Current.arrivalCheck;
            deliveryBadge.gameObject.SetActive(completed);
        }
    }
}
