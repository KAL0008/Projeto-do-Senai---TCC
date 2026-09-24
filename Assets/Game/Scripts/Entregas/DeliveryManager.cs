using System.Collections;
using UnityEngine;
using TMPro;

public class DeliveryManager : MonoBehaviour
{
    [Header("Managers")]
    public ScoreManager scoreManager;
    public SatisfactionManager satisfactionManager;
    public CO2Manager co2Manager;
    public CostManager costManager;
    public MoneyManager moneyManager;

    [Header("Interface")]
    public TMP_Text timerText;
    public GameObject timeUpMessage;
    public TMP_Text deliveriesText;

    [Header("Resultado da Entrega")]
    public GameObject deliveryResultPanel;
    public TMP_Text deliveryResultText;

    [Header("Delivery")]
    public float deliveryTime = 30f;
    public float newDeliveryDelay = 3f;
    public int deliveriesToFinish = 10;

    private float currentDeliveryTime;

    private bool deliveryCompleted = false;
    private bool timeExpired = false;
    private bool waitingForNextDelivery = false;

    private int completedDeliveries = 0;

    void Start()
    {
        if (timeUpMessage != null)
        {
            timeUpMessage.SetActive(false);
        }

        if (deliveryResultPanel != null)
        {
            deliveryResultPanel.SetActive(false);
        }

        UpdateDeliveriesText();

        StartDelivery();
    }

    void Update()
    {
        UpdateDeliveryTimer();
    }

    public void StartDelivery()
    {
        if (IsGameFinished())
        {
            return;
        }

        currentDeliveryTime =
            deliveryTime;

        deliveryCompleted = false;
        timeExpired = false;
        waitingForNextDelivery = false;

        if (timeUpMessage != null)
        {
            timeUpMessage.SetActive(false);
        }

        if (deliveryResultPanel != null)
        {
            deliveryResultPanel.SetActive(false);
        }

        if (co2Manager != null)
        {
            co2Manager.StartNewDelivery();
        }

        UpdateTimerText();
    }

    void UpdateDeliveryTimer()
    {
        if (
            deliveryCompleted ||
            timeExpired ||
            IsGameFinished()
        )
        {
            return;
        }

        currentDeliveryTime -=
            Time.deltaTime;

        if (currentDeliveryTime <= 0f)
        {
            currentDeliveryTime = 0f;
            timeExpired = true;

            UpdateTimerText();

            if (timeUpMessage != null)
            {
                timeUpMessage.SetActive(true);
            }

            Debug.Log(
                "PRAZO ESGOTADO!"
            );

            return;
        }

        UpdateTimerText();
    }

    void UpdateTimerText()
    {
        if (timerText != null)
        {
            timerText.text =
                "Tempo: " +
                Mathf.CeilToInt(
                    currentDeliveryTime
                ) +
                "s";
        }
    }

    public void CompleteDelivery()
    {
        if (deliveryCompleted)
        {
            return;
        }

        deliveryCompleted = true;

        completedDeliveries++;

        UpdateDeliveriesText();

        if (
            !timeExpired &&
            scoreManager != null
        )
        {
            scoreManager.AddDeliveryPoints(
                currentDeliveryTime
            );
        }

        if (satisfactionManager != null)
        {
            satisfactionManager
                .EvaluateDelivery(
                    currentDeliveryTime,
                    deliveryTime,
                    timeExpired
                );
        }

        if (co2Manager != null)
        {
            int environmentalBonus =
                co2Manager
                    .EvaluateEnvironmentalEfficiency();

            if (
                scoreManager != null &&
                environmentalBonus > 0
            )
            {
                scoreManager.AddBonusPoints(
                    environmentalBonus,
                    "Eficiência ambiental"
                );
            }
        }

        float deliveryCost = 0f;

        if (costManager != null)
        {
            deliveryCost =
                costManager.GetDeliveryCost();
        }

        if (moneyManager != null)
        {
            moneyManager.CompleteDelivery(
                deliveryCost
            );
        }

        ShowDeliveryResult(
            deliveryCost
        );

        Debug.Log(
            "ENTREGA CONCLUÍDA! " +
            "Total de entregas: " +
            completedDeliveries
        );

        if (IsGameFinished())
        {
            Debug.Log(
                "META DE ENTREGAS ATINGIDA!"
            );
        }
    }

    void ShowDeliveryResult(
        float deliveryCost
    )
    {
        if (deliveryResultText == null)
        {
            return;
        }

        float deliveryCO2 = 0f;
        float deliveryProfit = 0f;
        string environmentalResult = "";

        if (co2Manager != null)
        {
            deliveryCO2 =
                co2Manager.GetDeliveryCO2();

            environmentalResult =
                co2Manager
                    .GetEnvironmentalResult();
        }

        if (moneyManager != null)
        {
            deliveryProfit =
                moneyManager
                    .GetLastDeliveryProfit();
        }

        string timeResult;

        if (timeExpired)
        {
            timeResult =
                "Prazo: ESGOTADO";
        }
        else
        {
            timeResult =
                "Tempo restante: " +
                Mathf.CeilToInt(
                    currentDeliveryTime
                ) +
                "s";
        }

        deliveryResultText.text =
            "ENTREGA CONCLUÍDA!\n\n" +
            timeResult +
            "\nCusto: R$ " +
            deliveryCost.ToString("0.00") +
            "\nCO2: " +
            deliveryCO2.ToString("0") +
            " g" +
            "\nLucro: R$ " +
            deliveryProfit.ToString("0.00") +
            "\n\n" +
            environmentalResult;

        if (deliveryResultPanel != null)
        {
            deliveryResultPanel.SetActive(true);
        }
    }

    void UpdateDeliveriesText()
    {
        if (deliveriesText != null)
        {
            deliveriesText.text =
                "Entregas: " +
                completedDeliveries +
                "/" +
                deliveriesToFinish;
        }
    }

    public IEnumerator WaitForNextDelivery()
    {
        waitingForNextDelivery = true;

        yield return
            new WaitForSeconds(
                newDeliveryDelay
            );

        if (timeUpMessage != null)
        {
            timeUpMessage.SetActive(false);
        }

        if (deliveryResultPanel != null)
        {
            deliveryResultPanel.SetActive(false);
        }
    }

    public void SetDeliveryTime(
        float newTime
    )
    {
        deliveryTime =
            Mathf.Max(
                1f,
                newTime
            );
    }

    public bool IsDeliveryCompleted()
    {
        return deliveryCompleted;
    }

    public bool IsTimeExpired()
    {
        return timeExpired;
    }

    public bool IsWaitingForNextDelivery()
    {
        return waitingForNextDelivery;
    }

    public bool IsGameFinished()
    {
        return
            completedDeliveries >=
            deliveriesToFinish;
    }

    public float GetCurrentDeliveryTime()
    {
        return currentDeliveryTime;
    }

    public int GetCompletedDeliveries()
    {
        return completedDeliveries;
    }

    public int GetDeliveriesToFinish()
    {
        return deliveriesToFinish;
    }
}