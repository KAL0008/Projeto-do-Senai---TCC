using UnityEngine;
using UnityEngine.UI;

public static class UrbanLinkPalette
{
    public static readonly Color Lime = new Color32(178, 217, 37, 255);
    public static readonly Color DarkPurple = new Color32(41, 17, 140, 255);
    public static readonly Color Purple = new Color32(50, 15, 143, 255);
    public static readonly Color Cream = new Color32(254, 249, 240, 255);
    public static readonly Color SoftWhite = new Color32(249, 251, 254, 255);

    static Material surfaceMaterial;
    static Material gameplaySurfaceMaterial;
    public static Material GameplaySurfaceMaterial
    {
        get
        {
            if(gameplaySurfaceMaterial==null&&SurfaceMaterial!=null)
            {
                gameplaySurfaceMaterial=new Material(SurfaceMaterial){name="UrbanLink Gameplay Surfaces",hideFlags=HideFlags.HideAndDontSave};
                gameplaySurfaceMaterial.SetFloat("_UseOriginalColor",1);
            }
            return gameplaySurfaceMaterial;
        }
    }
    public static Material SurfaceMaterial => surfaceMaterial != null ? surfaceMaterial
        : surfaceMaterial = Resources.Load<Material>("Icons/UrbanLinkSurfacePalette");

    public static Color WithAlpha(Color color, float alpha)
    {
        color.a = alpha;
        return color;
    }

    // Selectable multiplies its Graphic's color by these values.
    public static ColorBlock ButtonStates(ColorBlock colors)
    {
        colors.normalColor = Color.white;
        colors.highlightedColor = WithAlpha(Color.white, .91f);
        colors.pressedColor = WithAlpha(Color.white, .75f);
        colors.selectedColor = WithAlpha(Color.white, .95f);
        colors.disabledColor = WithAlpha(Color.white, .52f);
        colors.colorMultiplier = 1;
        return colors;
    }
}
