using UnityEngine;
using TMPro;

public class WeatherManager : MonoBehaviour
{
    [Header("Interface")]
    public TMP_Text weatherText;

    [Header("Chuva")]
    [Range(0f, 1f)]
    public float rainChance = 0.4f;

    [Range(0.1f, 1f)]
    public float rainSpeedMultiplier = 0.75f;

    private bool isRaining = false;

    void Start()
    {
        UpdateWeatherText();
    }

    public void GenerateWeather()
    {
        float randomValue =
            Random.value;

        isRaining =
            randomValue < rainChance;

        UpdateWeatherText();

        if (isRaining)
        {
            Debug.Log(
                "EVENTO: Está chovendo! " +
                "Os veículos ficarão mais lentos."
            );
        }
        else
        {
            Debug.Log(
                "Clima normal nesta entrega."
            );
        }
    }

    void UpdateWeatherText()
    {
        if (weatherText == null)
        {
            return;
        }

        if (isRaining)
        {
            weatherText.text =
                "Tempo: CHUVA";
        }
        else
        {
            weatherText.text =
                "Tempo: Normal";
        }
    }

    public bool IsRaining()
    {
        return isRaining;
    }

    public float GetSpeedMultiplier()
    {
        if (isRaining)
        {
            return rainSpeedMultiplier;
        }

        return 1f;
    }
}