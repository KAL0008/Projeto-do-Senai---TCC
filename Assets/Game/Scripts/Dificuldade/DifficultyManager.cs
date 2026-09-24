using UnityEngine;

public class DifficultyManager : MonoBehaviour
{
    [Header("Managers")]
    public DeliveryManager deliveryManager;
    public GridManager gridManager;

    private int lastDeliveryCount = -1;

    void Start()
    {
        UpdateDifficulty();
    }

    void Update()
    {
        if (deliveryManager == null)
        {
            return;
        }

        int currentDeliveries =
            deliveryManager
                .GetCompletedDeliveries();

        if (
            currentDeliveries !=
            lastDeliveryCount
        )
        {
            UpdateDifficulty();
        }
    }

    void UpdateDifficulty()
    {
        if (
            deliveryManager == null ||
            gridManager == null
        )
        {
            return;
        }

        int deliveries =
            deliveryManager
                .GetCompletedDeliveries();

        lastDeliveryCount =
            deliveries;

        if (deliveries >= 9)
        {
            ApplyDifficulty(
                21f,
                6,
                2
            );
        }
        else if (deliveries >= 6)
        {
            ApplyDifficulty(
                24f,
                5,
                2
            );
        }
        else if (deliveries >= 3)
        {
            ApplyDifficulty(
                27f,
                4,
                1
            );
        }
        else
        {
            ApplyDifficulty(
                30f,
                3,
                1
            );
        }
    }

    void ApplyDifficulty(
        float time,
        int congestion,
        int blocks
    )
    {
        deliveryManager.SetDeliveryTime(
            time
        );

        gridManager.congestionAmount =
            congestion;

        gridManager.blockedAmount =
            blocks;

        Debug.Log(
            "DIFICULDADE ATUALIZADA" +
            " | Tempo: " +
            time +
            "s" +
            " | Congestionamentos: " +
            congestion +
            " | Obras: " +
            blocks
        );
    }
}