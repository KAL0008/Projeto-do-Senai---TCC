using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Desenha as molduras no tamanho real do painel: cantos e bordas não são esticados.
[DefaultExecutionOrder(950), DisallowMultipleComponent]
public sealed class GameplayBackgroundSkin : MonoBehaviour
{
    CornerGameplayHud hud;
    GameplayTutorial tutorial;
    RouteInfoManager planner;
    VehicleWarnings warnings;
    RainStartNotice rain;
    GameplayShortcuts shortcuts;
    ManualVehicleController driver;
    OperationsAssistant assistant;
    Sprite serviceArtwork;
    Image routeTabIcon;
    void Start()
    {
        hud=GetComponent<CornerGameplayHud>();
        shortcuts=FindAnyObjectByType<GameplayShortcuts>();driver=FindAnyObjectByType<ManualVehicleController>();
        tutorial=FindAnyObjectByType<GameplayTutorial>();
        planner=FindAnyObjectByType<RouteInfoManager>();
        warnings=FindAnyObjectByType<VehicleWarnings>(FindObjectsInactive.Include);
        rain=FindAnyObjectByType<RainStartNotice>(FindObjectsInactive.Include);
        if(hud!=null)
        {
            if (hud.progressCard.TryGetComponent<Image>(out var progress))
            {
                progress.color = Color.white;
                progress.sprite = SpriteArt.Get("interface-hud");
                progress.type = Image.Type.Sliced;
            }
            Surface(hud.conditionCard,Amber);
            if(hud.toolRail!=null)
            {
                var rail = hud.toolRail.GetComponent<Image>() ?? hud.toolRail.gameObject.AddComponent<Image>();
                ApplyButtonArtwork(rail);
                rail.raycastTarget = false;
                foreach (var button in hud.toolRail.GetComponentsInChildren<Button>(true))
                {
                    ButtonSurface(button, Cyan);
                    var artwork = button.name switch
                    {
                        "LocalizarVeiculo" => CenterIcon.GetColoredArtwork(CenterIcon.Kind.Pin),
                        "VerCidade" => CenterIcon.GetColoredArtwork(CenterIcon.Kind.City),
                        "DesenharRota" => SpriteArt.Get("route-pencil-icon"),
                        _ => null
                    };
                    SetIcon(button, artwork);
                }
            }
            ButtonSurface(hud.collapseTools,Cyan);
            var chevron = SetIcon(hud.collapseTools, UrbanVisualTheme.Current?.routeArrow);
            if (chevron != null)
            {
                Box(chevron.rectTransform, .24f, .24f, .52f, .52f);
                var label = hud.collapseTools.GetComponentInChildren<TMP_Text>(true);
                if (label != null) label.enabled = false;
                hud.SetToolsToggleIcon(chevron);
            }
        }
        ConfigureModeButton();
        if (shortcuts != null)
        {
            SetIcon(shortcuts.centerActionButton, CenterIcon.GetColoredArtwork(CenterIcon.Kind.Home));
            SetIcon(shortcuts.routeActionButton, CenterIcon.GetColoredArtwork(CenterIcon.Kind.Arrow));
        }
        if (driver != null) SetIcon(driver.deliverButton, CenterIcon.GetColoredArtwork(CenterIcon.Kind.Parcel));
        if(tutorial!=null)SetHelpButton(tutorial.helpButton);
        assistant=FindAnyObjectByType<OperationsAssistant>();
        if(assistant!=null)SetHelpButton(assistant.helpButton);
        var pause=FindAnyObjectByType<GameplayPause>();
        if(pause!=null)foreach(var button in FindObjectsByType<Button>(FindObjectsInactive.Include))
            if(pause.IsPauseControl(button))ButtonSurface(button,Color.white);
        if(planner!=null)
        {
            Surface(planner.planningPanel!=null?planner.planningPanel.transform:null,Cyan);
            ButtonSurface(planner.PlannerToggle,Cyan);
            routeTabIcon = SetIcon(planner.PlannerToggle, CenterIcon.GetColoredArtwork(CenterIcon.Kind.Paper));
            if (routeTabIcon != null) Box(routeTabIcon.rectTransform, .27f, .43f, .46f, .47f);
            if (planner.planningPanel != null)
                foreach (var button in planner.planningPanel.GetComponentsInChildren<Button>(true)) ButtonSurface(button, Cyan);
        }
        var sketch = hud != null && hud.grid != null ? hud.grid.RouteSketch : null;
        if (sketch != null && sketch.toolbar != null)
            foreach (var button in sketch.toolbar.GetComponentsInChildren<Button>(true)) ButtonSurface(button, Cyan);
        var navigation=hud!=null&&hud.grid!=null?hud.grid.Navigation:null;
        if(navigation!=null)
        {
            var protectedAreas=new List<RectTransform>(navigation.interfaceAreas??System.Array.Empty<RectTransform>());
            void Protect(Transform area){if(area is RectTransform rect&&!protectedAreas.Contains(rect))protectedAreas.Add(rect);}
            if(hud.offscreenButton!=null)Protect(hud.offscreenButton.transform);
            if(planner!=null&&planner.PlannerToggle!=null)Protect(planner.PlannerToggle.transform);
            if(tutorial!=null&&tutorial.guidancePanel!=null)Protect(tutorial.guidancePanel.transform);
            if (sketch != null && sketch.toolbar != null) Protect(sketch.toolbar.transform);
            navigation.interfaceAreas=protectedAreas.ToArray();
        }
    }
    static void SetHelpButton(Button button)
    {
        ButtonSurface(button, Cyan);
        SetIcon(button, CenterIcon.GetColoredArtwork(CenterIcon.Kind.Help));
    }

    static Image SetIcon(Button button, Sprite sprite)
    {
        if (button == null || sprite == null) return null;
        var icon = button.GetComponentInChildren<CenterIcon>(true) as Image;
        if (icon == null)
            foreach (var image in button.GetComponentsInChildren<Image>(true))
            {
                if (image == button.targetGraphic || image.transform == button.transform ||
                    image.name == "RespostaDoBotão" || image.sprite == null) continue;
                icon = image;
                break;
            }
        if (icon == null)
        {
            var obj = new GameObject("Ícone", typeof(RectTransform), typeof(Image));
            obj.layer = button.gameObject.layer;
            obj.transform.SetParent(button.transform, false);
            icon = obj.GetComponent<Image>();
            Box(icon.rectTransform, .22f, .22f, .56f, .56f);
        }
        if (icon is CenterIcon centerIcon) centerIcon.UseOriginalArtwork(sprite);
        else if (icon.sprite != sprite) icon.sprite = sprite;
        icon.enabled = true;
        icon.color = Color.white;
        icon.material = null;
        icon.preserveAspect = true;
        icon.raycastTarget = false;
        return icon;
    }
    void ConfigureModeButton()
    {
        if (driver == null || driver.modeButton == null) return;
        var button = driver.modeButton;
        var rect = (RectTransform)button.transform;
        Box(rect, .23f, .024f, .54f, .074f);
        ButtonSurface(button, Cyan);
        Label(driver.modeLabel, .04f, .10f, .92f, .80f, 21);
        if (driver.modeLabel != null) driver.modeLabel.alignment = TextAlignmentOptions.Center;
    }
    public static readonly Color Lime=new Color32(180,218,44,255);
    public static readonly Color Cyan=new Color32(126,210,229,255);
    public static readonly Color Amber=new Color32(255,191,91,255);
    public static readonly Color Red=new Color32(247,116,116,255);
    public static GameplaySurface Surface(Transform target,Color accent,bool circle=false)
    {
        if(target==null)return null;
        var old=target.GetComponent<Image>();if(old!=null)old.color=Color.clear;
        else foreach(var image in target.GetComponentsInChildren<Image>(true))
        {
            if(image.transform.parent!=target)continue;
            var r=image.rectTransform;
            if(r.anchorMax.x-r.anchorMin.x>.8f&&r.anchorMax.y-r.anchorMin.y>.7f)image.color=Color.clear;
        }
        var child=target.Find("FundoIlustrado");
        if(child==null){var go=new GameObject("FundoIlustrado",typeof(RectTransform));go.layer=target.gameObject.layer;child=go.transform;child.SetParent(target,false);child.SetAsFirstSibling();}
        var unwanted=child.GetComponent<Image>();if(unwanted!=null)Destroy(unwanted);
        var frame=child.GetComponent<GameplaySurface>();if(frame==null)frame=child.gameObject.AddComponent<GameplaySurface>();
        var rect=(RectTransform)child;rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;
        frame.raycastTarget=false;frame.SetAccent(accent,circle);return frame;
    }
    internal const string PrimaryButtonArtwork = "surface-p-14-1.1-CDF03CFFCDF03CFFCDF03CFF";

    static void ApplyButtonArtwork(Image image, bool primary = false)
    {
        var sprite = SpriteArt.Get(primary ? PrimaryButtonArtwork : "interface-hud");
        if (sprite == null) return;
        if (image.TryGetComponent<UrbanButtonBackground>(out var styled) && styled.enabled) styled.enabled = false;
        if (image.material != image.defaultMaterial) image.material = null;
        if (image.sprite != sprite) image.sprite = sprite;
        if (image.overrideSprite != sprite) image.overrideSprite = null;
        if (image.type != Image.Type.Sliced) image.type = Image.Type.Sliced;
        if (image.color != Color.white) image.color = Color.white;
    }

    internal static void ButtonSurface(Button button, Color accent, bool primary = false)
    {
        if(button==null)return;
        if (button.targetGraphic is not Image image) return;
        ApplyButtonArtwork(image, primary);
        button.GetComponent<UrbanButtonStyle>()?.PreserveSurfaceArtwork();
        var colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = Color.Lerp(Color.white, accent, primary ? .10f : .26f);
        colors.selectedColor = colors.highlightedColor;
        colors.pressedColor = Color.Lerp(Color.white, accent, primary ? .16f : .46f);
        colors.disabledColor = new Color(.69f, .67f, .74f, 1f);
        colors.colorMultiplier = 1f;
        button.colors = colors;
        button.transition = Selectable.Transition.ColorTint;
    }
    static void Box(RectTransform rect,float x,float y,float w,float h)
    {rect.anchorMin=new Vector2(x,y);rect.anchorMax=new Vector2(x+w,y+h);rect.offsetMin=rect.offsetMax=Vector2.zero;}
    static void Label(TMP_Text label,float x,float y,float w,float h,float max=22)
    {
        if(label==null)return;Box(label.rectTransform,x,y,w,h);label.margin=Vector4.zero;
        label.enableAutoSizing=true;label.fontSizeMin=16;label.fontSizeMax=max;label.alignment=TextAlignmentOptions.MidlineLeft;
    }
    static void NoticeArt(Transform target,GameplayNoticeIllustration.NoticeKind kind,string key,bool visible)
    {
        var child=target.Find("IlustracaoDoAviso");
        if(child==null){var go=new GameObject("IlustracaoDoAviso",typeof(RectTransform),typeof(GameplayNoticeIllustration));go.layer=target.gameObject.layer;child=go.transform;child.SetParent(target,false);}
        Box((RectTransform)child,.032f,.16f,.075f,.68f);
        child.GetComponent<GameplayNoticeIllustration>().Configure(kind,key,visible);
    }
    void ActionSurface(Button button,Color accent)
    {
        if(button==null)return;ButtonSurface(button,accent);
        var label=button.GetComponentInChildren<TMP_Text>(true);bool icon=false;
        foreach(var image in button.GetComponentsInChildren<Image>(true))
        {
            if(image==button.targetGraphic||image.name=="RespostaDoBotão"||image.sprite==null)continue;
            image.color=Color.white;Box(image.rectTransform,.045f,.20f,.115f,.60f);image.preserveAspect=true;icon=true;
        }
        Label(label,icon?.19f:.06f,.20f,icon?.75f:.88f,.60f,22);
        if(label!=null)label.color=button.interactable?UrbanLinkPalette.SoftWhite:new Color32(168,161,186,255);
    }
    void LateUpdate()
    {
        if(shortcuts!=null)
        {
            if (hud != null && hud.grid != null && shortcuts.ServiceActionButton != null)
            {
                var theme = UrbanVisualTheme.Current;
                if (theme != null)
                {
                    bool electrical = hud.grid.vehicleManager != null &&
                        hud.grid.vehicleManager.currentVehicle == VehicleManager.VehicleType.ElectricVan;
                    var artwork = hud.grid.IsAtWorkshop() ? theme.maintenanceIcon : electrical ? theme.batteryIcon : theme.fuelIcon;
                    if (serviceArtwork != artwork)
                    {
                        SetIcon(shortcuts.ServiceActionButton, artwork);
                        serviceArtwork = artwork;
                    }
                }
            }
            ActionSurface(shortcuts.centerActionButton,Lime);ActionSurface(shortcuts.routeActionButton,Lime);
            ActionSurface(shortcuts.ServiceActionButton,hud!=null&&hud.grid!=null&&hud.grid.IsAtWorkshop()?Amber:Cyan);
        }
        if(driver!=null)ActionSurface(driver.deliverButton,Lime);
        if(hud!=null)
        {
            ActionSurface(hud.offscreenButton,Lime);
            var help=assistant!=null&&assistant.helpButton!=null?assistant.helpButton:tutorial!=null?tutorial.helpButton:null;
            hud.PositionLocator(help!=null?(RectTransform)help.transform:null);
        }
        if(hud!=null&&hud.grid!=null)
        {
            var dm=hud.grid.deliveryManager;bool cargo=dm.HasActiveDelivery();
            Label(dm.deliveriesText,.24f,cargo?.66f:.51f,.67f,cargo?.23f:.32f,24);
                        if(hud.parcelIcon!=null)
            {
                var rect=hud.parcelIcon.rectTransform;
                rect.anchorMin=rect.anchorMax=new Vector2(.135f,cargo?.775f:.67f);
                rect.anchoredPosition=Vector2.zero;rect.sizeDelta=Vector2.one*30;
            }
            if(cargo){Label(dm.timerText,.24f,.39f,.67f,.22f,22);Box(hud.clockIcon.rectTransform,.08f,.40f,.11f,.20f);}
            if(dm.moneyManager!=null)Label(dm.moneyManager.moneyText,.24f,.08f,.67f,cargo?.24f:.36f,23);
            if(hud.toolRail!=null)
            {
                foreach(var b in hud.toolRail.GetComponentsInChildren<Button>(true))
                {
                    // CornerGameplayHud lays out only the tools currently available.
                    // Keep its fixed button heights when the rail loses a row.
                    b.GetComponent<UrbanButtonStyle>()?.PreserveSurfaceArtwork();
                    Label(b.GetComponentInChildren<TMP_Text>(true),.26f,.12f,.67f,.76f,20);
                }
            }
        }
        if(tutorial!=null&&tutorial.guidancePanel!=null)
        {
            var dm=tutorial.deliveryManager;
            bool notice=dm!=null&&!string.IsNullOrEmpty(dm.OperationNotice);
            string message=notice?dm.OperationNotice.ToLowerInvariant():"";
            bool fine=notice && dm.IsPenaltyNotice;
            Color accent=fine?Red:dm!=null&&dm.IsRouteBlockedNotice?Amber:Lime;
            Surface(tutorial.guidancePanel.transform,accent);
            var icon=tutorial.guidancePanel.transform.Find("Ícone do aviso");bool hasIcon=icon!=null&&icon.gameObject.activeSelf;
            NoticeArt(tutorial.guidancePanel.transform,GameplayNoticeIllustration.NoticeKind.Fine,message,fine);
            if(fine&&icon!=null)icon.gameObject.SetActive(false);
            hasIcon|=fine;
            Label(tutorial.guidanceText,fine?.12f:hasIcon?.09f:.035f,.18f,fine?.84f:hasIcon?.87f:.93f,.64f,22);
        }
        if(planner!=null)
        {
            planner.LayoutPlanningControls();
            if (routeTabIcon != null)
            {
                bool open = planner.IsPlannerOpen;
                routeTabIcon.enabled = !open;
                var caption = planner.PlannerToggle.GetComponentInChildren<TMP_Text>(true);
                Label(caption, .10f, open ? .14f : .08f, .80f, open ? .72f : .34f, 20);
                if (caption != null)
                {
                    caption.text = open ? "Fechar" : "Rota";
                    caption.alignment = TextAlignmentOptions.Center;
                }
            }
        }
        if(warnings!=null&&warnings.warningPanel!=null)
        {
            string text=warnings.warningText!=null?warnings.warningText.text.ToLowerInvariant():"";
            Color accent=text.Contains("crít")||text.Contains("parado")?Red:text.Contains("bateria")||text.Contains("combustível")?Cyan:Amber;
            Box((RectTransform)warnings.warningPanel.transform,.29f,.72f,.42f,.10f);
            Surface(warnings.warningPanel.transform,accent);
            Label(warnings.warningText,.14f,.17f,.81f,.66f,20);
        }
                if(rain!=null&&rain.banner!=null)
        {
            Box((RectTransform)rain.banner.transform,.29f,.72f,.42f,.10f);
                        Surface(rain.banner.transform,Cyan);
            foreach(var image in rain.banner.GetComponentsInChildren<Image>(true))
                if (image is not GameplayNoticeIllustration) image.color=Color.clear;
            NoticeArt(rain.banner.transform,GameplayNoticeIllustration.NoticeKind.Rain,rain.message.text,rain.banner.alpha>.01f);
            Label(rain.message,.14f,.14f,.81f,.36f,20);
            foreach(var label in rain.banner.GetComponentsInChildren<TMP_Text>(true))
                if(label!=rain.message){Label(label,.14f,.54f,.81f,.30f,20);label.color=Cyan;}
        }
    }
}









