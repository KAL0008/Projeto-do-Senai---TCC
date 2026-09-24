using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

public class GameOverManager : MonoBehaviour
{
    [Header("Interface")]
    public GameObject gameOverPanel;
    public TMP_Text gameOverText;

    public Button restartButton;
    public Button menuButton;

    [Header("Managers")]
    public DeliveryManager deliveryManager;
    public ScoreManager scoreManager;
    public MoneyManager moneyManager;
    public SatisfactionManager satisfactionManager;
    public CO2Manager co2Manager;

    [Header("Cenas")]
    public string menuSceneName = "MainMenu";

    private bool gameFinished = false;

    void Start()
    {
        Time.timeScale = 1f;

        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(false);
        }

        if (restartButton != null)
        {
            restartButton.onClick.AddListener(
                RestartGame
            );
        }

        if (menuButton != null)
        {
            menuButton.onClick.AddListener(
                GoToMenu
            );
        }
    }

    void Update()
    {
        if (gameFinished)
        {
            return;
        }

        if (deliveryManager == null)
        {
            return;
        }

        if (
            deliveryManager.IsGameFinished()
        )
        {
            FinishGame();
        }
    }

    void FinishGame()
    {
        gameFinished = true;

        int deliveries =
            deliveryManager
                .GetCompletedDeliveries();

        int score = 0;
        float money = 0f;
        int satisfaction = 0;
        float totalCO2 = 0f;

        if (scoreManager != null)
        {
            score =
                scoreManager.GetScore();
        }

        if (moneyManager != null)
        {
            money =
                moneyManager
                    .GetCurrentMoney();
        }

        if (satisfactionManager != null)
        {
            satisfaction =
                satisfactionManager
                    .GetCurrentSatisfaction();
        }

        if (co2Manager != null)
        {
            totalCO2 =
                co2Manager.GetTotalCO2();
        }

        if (gameOverText != null)
        {
            gameOverText.text =
                "BATEU A META!!!\n\n" +

                "Entregas: " +
                deliveries +

                "\nPontuação: " +
                score +

                "\nSaldo: R$ " +
                money.ToString("0.00") +

                "\nSatisfação: " +
                satisfaction +
                "%" +

                "\nCO2 Total: " +
                totalCO2.ToString("0") +
                " g";
        }

        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(true);

            gameOverPanel.transform
                .SetAsLastSibling();
        }

        Time.timeScale = 0f;

        Debug.Log(
            "BATEU A META!!!"
        );
    }

    void RestartGame()
    {
        Time.timeScale = 1f;

        SceneManager.LoadScene(
            SceneManager
                .GetActiveScene()
                .buildIndex
        );
    }

    void GoToMenu()
    {
        Time.timeScale = 1f;

        SceneManager.LoadScene(
            menuSceneName
        );
    }
}