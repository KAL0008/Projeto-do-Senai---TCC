using UnityEngine;
using TMPro;

public class CostManager : MonoBehaviour
{
    [Header("Interface")]
    public TMP_Text totalCostText;
    public TMP_Text deliveryCostText;

    [Header("Managers")]
    public VehicleManager vehicleManager;

    private float totalCost = 0f;
    private float deliveryCost = 0f;

    void Start()
    {
        UpdateCostText();
    }

    public void StartNewDelivery()
    {
        deliveryCost = 0f;

        UpdateCostText();
    }

    public void AddMovementCost()
    {
        if (vehicleManager == null)
        {
            return;
        }

        float cost =
            vehicleManager.GetCostPerCell();

        deliveryCost += cost;
        totalCost += cost;

        UpdateCostText();

        Debug.Log(
            "Custo da célula: R$ " +
            cost.ToString("0.00") +
            " | Custo da entrega: R$ " +
            deliveryCost.ToString("0.00") +
            " | Custo total: R$ " +
            totalCost.ToString("0.00")
        );
    }

    public void AddMaintenanceCost(
        float cost
    )
    {
        if (cost <= 0f)
        {
            return;
        }

        totalCost += cost;

        UpdateCostText();

        Debug.Log(
            "Custo de manutenção: R$ " +
            cost.ToString("0.00") +
            " | Custo total: R$ " +
            totalCost.ToString("0.00")
        );
    }

    void UpdateCostText()
    {
        if (totalCostText != null)
        {
            totalCostText.text =
                "Custo Total: R$ " +
                totalCost.ToString("0.00");
        }

        if (deliveryCostText != null)
        {
            deliveryCostText.text =
                "Custo Entrega: R$ " +
                deliveryCost.ToString("0.00");
        }
    }

    public float GetTotalCost()
    {
        return totalCost;
    }

    public float GetDeliveryCost()
    {
        return deliveryCost;
    }
}