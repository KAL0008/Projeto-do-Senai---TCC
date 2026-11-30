using UnityEngine;

public class SatisfactionManager : MonoBehaviour
{
    [Header("Satisfação")]
    public int maxSatisfaction = 100;

    [Header("Alterações")]
    public int fastDeliveryBonus = 5;
    public int expiredDeliveryPenalty = 20;

    [Header("Entrega rápida")]
    [Range(0f, 1f)]
    public float fastDeliveryThreshold = 0.5f;

    private int currentSatisfaction;

    void Start()
    {
        currentSatisfaction = maxSatisfaction;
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

        if (totalDeliveryTime <= 0f) return;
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
            Debug.Log(
                "Entrega dentro do prazo. Satisfação mantida."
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
    }

    public int GetCurrentSatisfaction()
    {
        return currentSatisfaction;
    }
}
