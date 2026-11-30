using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Selects illustrated sprites only; does not draw or build icon geometry.
[RequireComponent(typeof(CanvasRenderer))]
public sealed class CenterIcon : Image
{
    public enum Kind { Person,Truck,Paper,Parcel,Clock,Coins,Leaf,Wallet,Gear,Help,Arrow,Check,Info,Bulb,Energy,Capacity,City,Pause,Warning,Camera,Home,Tick,Lock,Training,Pin,AlertTriangle,Exit }
    public Kind kind;
    public Sprite illustration;
    [SerializeField] bool keepIllustrationColors;
    public bool KeepsIllustrationColors => illustration != null && keepIllustrationColors;
    public void UseOriginalArtwork(Sprite artwork)
    {
        if (illustration == artwork && keepIllustrationColors) return;
        illustration = artwork;
        keepIllustrationColors = true;
        sprite = artwork;
        material = null;
    }
    public static readonly Color IconColor = UrbanLinkPalette.SoftWhite;
    public static readonly Color ActiveIconColor = UrbanLinkPalette.DarkPurple;
    static Material iconMaterial;
    public static Material MonochromeMaterial => iconMaterial != null ? iconMaterial
        : iconMaterial = Resources.Load<Material>("Icons/CenterIconMonochrome");
    static Dictionary<string, Sprite> artwork;
    static Dictionary<Kind,Sprite> coloredArtwork;
    static Material coloredMaterial;
    public static Material ColoredMaterial=>coloredMaterial!=null?coloredMaterial:coloredMaterial=Resources.Load<Material>("Icons/CenterIconColor");
    public static bool NeedsSolidContrast(Image image,Kind role)
    {
        if(role!=Kind.Arrow&&role!=Kind.Tick)return false;
        var foreground=image.color;var button=image.GetComponentInParent<Button>();
        Color fill=button!=null&&button.targetGraphic!=null?button.targetGraphic.color:Color.clear;
        return foreground.r<.4f&&foreground.g<.4f&&foreground.b<.65f
            ||fill.a>.5f&&fill.r>.45f&&fill.g>.65f&&fill.b<.45f;
    }
    public static Sprite GetColoredArtwork(Kind value, bool solidContrast = false)
    {
        if(value==Kind.Pause||value==Kind.AlertTriangle)return null;
        if(UrbanVisualTheme.Current==null||!UrbanVisualTheme.Current.colorfulInterfaceIcons)return null;
        if (solidContrast && value == Kind.Arrow) return SpriteArt.Get("menu-outlined-play");
        if (solidContrast && value == Kind.Tick) return SpriteArt.Get("icon-outlined-tick-dark");
        if(coloredArtwork==null){coloredArtwork=new Dictionary<Kind,Sprite>();foreach(var item in Resources.LoadAll<Sprite>("Icons/CenterIconsColor"))if(System.Enum.TryParse<Kind>(item.name,out var role))coloredArtwork[role]=item;}
        return coloredArtwork.TryGetValue(value,out var image)?image:null;
    }
    public Sprite ColorArtwork
    {
        get
        {
            if(KeepsIllustrationColors||UrbanVisualTheme.Current==null||!UrbanVisualTheme.Current.colorfulInterfaceIcons)return null;
            var role=kind;
            if(illustration!=null&&kind!=Kind.Parcel&&!System.Enum.TryParse<Kind>(illustration.name,out role))return null;
            return GetColoredArtwork(role, NeedsSolidContrast(this, role));
        }
    }
    HudParcelGraphic parcel;
    public override Texture mainTexture=>kind==Kind.Parcel&&!KeepsIllustrationColors&&ColorArtwork==null?Texture2D.whiteTexture:base.mainTexture;
    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        if(kind==Kind.Parcel&&!KeepsIllustrationColors&&ColorArtwork==null){mesh.Clear();return;}
        base.OnPopulateMesh(mesh);
    }
    public static Sprite GetArtwork(string name)
    {
        if (name == "Parcel" && UrbanVisualTheme.Current != null && UrbanVisualTheme.Current.parcelIcon != null)
            return UrbanVisualTheme.Current.parcelIcon;
        if (artwork == null)
        {
            artwork = new Dictionary<string, Sprite>();
            foreach (var item in Resources.LoadAll<Sprite>("Icons/CenterIcons")) artwork[item.name] = item;
        }
        return artwork.TryGetValue(name, out var result) ? result : null;
    }
    void LateUpdate()
    {
        if (KeepsIllustrationColors)
        {
            if (parcel != null) parcel.gameObject.SetActive(false);
            if (sprite != illustration) sprite = illustration;
            material = null;
            preserveAspect = true;
            raycastTarget = false;
            return;
        }
        if(kind==Kind.Parcel&&ColorArtwork==null)
        {
            if(parcel==null)
            {
                var go=new GameObject("EncomendaUrbanLink",typeof(RectTransform),typeof(HudParcelGraphic));go.layer=gameObject.layer;go.transform.SetParent(transform,false);
                parcel=go.GetComponent<HudParcelGraphic>();parcel.raycastTarget=false;var rect=parcel.rectTransform;rect.anchorMin=Vector2.one*.06f;rect.anchorMax=Vector2.one*.94f;rect.offsetMin=rect.offsetMax=Vector2.zero;
            }
            parcel.gameObject.SetActive(true);material=null;raycastTarget=false;return;
        }
        if(parcel!=null)parcel.gameObject.SetActive(false);
        var colored=ColorArtwork;
        if(colored!=null&&ColoredMaterial!=null)
        {
            if(sprite!=colored)sprite=colored;
            if(material!=ColoredMaterial)material=ColoredMaterial;
            preserveAspect=true;raycastTarget=false;return;
        }
        if(kind==Kind.Pause||kind==Kind.AlertTriangle||kind==Kind.Exit)
        {
            sprite=SpriteArt.Get(kind==Kind.Exit?"interface-exit":kind==Kind.Pause?"pause-outlined":"menu-8");
            material=null;
            color=Color.white;
            preserveAspect=true;
            raycastTarget=false;
            return;
        }
        _ = MonochromeMaterial;
        if (!(illustration != null && keepIllustrationColors) && iconMaterial != null && material != iconMaterial)
            material = iconMaterial;
        else if (illustration != null && keepIllustrationColors && iconMaterial != null && material == iconMaterial)
            material = null;
        var selected = illustration != null ? illustration : GetArtwork(kind.ToString());
        if (sprite != selected) sprite = selected;
        preserveAspect = true;
        raycastTarget = false;
    }
}
