using UnityEngine;
using TMPro;

public class ScoreManager : MonoBehaviour
{
    [Header("Interface")]
    public TMP_Text scoreText;

    [Header("Pontuação")]
    public int pointsPerDelivery = 100;
    public int pointsPerSecondRemaining = 5;

    private int score = 0;

    void Start()
    {
        UpdateScoreText();
    }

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

        UpdateScoreText();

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

        UpdateScoreText();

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

    void UpdateScoreText()
    {
        if (scoreText != null)
        {
            scoreText.text =
                "Pontos: " +
                score;
        }
    }
}