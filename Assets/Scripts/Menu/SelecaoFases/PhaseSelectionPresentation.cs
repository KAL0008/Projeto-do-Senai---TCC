using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Scene-authored menu. Previewing a card never changes saved progress.
public sealed class PhaseSelectionPresentation : MonoBehaviour
{
    public PhaseSelectionManager manager;
    public PhaseCardView[] cards;
    public RectTransform header, cardArea, freeArea, footer;
    public TMP_Text progress, selectedTitle, selectedDescription, freeTitle, freeDescription;
    public Image progressFill;
    public Button play, back, replay;
    public CanvasGroup headerFade;
    public int SelectedPhase { get; private set; }
    float age;
    float lastAspect;
    bool leaving;

    void Awake()
    {
        if (headerFade != null) headerFade.alpha = GamePreferences.ReducedEffects ? 1 : 0;
        SelectedPhase = Mathf.Clamp(PhaseProgress.LastPlayedPhase, 1, PhaseProgress.HighestUnlockedPhase);
        for (int i = 0; i < cards.Length; i++) cards[i].Bind(this, i + 1);
        play.onClick.AddListener(() => manager.SelectPhase(SelectedPhase));
        back.onClick.AddListener(Back);
        replay.onClick.AddListener(Replay);
        Refresh();
    }
    public void SelectPreview(int phase)
    {
        if (leaving || !PhaseProgress.IsUnlocked(phase)) return;
        SelectedPhase = phase;
        Refresh();
    }
    public void Refresh()
    {
        if (cards == null || cards.Length == 0) return;
        if (SelectedPhase < 1) SelectedPhase = Mathf.Clamp(PhaseProgress.LastPlayedPhase, 1, PhaseProgress.HighestUnlockedPhase);
        foreach (var card in cards) if (card != null) card.Refresh(SelectedPhase);
        if (progress != null) progress.text = PhaseProgress.HighestCompletedPhase + " / 5 FASES CONCLUÍDAS";
        if (progressFill != null)
        {
            float completed = PhaseProgress.HighestCompletedPhase / 5f;
            progressFill.fillAmount = completed;
            progressFill.rectTransform.anchorMax = new Vector2(completed, 1);
        }
        if (selectedTitle != null) selectedTitle.text = "FASE " + SelectedPhase + "  /  " + PhaseLearningManager.GetPhaseTitle(SelectedPhase);
        if (selectedDescription != null) selectedDescription.text = "Selecione um card e confirme em Iniciar fase.";
        if (freeTitle != null) freeTitle.text = PhaseProgress.FreePlayUnlocked ? "MODO LIVRE · CIDADE ABERTA" : "MODO LIVRE";
        if (freeDescription != null) freeDescription.text = PhaseProgress.FreePlayUnlocked
            ? "Operação contínua · desafios de 3 pedidos · recorde: " + FreePlayRun.BestDeliveries + " entregas"
            : "Conclua a fase 5 para liberar uma operação sem fim.";
        if (manager != null && manager.freePlayButton != null)
            manager.freePlayButton.GetComponentInChildren<TMP_Text>().text = PhaseProgress.FreePlayUnlocked ? "Jogar modo livre  ›" : "Bloqueado";
        if (play != null) play.interactable = !leaving && PhaseProgress.IsUnlocked(SelectedPhase);
    }
    public void SetLoading(bool value)
    {
        leaving = value;
        if (play != null) play.interactable = !value;
        if (back != null) back.interactable = !value;
        if (replay != null) replay.interactable = !value;
    }
    void Back()
    {
        if (leaving) return;
        SetLoading(true);
        if (!SceneLoading.Load("MainMenu")) SetLoading(false);
    }
    void Replay()
    {
        if (leaving) return;
        SetLoading(true);
        if (!SceneLoading.Load("Tutorial")) SetLoading(false);
    }
    void Update()
    {
        age += Time.unscaledDeltaTime;
        float aspect = ((RectTransform)transform).rect.width / Mathf.Max(1, ((RectTransform)transform).rect.height);
        if (Mathf.Abs(aspect - lastAspect) > .001f) { lastAspect = aspect; Layout(aspect < 1.48f); }
        if (headerFade != null) headerFade.alpha = GamePreferences.ReducedEffects ? 1 : Mathf.SmoothStep(0, 1, age / .38f);
    }
    void Layout(bool compact)
    {
        Set(header, .055f, .835f, .945f, .97f);
        Set(cardArea, .055f, .32f, .945f, .81f);
        Set(freeArea, .055f, .155f, .945f, .285f);
        Set(footer, .055f, .025f, .945f, .13f);
        int columns = compact ? 3 : 5;
        float gap = compact ? .025f : .016f;
        float width = (1 - gap * (columns - 1)) / columns;
        for (int i = 0; i < cards.Length; i++)
        {
            int row = i / columns, col = i % columns;
            float x = col * (width + gap);
            if (compact && row == 1) x += (width + gap) * .5f;
            Set((RectTransform)cards[i].transform, x, compact ? (row == 0 ? .515f : 0) : 0,
                x + width, compact ? (row == 0 ? 1 : .485f) : 1);
            cards[i].Compact(compact);
        }
    }
    static void Set(RectTransform r, float x, float y, float right, float top)
    { if (r == null) return; r.anchorMin = new Vector2(x,y); r.anchorMax = new Vector2(right,top); r.offsetMin = r.offsetMax = Vector2.zero; }
}
