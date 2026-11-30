using UnityEngine;using UnityEngine.UI;
public sealed class UrbanMenuGraphic : Image {
    public enum Kind { Gradient, Play, Continue, Settings, Credits, Exit, Training, Route, Roof }
    public Kind kind;
    public Color rightColor = new Color(0, 0, 0, 0);
    [SerializeField] Sprite customSprite;
    [SerializeField] bool useAuthoredColors;

    public void UseAuthoredArtwork(Sprite artwork)
    {
        customSprite = artwork;
        useAuthoredColors = artwork != null;
        if (!useAuthoredColors) return;
        sprite = artwork;
        material = null;
        color = Color.white;
        preserveAspect = true;
        raycastTarget = false;
    }

    void LateUpdate()
    {
        if (useAuthoredColors && customSprite != null) return;
        if(kind!=Kind.Gradient)
        {
            var role=kind==Kind.Settings?CenterIcon.Kind.Gear:kind==Kind.Credits?CenterIcon.Kind.Info:kind==Kind.Training?CenterIcon.Kind.Training:kind==Kind.Route?CenterIcon.Kind.Pin:kind==Kind.Roof?CenterIcon.Kind.Home:CenterIcon.Kind.Arrow;
            var colored=CenterIcon.GetColoredArtwork(role,CenterIcon.NeedsSolidContrast(this,role));
            if(colored!=null&&CenterIcon.ColoredMaterial!=null){if(sprite!=colored)sprite=colored;material=CenterIcon.ColoredMaterial;preserveAspect=true;raycastTarget=false;return;}
        }
        var art = customSprite;
        if (art == null)
            art = kind == Kind.Route ? CenterIcon.GetArtwork(nameof(CenterIcon.Kind.Pin))
                : SpriteArt.Get("menu-" + (int)kind);
        if (sprite != art) sprite = art;
        if (customSprite == null && (kind == Kind.Training || kind == Kind.Roof))
            material = null; // These PNGs include their black outline.
        else if (kind != Kind.Gradient && CenterIcon.MonochromeMaterial != null && material != CenterIcon.MonochromeMaterial)
            material = CenterIcon.MonochromeMaterial;
        preserveAspect = kind != Kind.Gradient;
        raycastTarget = false;
    }
}
