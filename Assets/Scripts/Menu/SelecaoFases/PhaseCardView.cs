using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(Button), typeof(CanvasGroup))]
public sealed class PhaseCardView : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler
{
    public TMP_Text number, title, focus, state, badge;
    public Image surface, border, illustrationShade;
    public OperationsMenuGraphic symbol;
    public CanvasGroup illustration;
    public RectTransform content;
    PhaseSelectionPresentation menu;
    Button button;
    CanvasGroup fade;
    int phase;
    float age;
    bool hovered, selected, unlocked;
    static readonly string[] Focus = { "PRAZOS E PRIMEIRAS ROTAS", "FLUXO E CONGESTIONAMENTO", "CUSTOS E MANUTENÇÃO", "CO₂ E ESCOLHA DO VEÍCULO", "TODAS AS DECISÕES JUNTAS" };
    public void Bind(PhaseSelectionPresentation owner, int index)
    {
        menu = owner; phase = index; button = GetComponent<Button>(); fade = GetComponent<CanvasGroup>();
        fade.alpha = GamePreferences.ReducedEffects ? 1 : 0;
        button.onClick.AddListener(() => menu.SelectPreview(phase));
        number.text = phase.ToString("00"); title.text = PhaseLearningManager.GetPhaseTitle(phase); focus.text = Focus[phase-1];
    }
    public void Refresh(int picked)
    {
        if (phase < 1) return;
        unlocked = PhaseProgress.IsUnlocked(phase); selected = unlocked && phase == picked;
        bool complete = phase <= PhaseProgress.HighestCompletedPhase;
        badge.text = !unlocked ? "BLOQUEADA" : selected ? "SELECIONADA" : complete ? "CONCLUÍDA" : "DISPONÍVEL";
        state.text = !unlocked ? "Conclua a fase " + (phase-1) : complete ? "RECORDE  " + PhaseAttemptRecord.BestStars(phase) + " / 5" : "PRONTA PARA COMEÇAR";
        symbol.kind = !unlocked ? OperationsMenuGraphic.Kind.Lock : complete ? OperationsMenuGraphic.Kind.Check : OperationsMenuGraphic.Kind.Pin;
        symbol.color = Color.white;
        symbol.SetVerticesDirty();
        number.color = unlocked ? UrbanLinkPalette.Lime : UrbanButtonStyle.Muted;
        illustration.alpha = unlocked ? 1 : .28f;
        illustrationShade.color = unlocked ? Color.clear : UrbanLinkPalette.WithAlpha(UrbanLinkPalette.DarkPurple, 100 / 255f);
        title.color = unlocked ? UrbanLinkPalette.SoftWhite : UrbanButtonStyle.Muted;
        badge.color = selected ? UrbanLinkPalette.Lime : UrbanLinkPalette.SoftWhite;
    }
    public void Compact(bool compact)
    {
        title.fontSizeMax = compact ? 30 : 34; title.fontSizeMin = compact ? 18 : 27;
        focus.fontSizeMax = compact ? 15 : 18; focus.fontSizeMin = compact ? 12 : 15;
        number.fontSize = compact ? 33 : 43;
        number.enableAutoSizing = true; number.fontSizeMax = compact ? 33 : 43; number.fontSizeMin = compact ? 17 : 26;
    }
    void Update()
    {
        if (fade == null) return;
        age += Time.unscaledDeltaTime;
        float appear = GamePreferences.ReducedEffects ? 1 : Mathf.SmoothStep(0,1,Mathf.Clamp01((age-(phase-1)*.055f)/.32f));
        fade.alpha = appear;
        float blend = GamePreferences.ReducedEffects ? 1 : 1-Mathf.Exp(-18*Time.unscaledDeltaTime);
        float size = unlocked && (hovered || selected) ? 1.018f : 1;
        content.localScale = Vector3.Lerp(content.localScale, Vector3.one * (GamePreferences.ReducedEffects ? 1 : size), blend);
        content.anchoredPosition = Vector2.Lerp(content.anchoredPosition, new Vector2(0, (1-appear)*-18 + (!GamePreferences.ReducedEffects && hovered && unlocked ? 5 : 0)), blend);
        border.color = Color.Lerp(border.color, selected ? UrbanLinkPalette.Lime : hovered && unlocked ? UrbanLinkPalette.SoftWhite :
            UrbanLinkPalette.WithAlpha(UrbanLinkPalette.SoftWhite, .25f), blend);
        Color background = selected ? new Color32(57, 38, 83, 255) : new Color32(33, 25, 50, 255);
        surface.color = Color.Lerp(surface.color, background, blend);
    }
    public void OnPointerEnter(PointerEventData data) { hovered = true; }
    public void OnPointerExit(PointerEventData data) { hovered = false; }
    public void OnSelect(BaseEventData data) { if (menu != null && unlocked) menu.SelectPreview(phase); }
}
