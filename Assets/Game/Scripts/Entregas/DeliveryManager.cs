using System.Collections;
using UnityEngine;
using TMPro;

public class DeliveryManager : MonoBehaviour
{
    [Header("Managers")]
    public ScoreManager scoreManager;
    public SatisfactionManager satisfactionManager;
    public CO2Manager co2Manager;

    [Header("Interface")]
    public GameObject deliveryMessage;
    public TMP_Text timerText;
    public GameObject timeUpMessage;

    [Header("Delivery")]
    public float deliveryTime = 30f;
    public float newDeliveryDelay = 2f;

    private float currentDeliveryTime;

    private bool deliveryCompleted = false;
    private bool timeExpired = false;
    private bool waitingForNextDelivery = false;

    void Start()
    {
        if (deliveryMessage != null)
        {
            deliveryMessage.SetActive(false);
        }

        if (timeUpMessage != null)
        {
            timeUpMessage.SetActive(false);
        }

        StartDelivery();
    }

    void Update()
    {
        UpdateDeliveryTimer();
    }

    public void StartDelivery()
    {
        currentDeliveryTime =
            deliveryTime;

        deliveryCompleted = false;
        timeExpired = false;
        waitingForNextDelivery = false;

        if (deliveryMessage != null)
        {
            deliveryMessage.SetActive(false);
        }

        if (timeUpMessage != null)
        {
            timeUpMessage.SetActive(false);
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
            timeExpired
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

            Debug.Log(
                "CO2 gerado nesta entrega: " +
                co2Manager
                    .GetDeliveryCO2() +
                " g"
            );
        }

        if (deliveryMessage != null)
        {
            deliveryMessage.SetActive(true);
        }

        Debug.Log(
            "ENTREGA CONCLUÍDA! " +
            "Tempo restante: " +
            Mathf.CeilToInt(
                currentDeliveryTime
            ) +
            "s"
        );
    }

    public IEnumerator WaitForNextDelivery()
    {
        waitingForNextDelivery = true;

        yield return new WaitForSeconds(
            newDeliveryDelay
        );

        if (deliveryMessage != null)
        {
            deliveryMessage.SetActive(false);
        }

        if (timeUpMessage != null)
        {
            timeUpMessage.SetActive(false);
        }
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

    public float GetCurrentDeliveryTime()
    {
        return currentDeliveryTime;
    }
}