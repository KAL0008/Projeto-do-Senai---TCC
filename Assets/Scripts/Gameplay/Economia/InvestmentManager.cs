using UnityEngine;

public class InvestmentManager : MonoBehaviour
{
    private float totalInvestment = 0f;

    public void AddInvestment(
        float amount
    )
    {
        if (amount <= 0f)
        {
            return;
        }

        totalInvestment += amount;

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
}
