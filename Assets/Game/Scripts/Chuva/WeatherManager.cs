using UnityEngine;
using TMPro;

public class WeatherManager : MonoBehaviour
{
    [Header("Interface")]
    public TMP_Text weatherText;
    public GameObject sunIcon;
    public GameObject rainIcon;

    [Header("Chuva")]
    [Range(0f, 1f)]
    public float rainChance = 0.4f;

    [Range(0.1f, 1f)]
    public float rainSpeedMultiplier = 0.75f;

    private bool isRaining = false;

    void Start()
    {
        UpdateWeatherInterface();
    }

    public void GenerateWeather()
    {
        isRaining = Random.value < rainChance;
        UpdateWeatherInterface();

        if (isRaining)
        {
            Debug.Log("EVENTO: Está chovendo! Os veículos ficarão mais lentos.");
        }
        else
        {
            Debug.Log("Clima normal nesta entrega.");
        }
    }

    void UpdateWeatherInterface()
    {
        if (weatherText != null)
        {
            weatherText.text = "Tempo:";
        }

        if (sunIcon != null)
        {
            sunIcon.SetActive(!isRaining);
        }

        if (rainIcon != null)
        {
            rainIcon.SetActive(isRaining);
        }
    }

    public bool IsRaining()
    {
        return isRaining;
    }

    public float GetSpeedMultiplier()
    {
        return isRaining ? rainSpeedMultiplier : 1f;
    }
}
