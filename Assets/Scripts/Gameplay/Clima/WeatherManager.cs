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
    [Tooltip("Limite máximo de chuva. Por fase: 5%, 10%, 15%, 20% e 40%. O tutorial fica sem chuva.")]
    public float rainChance = 0.4f;

    [Range(0.1f, 1f)]
    public float rainSpeedMultiplier = 0.75f;

    public event System.Action<bool> WeatherChanged;
    private bool isRaining = false;
    public int Revision {get;private set;}
    public int SetRain(bool raining)
    {
        bool changed=isRaining!=raining;isRaining=raining;Revision++;
        UpdateWeatherInterface();if(changed)WeatherChanged?.Invoke(raining);
        return Revision;
    }

    private void Start()
    {
        UpdateWeatherInterface();
    }

    public void GenerateWeather()
    {
        var delivery = FindAnyObjectByType<DeliveryManager>();
        int phase = delivery != null ? delivery.FaseAtual : 1;
        // Chuva rara no começo, aumentando gradualmente; treinamento sempre seco.
        float phaseChance = phase <= 1 ? .05f : phase == 2 ? .10f
            : phase == 3 ? .15f : phase == 4 ? .20f : .40f;
        float chance = TrainingSession.Active ? 0f : Mathf.Min(Mathf.Clamp01(rainChance), phaseChance);
        SetRain(Random.value < chance);

        if (isRaining)
        {
            Debug.Log("EVENTO: Está chovendo! Os veículos ficarão mais lentos.");
        }
        else
        {
            Debug.Log("Clima normal nesta entrega.");
        }
    }

    public void DemonstrateTrainingRain()
    {
        if (!TrainingSession.Active) return;
        SetRain(true);
        TrainingSession.Signal("weather.raining");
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
