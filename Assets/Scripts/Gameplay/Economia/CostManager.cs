using UnityEngine;
using TMPro;

public class CostManager : MonoBehaviour
{
    [Header("Interface")]
    public TMP_Text deliveryCostText;
    [Header("Managers")]
    public VehicleManager vehicleManager;
    private float totalCost;
    private float deliveryCost;
    private float movementCost, fuelCost, maintenanceCost, recoveryCost, trafficFineCost, collisionCost;
    private DeliveryManager deliveryManager;
    private MoneyManager moneyManager;

    void Awake()
    {
        deliveryManager = FindAnyObjectByType<DeliveryManager>();
        moneyManager = FindAnyObjectByType<MoneyManager>();
    }

    void Start() { UpdateCostText(); }
    public void StartNewDelivery() { deliveryCost = 0f; UpdateCostText(); }

    public void AddMovementCost()
    {
        if (vehicleManager == null) return;
        // Custo operacional por celula; combustivel e cobrado na reposicao.
        float cost = GetMovementCostPerCell();
        // Durante a carga, o trecho é descontado no pagamento de cada pedido.
        // Fora dela, cobrar o deslocamento agora: não descartar a volta ao Centro
        // ou a ida à oficina quando a próxima carga reiniciar deliveryCost.
        if (deliveryManager != null && !deliveryManager.HasActiveDelivery())
        {
            if (moneyManager != null) moneyManager.AddMoney(-cost);
        }
        else deliveryCost += cost;
        totalCost += cost;
        movementCost += cost;
        UpdateCostText();
    }

    public float GetMovementCostPerCell()
    {
        return vehicleManager != null ? Mathf.Max(0f, vehicleManager.GetCostPerCell()) : 0f;
    }

    public void AddMaintenanceCost(float cost) { maintenanceCost += Mathf.Max(0f, cost); AddPaidServiceCost(cost); }
    public void AddFuelCost(float cost) { fuelCost += Mathf.Max(0f, cost); AddPaidServiceCost(cost); }
    public void AddRecoveryCost(float cost) { recoveryCost += Mathf.Max(0f, cost); AddPaidServiceCost(cost); }
    public float MovementCost => movementCost;
    public float FuelCost => fuelCost;
    public float MaintenanceCost => maintenanceCost;
    public float RecoveryCost => recoveryCost;
    public float TrafficFineCost => trafficFineCost;
    public void AddTrafficFineCost(float cost) { trafficFineCost += Mathf.Max(0f,cost); AddPaidServiceCost(cost); }
    public float CollisionCost => collisionCost;
    public void AddCollisionCost(float cost) { collisionCost += Mathf.Max(0f,cost); AddPaidServiceCost(cost); }

    void AddPaidServiceCost(float cost)
    {
        if (cost <= 0f) return;
        // O saldo ja foi descontado pelo servico: nao adicionar a deliveryCost.
        totalCost += cost;
        UpdateCostText();
    }

    void UpdateCostText()
    {
        if (deliveryCostText != null) deliveryCostText.text = "Percurso: R$ " + deliveryCost.ToString("0.00");
    }
    public float GetTotalCost() { return totalCost; }
    public float GetDeliveryCost() { return deliveryCost; }
}
