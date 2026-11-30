using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[DefaultExecutionOrder(-200)]
public sealed class GameplayPause : MonoBehaviour
{
    [SerializeField] EditablePanelView view;
    [SerializeField] GameplayShortcuts shortcuts;
    [SerializeField] GameObject tabletPanel;
    [SerializeField] Button tabletPauseButton;
    Button hudPauseButton;
    static GameplayPause current;
    static int closedFrame = -1;
    bool paused, confirming;
    float previousScale;
    GameObject previousSelection;
    struct CanvasState { public CanvasGroup group; public bool created, interactable, raycasts; }
    readonly List<CanvasState> suspended = new List<CanvasState>();
    public static bool BlocksInput => current != null || closedFrame == Time.frameCount;
    public bool IsPaused => paused;
    public bool IsPauseControl(Button button) => button == hudPauseButton || button == tabletPauseButton;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetState() { current = null; closedFrame = -1; }
    void Start()
    {
        hudPauseButton = view.Bind("pause", Open);
        var pauseRect=(RectTransform)hudPauseButton.transform;
        pauseRect.anchorMin=pauseRect.anchorMax=pauseRect.pivot=Vector2.one;
        pauseRect.sizeDelta=new Vector2(64,64);pauseRect.anchoredPosition=new Vector2(-24,-24);
        var mainIcon=hudPauseButton.GetComponentInChildren<CenterIcon>(true);
        if(mainIcon!=null)
        {
            mainIcon.kind=CenterIcon.Kind.Pause;mainIcon.gameObject.SetActive(true);
            var iconRect=mainIcon.rectTransform;iconRect.anchorMin=Vector2.one*.2f;iconRect.anchorMax=Vector2.one*.8f;
            iconRect.offsetMin=iconRect.offsetMax=Vector2.zero;iconRect.localScale=Vector3.one;
            foreach(var image in hudPauseButton.GetComponentsInChildren<Image>(true))
                if(image!=mainIcon && image.gameObject!=hudPauseButton.gameObject
                    && (image.name=="Icone" || image.name=="IconePausa" || image is CenterIcon))image.gameObject.SetActive(false);
        }
        if (tabletPauseButton != null) tabletPauseButton.onClick.AddListener(Open);
        view.Bind("resume", Resume);
        view.Bind("options", GameOptions.Open);
        view.Bind("menu", () => ConfirmExit(true));
        view.Bind("cancel", () => ConfirmExit(false));
        var exitIcon = view.Bind("confirm", ReturnToMenu).GetComponentInChildren<CenterIcon>(true);
        if (exitIcon != null) exitIcon.kind = CenterIcon.Kind.Exit;
        view.Get<RectTransform>("window").gameObject.SetActive(false);
    }
    void Update()
    {
        bool escape = false;
#if ENABLE_INPUT_SYSTEM
        escape = Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
        escape = Input.GetKeyDown(KeyCode.Escape);
#endif
        if (!escape || GameOptions.IsOpen || PhaseCoach.BlocksInput || FleetComparison.BlocksInput || OperationReportView.BlocksInput) return;
        if (paused) { if (confirming) ConfirmExit(false); else Resume(); }
        else if (shortcuts == null || !shortcuts.HasPanelToClose) Open();
    }
    void LateUpdate()
    {
        // The tablet has its own authored pause control inside the screen.
        // Keep the HUD control from covering the tablet's physical bezel.
        bool tabletOpen = tabletPanel != null && tabletPanel.activeInHierarchy;
        if (hudPauseButton != null && hudPauseButton.gameObject.activeSelf == tabletOpen)
            hudPauseButton.gameObject.SetActive(!tabletOpen);
    }
    public void Open()
    {
        if (paused || GameOptions.IsOpen || PhaseCoach.BlocksInput || FleetComparison.BlocksInput || OperationReportView.BlocksInput) return;
        paused = true; current = this; previousScale = Time.timeScale;
        previousSelection = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
        // Só bloqueia telas visíveis; as configurações fechadas precisam poder abrir por cima da pausa.
        foreach (var canvas in FindObjectsByType<Canvas>())
        {
            if (!canvas.isRootCanvas || canvas.gameObject == gameObject) continue;
            var group = canvas.GetComponent<CanvasGroup>(); bool created = group == null;
            if (created) group = canvas.gameObject.AddComponent<CanvasGroup>();
            suspended.Add(new CanvasState { group=group, created=created, interactable=group.interactable, raycasts=group.blocksRaycasts });
            group.interactable = group.blocksRaycasts = false;
        }
        Time.timeScale = 0;
        view.Get<RectTransform>("window").gameObject.SetActive(true);
        view.Get<Button>("pause").interactable = false;
        ConfirmExit(false);
    }
    void ConfirmExit(bool value)
    {
        confirming = value;
        view.Get<TMP_Text>("title").text = value ? "SAIR DA FASE?" : "OPERAÇÃO PAUSADA";
        var body = view.Get<TMP_Text>("body");
        var padding = body.margin;
        padding.w = value ? 24f : 0f;
        body.margin = padding;
        body.text = value
            ? "Seu progresso e suas configurações ficam salvos.\nAo voltar, você reinicia esta tentativa."
            : "O tempo, os veículos e o trânsito estão parados.\nContinue quando estiver pronto."
                + "\n\n<color=#B2D925><b>SEU PROGRESSO</b></color>\n"
                + PhaseProgress.HighestCompletedPhase + " de 5 fases concluídas · "
                + PhaseProgress.HighestUnlockedPhase + " de 5 liberadas\nÚltima fase jogada: " + PhaseProgress.LastPlayedPhase;
        view.Get<TMP_Text>("hint").text = value ? "Esc · voltar à pausa" : "Esc · retomar o jogo";
        foreach (string key in new[] { "resume", "options", "menu" }) view.Get<Button>(key).gameObject.SetActive(!value);
        foreach (string key in new[] { "confirm", "cancel" }) view.Get<Button>(key).gameObject.SetActive(value);
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(view.Get<Button>(value ? "cancel" : "resume").gameObject);
    }
    public void Resume()
    {
        if (!paused) return;
        Restore();
        view.Get<RectTransform>("window").gameObject.SetActive(false);
        view.Get<Button>("pause").interactable = true;
    }
    void Restore()
    {
        if (!paused) return;
        foreach (var saved in suspended)
        {
            if (saved.group == null) continue;
            saved.group.interactable=saved.interactable; saved.group.blocksRaycasts=saved.raycasts;
            if (saved.created) Destroy(saved.group);
        }
        suspended.Clear(); Time.timeScale=previousScale; paused=false; current=null; closedFrame=Time.frameCount;
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(previousSelection != null && previousSelection.activeInHierarchy ? previousSelection : null);
    }
    void ReturnToMenu()
    {
        if (!Application.CanStreamedLevelBeLoaded("MainMenu")) return;
        GamePreferences.Save(); Resume(); Time.timeScale=1;
        SceneLoading.Load("MainMenu");
    }
    void OnDestroy()
    {
        if (tabletPauseButton != null) tabletPauseButton.onClick.RemoveListener(Open);
        Restore();
    }
}

