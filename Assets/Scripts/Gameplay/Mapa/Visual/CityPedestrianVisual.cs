using UnityEngine;
using UnityEngine.UI;

// Atlas por pessoa: 4 direções x 8 quadros para Walk, Idle e Wait.
public static class CityPedestrianVisual
{
    const int ModernPeople = 6;
    const int ModernCellSize = 64;
    const int ModernFramesPerDirection = 9;
    static readonly System.Lazy<Sprite[]> modernFrames = new System.Lazy<Sprite[]>(LoadModernFrames);

    public static bool HasModernCitizens => modernFrames.Value != null;

    static Sprite[] LoadModernFrames()
    {
        var texture = Resources.Load<Texture2D>("SpriteArt/ModernCitizens");
        if (texture == null || texture.width != 1024 || texture.height != 2048)
            return null;

        var frames = new Sprite[ModernPeople * 4 * ModernFramesPerDirection];
        for (int row = 0; row < ModernPeople * 4; row++)
        for (int column = 0; column < ModernFramesPerDirection; column++)
        {
            var rect = new Rect(column * ModernCellSize, texture.height - (row + 1) * ModernCellSize,
                ModernCellSize, ModernCellSize);
            frames[row * ModernFramesPerDirection + column] = Sprite.Create(texture, rect,
                new Vector2(.5f, 4f / 128f), 100f, 0, SpriteMeshType.FullRect);
        }
        return frames;
    }

    public const int FramesPerPerson=96;
    const int TinyFramesPerDirection = 8;
    const int TinyFramesPerPerson = 4 * TinyFramesPerDirection;
    const int TinyPeople = 45;
    public static bool HasTinyNeighbours => UrbanVisualTheme.Current != null
        && UrbanVisualTheme.Current.useTinyNeighboursPedestrians
        && UrbanVisualTheme.Current.tinyNeighboursPedestrianFrames?.Length == TinyPeople * TinyFramesPerPerson;
    public static bool HasDirectional=>UrbanVisualTheme.Current!=null&&UrbanVisualTheme.Current.pedestrianDirectionalFrames!=null&&UrbanVisualTheme.Current.pedestrianDirectionalFrames.Length==6*FramesPerPerson;
    public static bool Available=>HasModernCitizens||HasTinyNeighbours||HasDirectional||(UrbanVisualTheme.Current!=null&&UrbanVisualTheme.Current.pedestrianFrames!=null&&UrbanVisualTheme.Current.pedestrianFrames.Length==16);
    public static int StyleCount=>HasModernCitizens?ModernPeople:HasTinyNeighbours?TinyPeople:HasDirectional?6:4;
    public static void StyleForMap(Image image)
    {
        image.color = new Color32(244, 241, 228, 255);
        var shadow = image.gameObject.AddComponent<Shadow>();
        shadow.effectColor = new Color32(30, 25, 34, 82);
        shadow.effectDistance = new Vector2(.55f, -.65f);
        shadow.useGraphicAlpha = true;
    }

    public static void Apply(Image image,int style,Vector2 direction,bool walking,bool waiting,float clock,float offset=0)
    {
        if (HasModernCitizens)
        {
            int facing = Mathf.Abs(direction.x) > Mathf.Abs(direction.y)
                ? (direction.x < 0 ? 2 : 3)
                : (direction.y > 0 ? 1 : 0);
            float frameRate = style % ModernPeople >= 3 ? 8 : 12;
            int frame = walking ? Mathf.FloorToInt(Mathf.Repeat(clock * frameRate + offset, 8)) : 8;
            int row = (style % ModernPeople) * 4 + facing;
            var sprite = modernFrames.Value[row * ModernFramesPerDirection + frame];
            if (image.sprite == sprite)
                return;

            var rect = image.rectTransform;
            var pivot = new Vector2(.5f, 4f / 128f);
            if (rect.pivot != pivot)
                rect.pivot = pivot;
            if (rect.localRotation != Quaternion.identity)
                rect.localRotation = Quaternion.identity;
            image.sprite = sprite;
            return;
        }
        var theme=UrbanVisualTheme.Current;if(theme==null)return;
        if (HasTinyNeighbours)
        {
            // The sheet is ordered down, left, up, right. Idle uses columns 0–3 and walk uses 4–7.
            int row = Mathf.Abs(direction.x) > Mathf.Abs(direction.y)
                ? (direction.x < 0 ? 1 : 3)
                : (direction.y > 0 ? 2 : 0);
            int frame = walking
                ? 4 + Mathf.FloorToInt(Mathf.Repeat(clock * 8 + offset, 4))
                : GamePreferences.ReducedEffects ? 0 : Mathf.FloorToInt(Mathf.Repeat(clock * 3 + offset, 4));
            var sprite = theme.tinyNeighboursPedestrianFrames[
                (style % TinyPeople) * TinyFramesPerPerson + row * TinyFramesPerDirection + frame];
            if (sprite != null)
            {
                image.rectTransform.localRotation = Quaternion.identity;
                image.rectTransform.pivot = new Vector2(.5f, 0f);
                image.sprite = sprite;
                return;
            }
        }
        if(HasDirectional)
        {
            int facing=Mathf.Abs(direction.x)>Mathf.Abs(direction.y)?(direction.x<0?2:3):(direction.y>0?1:0);
            int state=walking?0:waiting?2:1;
            int frame=Mathf.FloorToInt(clock*(walking?10:4)+offset)%8;
            image.rectTransform.localRotation=Quaternion.identity;
            image.sprite=theme.pedestrianDirectionalFrames[(style%6)*FramesPerPerson+state*32+facing*8+frame];
            if(image.sprite!=null)image.rectTransform.pivot=new Vector2(image.sprite.pivot.x/image.sprite.rect.width,image.sprite.pivot.y/image.sprite.rect.height);
        }
        else if(Available)
        {
            if(direction.sqrMagnitude>.001f)image.rectTransform.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(direction.y,direction.x)*Mathf.Rad2Deg-90);
            image.sprite=theme.pedestrianFrames[(style%4)*4+(walking?Mathf.FloorToInt(clock*6+offset)%4:1)];
        }
    }
}
