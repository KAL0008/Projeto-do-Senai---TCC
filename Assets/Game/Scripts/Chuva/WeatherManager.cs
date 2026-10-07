using UnityEngine;
using TMPro;

public class WeatherManager : MonoBehaviour
{
    [Header("Interface")]
    public TMP_Text weatherText;
    public TMP_Text weatherEffectText;
    public GameObject sunIcon;
    public GameObject rainIcon;

    [Header("Chuva")]
    [Range(0f, 1f)]
    public float rainChance = 0.4f;

    [Range(0.1f, 1f)]
    public float rainSpeedMultiplier = 0.75f;

    private bool isRaining = false;

    private void Start()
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

    private void UpdateWeatherInterface()
    {
        if (weatherText != null)
        {
            weatherText.text = isRaining ? "Chuva" : "Ensolarado";
        }

        if (weatherEffectText != null)
        {
            bool speedReduced = isRaining && rainSpeedMultiplier < 1f;

            weatherEffectText.text = speedReduced
                ? "Velocidade reduzida"
                : "";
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