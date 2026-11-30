using UnityEngine;

public class CO2Manager : MonoBehaviour
{
    [Header("Managers")]
    public VehicleManager vehicleManager;

    [Header("Limites ambientais")]
    public float sustainableLimit = 40f;
    public float moderateLimit = 70f;

    private float totalCO2 = 0f;
    private float deliveryCO2 = 0f;

    private string lastEnvironmentalResult = "";

    public float GetCO2PerCell()
    {
        if (vehicleManager != null)
        {
            return vehicleManager.GetCO2PerCell();
        }

        return 5f;
    }

    public void AddCO2()
    {
        float generatedCO2 =
            GetCO2PerCell();

        totalCO2 += generatedCO2;
        deliveryCO2 += generatedCO2;

        Debug.Log(
            "CO2 gerado nesta célula: " +
            generatedCO2 +
            " g | CO2 da entrega: " +
            deliveryCO2 +
            " g | CO2 total: " +
            totalCO2 +
            " g"
        );
    }

    public void StartNewDelivery()
    {
        deliveryCO2 = 0f;
        lastEnvironmentalResult = "";

        Debug.Log(
            "CO2 da nova entrega reiniciado."
        );
    }

    public int EvaluateEnvironmentalEfficiency()
    {
        if (deliveryCO2 <= sustainableLimit)
        {
            lastEnvironmentalResult =
                "ENTREGA SUSTENTÁVEL";

            Debug.Log(
                "Entrega sustentável!"
            );

            return 100;
        }

        if (deliveryCO2 <= moderateLimit)
        {
            lastEnvironmentalResult =
                "ENTREGA MODERADA";

            Debug.Log(
                "Entrega com impacto moderado."
            );

            return 50;
        }

        lastEnvironmentalResult =
            "ALTO IMPACTO AMBIENTAL";

        Debug.Log(
            "Entrega com alto impacto ambiental."
        );

        return 0;
    }

    public float GetTotalCO2()
    {
        return totalCO2;
    }

    public float GetDeliveryCO2()
    {
        return deliveryCO2;
    }

    public string GetEnvironmentalResult()
    {
        return lastEnvironmentalResult;
    }
}
