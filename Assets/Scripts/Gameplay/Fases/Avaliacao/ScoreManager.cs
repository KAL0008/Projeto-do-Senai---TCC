using UnityEngine;

public class ScoreManager : MonoBehaviour
{
    [Header("Pontuação")]
    public int pointsPerDelivery = 100;
    public int pointsPerSecondRemaining = 5;

    private int score = 0;

    public void AddDeliveryPoints(
        float timeRemaining
    )
    {
        int timeBonus =
            Mathf.CeilToInt(
                timeRemaining
            ) *
            pointsPerSecondRemaining;

        int totalPoints =
            pointsPerDelivery +
            timeBonus;

        score += totalPoints;

        Debug.Log(
            "ENTREGA PONTUADA! " +
            "Base: " +
            pointsPerDelivery +
            " | Bônus de tempo: " +
            timeBonus +
            " | Total recebido: " +
            totalPoints +
            " | Pontuação total: " +
            score
        );
    }

    public void AddBonusPoints(
        int points,
        string reason
    )
    {
        if (points <= 0)
        {
            return;
        }

        score += points;

        Debug.Log(
            "BÔNUS! +" +
            points +
            " pontos | Motivo: " +
            reason +
            " | Pontuação total: " +
            score
        );
    }

    public int GetScore()
    {
        return score;
    }
}
