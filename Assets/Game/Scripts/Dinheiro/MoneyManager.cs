using UnityEngine;
using TMPro;

public class MoneyManager : MonoBehaviour
{
    [Header("Interface")]
    public TMP_Text moneyText;

    [Header("Economia")]
    public float startingMoney = 0f;
    public float deliveryPayment = 100f;

    private float currentMoney;
    private float lastDeliveryProfit = 0f;

    private MaintenanceManager maintenanceManager;

    void Start()
    {
        currentMoney = startingMoney;

        maintenanceManager =
            FindFirstObjectByType<MaintenanceManager>();

        UpdateMoneyText();
        NotifyMoneyChanged();
    }

    public void CompleteDelivery(
        float deliveryCost
    )
    {
        lastDeliveryProfit =
            deliveryPayment -
            deliveryCost;

        currentMoney +=
            lastDeliveryProfit;

        UpdateMoneyText();
        NotifyMoneyChanged();

        Debug.Log(
            "ENTREGA FINANCEIRA CONCLUÍDA!" +
            " | Pagamento: R$ " +
            deliveryPayment.ToString("0.00") +
            " | Custo: R$ " +
            deliveryCost.ToString("0.00") +
            " | Lucro: R$ " +
            lastDeliveryProfit.ToString("0.00") +
            " | Saldo: R$ " +
            currentMoney.ToString("0.00")
        );
    }

    public bool HasEnoughMoney(
        float amount
    )
    {
        return
            currentMoney >= amount;
    }

    public bool SpendMoney(
        float amount
    )
    {
        if (!HasEnoughMoney(amount))
        {
            Debug.Log(
                "Dinheiro insuficiente!"
            );

            return false;
        }

        currentMoney -= amount;

        UpdateMoneyText();
        NotifyMoneyChanged();

        Debug.Log(
            "Compra realizada: R$ " +
            amount.ToString("0.00") +
            " | Saldo restante: R$ " +
            currentMoney.ToString("0.00")
        );

        return true;
    }

    public void AddMoney(
        float amount
    )
    {
        currentMoney += amount;

        UpdateMoneyText();
        NotifyMoneyChanged();
    }

    public float GetCurrentMoney()
    {
        return currentMoney;
    }

    public float GetLastDeliveryProfit()
    {
        return lastDeliveryProfit;
    }

    public float GetDeliveryPayment()
    {
        return deliveryPayment;
    }

    void UpdateMoneyText()
    {
        if (moneyText != null)
        {
            moneyText.text =
                "Saldo: R$ " +
                currentMoney.ToString("0.00");
        }
    }

    void NotifyMoneyChanged()
    {
        if (maintenanceManager != null)
        {
            maintenanceManager.MoneyChanged();
        }
    }
}