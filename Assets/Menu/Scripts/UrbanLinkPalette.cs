using UnityEngine;

/// <summary>
/// Paleta de cores do menu do UrbanLink, espelhando os tokens usados no mockup HTML.
/// Referencie via UrbanLinkPalette.Route, UrbanLinkPalette.Bg0, etc.
/// </summary>
public static class UrbanLinkPalette
{
    public static readonly Color Bg0         = HexToColor("#0F151C"); // fundo principal
    public static readonly Color Bg1         = HexToColor("#161F29"); // painel dos botões
    public static readonly Color BgHover     = HexToColor("#1A2530"); // botão em hover
    public static readonly Color Grid        = HexToColor("#26313D"); // linhas do grid (camada grossa)
    public static readonly Color GridSoft    = HexToColor("#1C2733"); // linhas do grid (camada fina)
    public static readonly Color Route       = HexToColor("#3DDC97"); // verde da rota / cor primária
    public static readonly Color RouteLight  = HexToColor("#4FE8AA"); // verde hover do botão primário
    public static readonly Color RouteDim    = HexToColor("#1F5A44"); // verde apagado (bordas)
    public static readonly Color Amber       = HexToColor("#F2B705"); // acento secundário (poste de luz)
    public static readonly Color TextHi      = HexToColor("#EAEFF3"); // texto principal
    public static readonly Color TextMid     = HexToColor("#93A0AD"); // texto secundário
    public static readonly Color TextLow     = HexToColor("#5B6772"); // texto apagado / índices
    public static readonly Color PanelBorder = HexToColor("#2A3542"); // borda padrão dos botões

    private static Color HexToColor(string hex)
    {
        ColorUtility.TryParseHtmlString(hex, out Color c);
        return c;
    }
}