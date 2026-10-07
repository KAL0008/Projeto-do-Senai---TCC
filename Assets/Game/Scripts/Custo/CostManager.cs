using UnityEngine;
using TMPro;

public class CostManager : MonoBehaviour
{
    [Header("Interface")]
    public TMP_Text totalCostText;
    public TMP_Text deliveryCostText;
    [Header("Managers")]
    public VehicleManager vehicleManager;
    private float totalCost;
    private float deliveryCost;

    void Start() { UpdateCostText(); }
    public void StartNewDelivery() { deliveryCost = 0f; UpdateCostText(); }

    public void AddMovementCost()
    {
        if (vehicleManager == null) return;
        // Custo operacional por celula; combustivel e cobrado na reposicao.
        float cost = Mathf.Max(0f, vehicleManager.GetCostPerCell());
        deliveryCost += cost;
        totalCost += cost;
        UpdateCostText();
    }

    public void AddMaintenanceCost(float cost) { AddPaidServiceCost(cost); }
    public void AddFuelCost(float cost) { AddPaidServiceCost(cost); }

    void AddPaidServiceCost(float cost)
    {
        if (cost <= 0f) return;
        // O saldo ja foi descontado pelo servico: nao adicionar a deliveryCost.
        totalCost += cost;
        UpdateCostText();
    }

    void UpdateCostText()
    {
        if (totalCostText != null) totalCostText.text = "Custo Total: R$ " + totalCost.ToString("0.00");
        if (deliveryCostText != null) deliveryCostText.text = "Custo Entrega: R$ " + deliveryCost.ToString("0.00");
    }
    public float GetTotalCost() { return totalCost; }
    public float GetDeliveryCost() { return deliveryCost; }
}
