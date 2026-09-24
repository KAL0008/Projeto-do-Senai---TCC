using UnityEngine;
using TMPro;

public class InvestmentManager : MonoBehaviour
{
    [Header("Interface")]
    public TMP_Text investmentText;

    private float totalInvestment = 0f;

    void Start()
    {
        UpdateInvestmentText();
    }

    public void AddInvestment(
        float amount
    )
    {
        if (amount <= 0f)
        {
            return;
        }

        totalInvestment += amount;

        UpdateInvestmentText();

        Debug.Log(
            "Novo investimento: R$ " +
            amount.ToString("0.00") +
            " | Investimento total: R$ " +
            totalInvestment.ToString("0.00")
        );
    }

    public float GetTotalInvestment()
    {
        return totalInvestment;
    }

    void UpdateInvestmentText()
    {
        if (investmentText != null)
        {
            investmentText.text =
                "Investimentos: R$ " +
                totalInvestment.ToString("0.00");
        }
    }
}