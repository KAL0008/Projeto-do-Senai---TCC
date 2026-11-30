using TMPro;

// Mesmas famílias na cena e nas janelas criadas durante a partida.
public static class UrbanTypography
{
    public enum Role { Title, Subtitle, Body }

    public static void Apply(TMP_Text text, Role role = Role.Body)
    {
        if (text == null) return;
        var theme = UrbanVisualTheme.Current;
        if (theme == null) return;
        TMP_FontAsset font = role == Role.Title ? theme.titleFont
            : role == Role.Subtitle ? theme.subtitleFont : theme.bodyFont;
        if (font == null) return;
        text.font = font;
        text.fontSharedMaterial = font.material;
        if (role != Role.Body) text.fontStyle &= ~FontStyles.Bold;
    }
}
