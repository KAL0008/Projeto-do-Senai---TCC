using UnityEngine;
using TMPro;

public class MoneyManager : MonoBehaviour
{
    [Header("Interface")]
    public TMP_Text moneyText;

    [Header("Economia")]
    public float startingMoney = 80f;
    public float deliveryPayment = 80f;

    private float currentMoney;
    private float lastDeliveryProfit = 0f;
    public float LastDeliveryBonus {get;private set;}
    public float LastDeliveryPayment {get;private set;}
    // Assistance is charged once, even when it leaves the balance below zero.
    public void PayRecovery(float amount)
    {
        currentMoney = RecoveryPayment.AfterCharge(amount, currentMoney);
        UpdateMoneyText();
        NotifyMoneyChanged();
    }

    private MaintenanceManager maintenanceManager;

    void Start()
    {
        currentMoney = startingMoney;

        maintenanceManager =
            FindAnyObjectByType<MaintenanceManager>();

        UpdateMoneyText();
        NotifyMoneyChanged();
    }

    public void CompleteDelivery(
        float deliveryCost, float bonus = 0f
    )
    {
        LastDeliveryBonus=Mathf.Max(0,bonus);
        LastDeliveryPayment=deliveryPayment+LastDeliveryBonus;
        lastDeliveryProfit =
            LastDeliveryPayment -
            deliveryCost;

        currentMoney +=
            lastDeliveryProfit;


        UpdateMoneyText();
        NotifyMoneyChanged();

        Debug.Log(
            "ENTREGA FINANCEIRA CONCLUÍDA!" +
            " | Pagamento: R$ " +
            LastDeliveryPayment.ToString("0.00") +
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
            string label = "Saldo: R$ " + currentMoney.ToString("N2", System.Globalization.CultureInfo.GetCultureInfo("pt-BR"));
            moneyText.text = currentMoney < 0 ? "<color=#FFD17A>" + label + "</color>" : label;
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
