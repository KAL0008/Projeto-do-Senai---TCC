using UnityEngine;
using UnityEngine.UI;

// Authored scene layout. Only contextual visibility changes during play.
[DefaultExecutionOrder(500)]
public sealed class CompactGameplayHud : MonoBehaviour
{
    public GridManager grid;
    public GameplayShortcuts shortcuts;
    public GameplayTutorial tutorial;
    public ManualVehicleController driver;
    public CanvasGroup surface, guidance;
    public VehicleWarnings warnings;
    public CanvasGroup centerAction;
    public CanvasGroup mapCommands;
    public bool minimalLayout;
    RainStartNotice rainNotice;
    void Start() => rainNotice = FindAnyObjectByType<RainStartNotice>();

    void LateUpdate()
    {
        bool visible=grid!=null&&grid.Navigation!=null&&grid.Navigation.CanNavigate;
        surface.alpha=visible?1:0;surface.interactable=surface.blocksRaycasts=visible;
        if(tutorial!=null&&tutorial.helpButton!=null)tutorial.helpButton.gameObject.SetActive(false);
        if(mapCommands!=null){mapCommands.alpha=visible?1:0;mapCommands.interactable=mapCommands.blocksRaycasts=visible;}
        if(minimalLayout&&grid!=null&&grid.deliveryManager!=null)
        {
            grid.deliveryManager.timerText.gameObject.SetActive(grid.deliveryManager.HasActiveDelivery());
            if(grid.weatherManager!=null)
            {
                grid.weatherManager.weatherText.gameObject.SetActive(false);
                if(grid.weatherManager.sunIcon!=null)grid.weatherManager.sunIcon.SetActive(false);
                if(grid.weatherManager.rainIcon!=null)grid.weatherManager.rainIcon.SetActive(false);
                if(grid.weatherManager.weatherEffectText!=null)grid.weatherManager.weatherEffectText.gameObject.SetActive(false);
            }
        }
        if(driver!=null&&driver.hint!=null)driver.hint.gameObject.SetActive(false);
        if(grid!=null&&grid.Navigation!=null&&grid.Navigation.navigationHint!=null)grid.Navigation.navigationHint.gameObject.SetActive(false);
        if(grid!=null&&grid.vehicleManager!=null)
        {
            var type=grid.vehicleManager.currentVehicle;
            if(grid.maintenanceManager!=null&&grid.maintenanceManager.GetWearPercentage(type)<30)grid.maintenanceManager.conditionText.color=UrbanLinkPalette.SoftWhite;
            if(grid.fuelManager!=null&&grid.fuelManager.fuelText!=null&&grid.fuelManager.GetPercentage(type)>25)grid.fuelManager.fuelText.color=UrbanLinkPalette.SoftWhite;
            if(!grid.deliveryManager.HasActiveDelivery())grid.deliveryManager.timerText.color=UrbanLinkPalette.SoftWhite;
            else grid.deliveryManager.timerText.color=grid.deliveryManager.IsTimeExpired()?new Color32(255,92,92,255):UrbanLinkPalette.Lime;
        }
        if(driver!=null&&driver.deliverButton!=null)driver.deliverButton.targetGraphic.color=UrbanLinkPalette.Lime;
        if(shortcuts==null)return;
        bool handing=driver!=null&&driver.deliverButton!=null&&driver.deliverButton.gameObject.activeSelf;
        bool route=shortcuts.routeActionButton!=null&&shortcuts.routeActionButton.gameObject.activeSelf;
        if(driver!=null&&driver.ManualEnabled&&route){shortcuts.routeActionButton.gameObject.SetActive(false);route=false;}
        if(centerAction!=null){centerAction.alpha=handing||route?0:1;centerAction.interactable=centerAction.blocksRaycasts=!handing&&!route;}
        var service=shortcuts.ServiceActionButton;
        if(service!=null&&service.gameObject.activeSelf)
        {
            var group=service.GetComponent<CanvasGroup>();if(group==null)group=service.gameObject.AddComponent<CanvasGroup>();
            group.alpha=handing||route?0:1;group.interactable=group.blocksRaycasts=!handing&&!route;
        }
        if(guidance!=null)
        {
            var delivery = grid != null ? grid.deliveryManager : null;
            bool notice = delivery != null && !string.IsNullOrEmpty(delivery.OperationNotice)
                && (!grid.IsMoving() || delivery.IsDeliveryNotice || delivery.IsServiceNotice || delivery.IsPenaltyNotice);
            bool phaseGuidance = delivery != null && !TrainingSession.Active && !delivery.IsFreePlay
                && (!grid.IsMoving() || grid.IsWaitingForTraffic || grid.IsConfirmingDelivery || delivery.IsTimeExpired());
            bool warning = warnings != null && warnings.warningPanel != null && warnings.warningPanel.activeSelf;
            bool rain = rainNotice != null && rainNotice.IsVisible;
            float target = (notice || phaseGuidance) && !warning && !rain ? 1f : 0f;
            guidance.alpha = GamePreferences.ReducedEffects || warning || rain ? target :
                Mathf.MoveTowards(guidance.alpha, target, Time.unscaledDeltaTime * 9f);
            guidance.interactable=guidance.blocksRaycasts=false;
        }
    }
}
