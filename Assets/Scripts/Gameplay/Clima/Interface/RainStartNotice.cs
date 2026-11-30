using TMPro;
using UnityEngine;

public sealed class RainStartNotice : MonoBehaviour
{
    public WeatherManager weather;
    public GridManager grid;
    public VehicleWarnings warnings;
    public CanvasGroup banner;
    public TMP_Text message;
    [SerializeField] TMP_Text title;
    public float duration=4f;
    bool pending;
    bool ending;
    float remaining;
    public bool IsVisible => banner != null && banner.alpha > 0f;
    void OnEnable(){if(weather!=null){weather.WeatherChanged+=OnWeatherChanged;pending=weather.IsRaining();ending=false;remaining=0f;}}
    void OnDisable(){if(weather!=null)weather.WeatherChanged-=OnWeatherChanged;if(banner!=null)banner.alpha=0;}
    void OnWeatherChanged(bool raining)
    {
        ending = !raining;
        pending = raining || (grid != null && grid.deliveryManager != null && grid.deliveryManager.HasActiveDelivery());
        remaining = 0f;
    }
    void Update()
    {
        bool available=grid!=null&&grid.HasMap&&grid.deliveryManager.HasPhaseStarted()
            &&!grid.deliveryManager.IsPhaseCompleted()&&Time.timeScale>0&&!GameOptions.BlocksInput
            &&grid.Navigation!=null&&grid.Navigation.CanNavigate;
        var dm=grid!=null?grid.deliveryManager:null;
        bool occupied=dm!=null&&!string.IsNullOrEmpty(dm.OperationNotice)||warnings!=null&&warnings.warningPanel!=null&&warnings.warningPanel.activeInHierarchy;
        if(pending&&available&&!occupied)
        {
            pending=false;remaining=duration;
            int reduction=Mathf.RoundToInt((1-weather.GetSpeedMultiplier())*100);
            if (title != null)
            {
                title.color = new Color32(146, 218, 255, 255);
                title.text = ending ? "CHUVA PASSOU" : "CHUVA COMEÇOU";
            }
            message.text = ending ? (title != null ? "Velocidade normal." : "Chuva passou. Velocidade normal.")
                : reduction > 0 ? "Velocidade reduzida em " + reduction + "%. Confira o tempo em Rota."
                : "Atenção ao dirigir na chuva.";
        }
        bool visible=available&&!occupied&&remaining>0;
        if(visible)remaining=Mathf.Max(0,remaining-Time.deltaTime);
        float fade=GamePreferences.ReducedEffects?1:Mathf.Clamp01(Mathf.Min(duration-remaining,remaining)/.2f);
        banner.alpha=visible?fade:0;banner.interactable=banner.blocksRaycasts=false;
    }
}
