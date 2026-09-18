using UnityEngine;
using TMPro;

public class CO2Manager : MonoBehaviour
{
    [Header("Interface")]
    public TMP_Text co2Text;
    public TMP_Text deliveryCO2Text;
    public TMP_Text environmentalResultText;

    [Header("CO2")]
    public float co2PerCell = 5f;

    [Header("Limites ambientais")]
    public float sustainableLimit = 40f;
    public float moderateLimit = 70f;

    private float totalCO2 = 0f;
    private float deliveryCO2 = 0f;

    void Start()
    {
        if (environmentalResultText != null)
        {
            environmentalResultText.gameObject.SetActive(false);
        }

        UpdateCO2Text();
    }

    public void AddCO2()
    {
        totalCO2 += co2PerCell;
        deliveryCO2 += co2PerCell;

        UpdateCO2Text();

        Debug.Log(
            "CO2 da entrega: " +
            deliveryCO2 +
            " g | CO2 total: " +
            totalCO2 +
            " g"
        );
    }

    public void StartNewDelivery()
    {
        deliveryCO2 = 0f;

        if (environmentalResultText != null)
        {
            environmentalResultText.gameObject.SetActive(false);
        }

        UpdateCO2Text();

        Debug.Log(
            "CO2 da nova entrega reiniciado."
        );
    }

    public int EvaluateEnvironmentalEfficiency()
    {
        if (deliveryCO2 <= sustainableLimit)
        {
            ShowEnvironmentalResult(
                "ENTREGA SUSTENTÁVEL"
            );

            Debug.Log(
                "Entrega sustentável!"
            );

            return 100;
        }

        if (deliveryCO2 <= moderateLimit)
        {
            ShowEnvironmentalResult(
                "ENTREGA MODERADA"
            );

            Debug.Log(
                "Entrega com impacto moderado."
            );

            return 50;
        }

        ShowEnvironmentalResult(
            "ALTO IMPACTO AMBIENTAL"
        );

        Debug.Log(
            "Entrega com alto impacto ambiental."
        );

        return 0;
    }

    void ShowEnvironmentalResult(
        string message
    )
    {
        if (environmentalResultText == null)
        {
            return;
        }

        environmentalResultText.text =
            message;

        environmentalResultText
            .gameObject
            .SetActive(true);
    }

    void UpdateCO2Text()
    {
        if (co2Text != null)
        {
            co2Text.text =
                "CO₂ Total: " +
                totalCO2.ToString("0") +
                " g";
        }

        if (deliveryCO2Text != null)
        {
            deliveryCO2Text.text =
                "CO₂ Entrega: " +
                deliveryCO2.ToString("0") +
                " g";
        }
    }

    public float GetTotalCO2()
    {
        return totalCO2;
    }

    public float GetDeliveryCO2()
    {
        return deliveryCO2;
    }
}