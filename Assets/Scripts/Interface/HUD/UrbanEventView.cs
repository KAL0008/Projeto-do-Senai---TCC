using TMPro;
using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

// A separate, nonblocking card leaves fines, critical warnings and rain notices readable.
[DefaultExecutionOrder(990),DisallowMultipleComponent]
public sealed class UrbanEventView : MonoBehaviour
{
    UrbanEventDirector director;
    DeliveryManager delivery;
    CornerGameplayHud hud;
    RectTransform root;
    CanvasGroup group;
    TMP_Text title,body,footer;
    CenterIcon icon;
    GameplayNoticeIllustration rain;
    GameplaySurface surface;
    MapNavigation navigation;
    Button accept,decline,locate;
    UrbanEventKind shown;
    void Awake(){director=GetComponent<UrbanEventDirector>();delivery=GetComponent<DeliveryManager>();}
    void Create()
    {
        hud=FindAnyObjectByType<CornerGameplayHud>();
        if(hud==null||hud.progressCard==null)return;
        root=new GameObject("Evento urbano",typeof(RectTransform),typeof(CanvasGroup),typeof(GameplaySurface)).GetComponent<RectTransform>();
        root.gameObject.layer=hud.progressCard.gameObject.layer;root.SetParent(hud.progressCard.parent,false);
        root.anchorMin=root.anchorMax=new Vector2(0,1);root.pivot=new Vector2(0,1);
        surface=root.GetComponent<GameplaySurface>();surface.raycastTarget=true;
        group=root.GetComponent<CanvasGroup>();group.alpha=0;group.interactable=group.blocksRaycasts=false;
        navigation=delivery.gridManager.Navigation;
        if(navigation!=null)
        {
            var areas=new List<RectTransform>(navigation.interfaceAreas??System.Array.Empty<RectTransform>());
            areas.Add(root);navigation.interfaceAreas=areas.ToArray();
        }
        icon=Child<CenterIcon>("Símbolo");icon.raycastTarget=false;icon.color=UrbanLinkPalette.SoftWhite;
        rain=Child<GameplayNoticeIllustration>("Chuva");rain.raycastTarget=false;
        title=Text("Título",UrbanTypography.Role.Subtitle,18);
        body=Text("Efeito",UrbanTypography.Role.Body,17);
        footer=Text("Duração",UrbanTypography.Role.Body,15);
        footer.color=new Color32(190,181,212,255);
        accept=Action("Aceitar",()=>director.Roadside.AcceptPickup());decline=Action("Recusar",()=>director.Roadside.DeclinePickup());locate=Action("Ver no mapa",()=>director.Roadside.Locate());
    }
    Button Action(string caption,UnityEngine.Events.UnityAction action)
    {
        var image=Child<Image>(caption);image.sprite=UrbanVisualTheme.Current.buttonSurface;image.type=Image.Type.Sliced;image.color=UrbanLinkPalette.Purple;
        var button=image.gameObject.AddComponent<Button>();button.targetGraphic=image;button.onClick.AddListener(action);
        var text=new GameObject("Texto",typeof(RectTransform),typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
        text.transform.SetParent(button.transform,false);text.rectTransform.anchorMin=Vector2.zero;text.rectTransform.anchorMax=Vector2.one;text.rectTransform.offsetMin=text.rectTransform.offsetMax=Vector2.zero;
        UrbanTypography.Apply(text,UrbanTypography.Role.Subtitle);text.fontSize=17;text.alignment=TextAlignmentOptions.Center;text.color=UrbanLinkPalette.SoftWhite;text.text=caption;text.raycastTarget=false;
        UrbanButtonStyle.Apply(button);return button;
    }
    T Child<T>(string name) where T:Component
    {
        var go=new GameObject(name,typeof(RectTransform));go.layer=root.gameObject.layer;go.transform.SetParent(root,false);return go.AddComponent<T>();
    }
    TMP_Text Text(string name,UrbanTypography.Role role,float size)
    {
        var text=Child<TextMeshProUGUI>(name);UrbanTypography.Apply(text,role);text.fontSize=size;
        text.color=UrbanLinkPalette.SoftWhite;text.alignment=TextAlignmentOptions.TopLeft;text.raycastTarget=false;
        text.textWrappingMode=TextWrappingModes.Normal;return text;
    }
    static void Place(RectTransform rect,float x,float y,float width,float height)
    {
        rect.anchorMin=rect.anchorMax=new Vector2(0,1);rect.pivot=new Vector2(0,1);
        rect.anchoredPosition=new Vector2(x,-y);rect.sizeDelta=new Vector2(width,height);
    }
    void LateUpdate()
    {
        bool visible=director!=null&&director.HasActiveEvent&&delivery!=null&&delivery.gridManager!=null
            &&delivery.gridManager.Navigation!=null&&delivery.gridManager.Navigation.CanNavigate
            &&!GameOptions.BlocksInput&&!delivery.gridManager.DrawingRoute;
        if(root==null){if(!visible)return;Create();if(root==null)return;}
        if(!visible){group.alpha=0;group.blocksRaycasts=false;return;}
        group.blocksRaycasts=true;
        group.interactable=true;
        bool expanded=director.Age<7;
        var parent=(RectTransform)root.parent;
        var bounds=RectTransformUtility.CalculateRelativeRectTransformBounds(parent,hud.progressCard);
        bool roadside=director.Roadside!=null&&director.Roadside.Cell!=null;
        bool offered=roadside&&director.Roadside.PickupOffered;
        float width=Mathf.Clamp(bounds.size.x,300,360),height=(expanded?202:138)+(roadside?48:0);
        float rainOffset=delivery.gridManager.weatherManager!=null&&delivery.gridManager.weatherManager.IsRaining()?48:12;
        root.anchoredPosition=new Vector2(bounds.min.x-parent.rect.xMin,-(parent.rect.yMax-bounds.min.y+rainOffset));
        root.sizeDelta=new Vector2(width,height);
        bool wet=director.ActiveKind==UrbanEventKind.PassingRain;
        Color accent=wet?GameplayBackgroundSkin.Cyan:director.ActiveKind==UrbanEventKind.CarAccident?GameplayBackgroundSkin.Red:director.ActiveKind==UrbanEventKind.RushHour||director.Roadside.HasRoadBlock?GameplayBackgroundSkin.Amber:GameplayBackgroundSkin.Lime;
        surface.SetAccent(accent,false);
        if(shown!=director.ActiveKind)
        {
            shown=director.ActiveKind;
            icon.kind=shown==UrbanEventKind.PunctualityBonus?CenterIcon.Kind.Coins:shown==UrbanEventKind.FlexibleCustomer?CenterIcon.Kind.Clock
                :shown==UrbanEventKind.RushHour||shown==UrbanEventKind.UnloadingTruck?CenterIcon.Kind.Truck:shown==UrbanEventKind.OptionalPickup?CenterIcon.Kind.Parcel
                :shown==UrbanEventKind.EmergencyWorks||shown==UrbanEventKind.CarAccident?CenterIcon.Kind.Warning:CenterIcon.Kind.City;
        }
        icon.enabled=!wet;icon.gameObject.SetActive(!wet);
        rain.Configure(GameplayNoticeIllustration.NoticeKind.Rain,director.Title,wet);
        Place(icon.rectTransform,16,16,34,34);Place(rain.rectTransform,16,16,34,34);
        Place(title.rectTransform,62,16,width-78,42);title.text=director.Title;title.color=accent;
        title.enableAutoSizing=true;title.fontSizeMin=15;title.fontSizeMax=18;
        Place(body.rectTransform,16,expanded?64:60,width-32,expanded?102:42);
        body.text=expanded?director.Description:director.CompactDescription;
        Place(footer.rectTransform,16,height-(roadside?73:25),width-32,20);
        footer.text=director.RemainingSeconds>0?"Efeito restante: "+Mathf.CeilToInt(director.RemainingSeconds)+" s"
            :shown==UrbanEventKind.PunctualityBonus?"Válido para a próxima entrega":"Válido nesta carga";
        if(shown==UrbanEventKind.OptionalPickup&&director.Roadside.PickupAccepted)footer.text="1 espaço reservado até o Centro";
        accept.gameObject.SetActive(offered);decline.gameObject.SetActive(offered);locate.gameObject.SetActive(roadside&&!offered);
        Place((RectTransform)accept.transform,16,height-49,(width-42)*.5f,34);
        Place((RectTransform)decline.transform,width*.5f+5,height-49,(width-42)*.5f,34);
        Place((RectTransform)locate.transform,16,height-49,width-32,34);
        float fade=GamePreferences.ReducedEffects?1:Mathf.Clamp01(director.Age/.2f);
        group.alpha=fade;root.localScale=Vector3.one*(GamePreferences.ReducedEffects?1:Mathf.Lerp(.98f,1,fade));
    }
    void OnDestroy()
    {
        if(navigation!=null&&navigation.interfaceAreas!=null)
        {
            var areas=new List<RectTransform>(navigation.interfaceAreas);
            areas.RemoveAll(area=>area==null||area==root);navigation.interfaceAreas=areas.ToArray();
        }
        if(root!=null)Destroy(root.gameObject);
    }
}
