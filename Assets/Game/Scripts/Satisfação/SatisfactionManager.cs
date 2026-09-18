using UnityEngine;
using TMPro;

public class SatisfactionManager : MonoBehaviour
{
    [Header("Interface")]
    public TMP_Text satisfactionText;

    [Header("Satisfação")]
    public int maxSatisfaction = 100;

    [Header("Alterações")]
    public int fastDeliveryBonus = 5;
    public int slowDeliveryPenalty = 10;
    public int expiredDeliveryPenalty = 20;

    [Header("Entrega rápida")]
    [Range(0f, 1f)]
    public float fastDeliveryThreshold = 0.5f;

    private int currentSatisfaction;

    void Start()
    {
        currentSatisfaction = maxSatisfaction;

        UpdateSatisfactionText();
    }

    public void EvaluateDelivery(
        float timeRemaining,
        float totalDeliveryTime,
        bool timeExpired
    )
    {
        if (timeExpired)
        {
            RemoveSatisfaction(
                expiredDeliveryPenalty
            );

            Debug.Log(
                "Satisfação: prazo esgotado. -" +
                expiredDeliveryPenalty
            );

            return;
        }

        float percentageRemaining =
            timeRemaining / totalDeliveryTime;

        if (
            percentageRemaining >=
            fastDeliveryThreshold
        )
        {
            AddSatisfaction(
                fastDeliveryBonus
            );

            Debug.Log(
                "Entrega rápida! Satisfação +" +
                fastDeliveryBonus
            );
        }
        else
        {
            RemoveSatisfaction(
                slowDeliveryPenalty
            );

            Debug.Log(
                "Entrega lenta. Satisfação -" +
                slowDeliveryPenalty
            );
        }
    }

    void AddSatisfaction(int amount)
    {
        currentSatisfaction += amount;

        currentSatisfaction =
            Mathf.Clamp(
                currentSatisfaction,
                0,
                maxSatisfaction
            );

        UpdateSatisfactionText();
    }

    void RemoveSatisfaction(int amount)
    {
        currentSatisfaction -= amount;

        currentSatisfaction =
            Mathf.Clamp(
                currentSatisfaction,
                0,
                maxSatisfaction
            );

        UpdateSatisfactionText();
    }

    void UpdateSatisfactionText()
    {
        if (satisfactionText != null)
        {
            satisfactionText.text =
                "Satisfação: " +
                currentSatisfaction +
                "%";
        }
    }

    public int GetCurrentSatisfaction()
    {
        return currentSatisfaction;
    }
}