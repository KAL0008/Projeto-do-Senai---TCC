using TMPro;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// A mesma janela é usada no menu e no tablet; abrir opções pausa a simulação.
public sealed class GameOptions : MonoBehaviour
{
    static GameOptions current;
    static int closedFrame = -1;
    float previousTimeScale;
    GameObject previousSelection;
    TMP_Text volumeLabel, musicLabel, brightnessLabel, muteLabel, effectsLabel;
    Slider volume, musicVolume;
    Button[] brightnessButtons;
    Button testSound;
    struct SuspendedCanvas
    {
        public CanvasGroup group;
        public bool created, interactable, blocksRaycasts;
    }
    readonly List<SuspendedCanvas> suspended = new List<SuspendedCanvas>();
    public static bool IsOpen => current != null;
    public static bool BlocksInput => SceneLoading.IsBusy || current != null || closedFrame == Time.frameCount || PhaseCoach.BlocksInput || FleetComparison.BlocksInput || GameplayPause.BlocksInput || OperationReportView.BlocksInput;
    static readonly Color Purple = UrbanLinkPalette.Purple;
    static readonly Color Lime = UrbanLinkPalette.Lime;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { current = null; closedFrame = -1; }

    public static void Open()
    {
        if (current != null || PhaseCoach.BlocksInput || FleetComparison.BlocksInput) return;
        var root = EditablePanelView.Show("Configuracoes").gameObject;
        current = root.GetComponent<GameOptions>();
        if (current == null) current = root.AddComponent<GameOptions>();
        current.Build();
    }

    void Build()
    {
        previousTimeScale = Time.timeScale;
        previousSelection = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
        // Impede também navegação/submit do teclado nos botões atrás da janela.
        foreach (var other in FindObjectsByType<Canvas>(FindObjectsInactive.Include))
        {
            if (!other.isRootCanvas || other.gameObject == gameObject) continue;
            var group = other.GetComponent<CanvasGroup>();
            bool created = group == null;
            if (created) group = other.gameObject.AddComponent<CanvasGroup>();
            suspended.Add(new SuspendedCanvas { group = group, created = created,
                interactable = group.interactable, blocksRaycasts = group.blocksRaycasts });
            group.interactable = group.blocksRaycasts = false;
        }
        Time.timeScale = 0;
        var view = GetComponent<EditablePanelView>();
        volumeLabel = view.Get<TMP_Text>("volumeLabel");
        muteLabel = view.Get<TMP_Text>("muteLabel");
        effectsLabel = view.Get<TMP_Text>("effectsLabel");
        volume = view.Get<Slider>("volume");
        volume.SetValueWithoutNotify(GamePreferences.EffectsVolume);
        volume.onValueChanged.RemoveListener(OnVolumeChanged);
        volume.onValueChanged.AddListener(OnVolumeChanged);
        musicLabel = view.Get<TMP_Text>("musicLabel");
        musicVolume = view.Get<Slider>("musicVolume");
        musicVolume.SetValueWithoutNotify(GamePreferences.MusicVolume);
        musicVolume.onValueChanged.RemoveListener(OnMusicChanged);
        musicVolume.onValueChanged.AddListener(OnMusicChanged);
        brightnessLabel = view.Get<TMP_Text>("brightnessLabel");
        BuildBrightnessChoices(view.Get<Slider>("brightness"));
        view.Bind("mute", () => { GamePreferences.Muted = !GamePreferences.Muted; GamePreferences.Save(); Refresh(); });
        testSound = view.Bind("testSound", () => GameAudio.Play(GameSound.Delivery));
        var effects = view.Bind("effects", () => { GamePreferences.ReducedEffects = !GamePreferences.ReducedEffects; Refresh(); });
        effects.GetComponent<UrbanButtonStyle>()?.KeepLabelStill();
        effectsLabel.horizontalAlignment = HorizontalAlignmentOptions.Left;
        effectsLabel.margin = new Vector4(8, 0, 8, 0);
        effectsLabel.enableAutoSizing = false;
        effectsLabel.fontSize = 19;
        var close = view.Bind("close", Close);
        Refresh();
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(close.gameObject);
    }

    void OnVolumeChanged(float value) { GamePreferences.EffectsVolume = value; Refresh(); }
    void OnMusicChanged(float value) { GamePreferences.MusicVolume = value; Refresh(); }
    void BuildBrightnessChoices(Slider slider)
    {
        if (brightnessButtons != null) return;
        var source = (RectTransform)slider.transform;
        var row = new GameObject("Opções de brilho", typeof(RectTransform)).GetComponent<RectTransform>();
        row.SetParent(source.parent, false);
        row.SetSiblingIndex(source.GetSiblingIndex());
        row.anchorMin = source.anchorMin;
        row.anchorMax = source.anchorMax;
        row.offsetMin = source.offsetMin;
        row.offsetMax = source.offsetMax;
        slider.gameObject.SetActive(false);

        string[] names = { "Escuro", "Normal", "Claro" };
        float[] values = { GamePreferences.DarkBrightness, 1f, GamePreferences.LightBrightness };
        brightnessButtons = new Button[names.Length];
        for (int i = 0; i < names.Length; i++)
        {
            float value = values[i];
            var button = MakeButton(row, names[i], i / 3f, 0f, (i + 1) / 3f, 1f,
                () => { GamePreferences.Brightness = value; Refresh(); });
            var rect = (RectTransform)button.transform;
            rect.offsetMin = new Vector2(i == 0 ? 0 : 4, 0);
            rect.offsetMax = new Vector2(i == names.Length - 1 ? 0 : -4, 0);
            var surface = (Image)button.targetGraphic;
            var theme = UrbanVisualTheme.Current;
            if (theme != null && theme.buttonSurface != null)
            {
                surface.sprite = theme.buttonSurface;
                surface.type = Image.Type.Sliced;
            }
            var label = button.GetComponentInChildren<TMP_Text>();
            label.enableAutoSizing = true;
            label.fontSizeMin = 12;
            label.fontSizeMax = 21;
            button.GetComponent<UrbanButtonStyle>().KeepLabelStill();
            brightnessButtons[i] = button;
        }
    }

    void Refresh()
    {
        volumeLabel.text = "Volume dos efeitos: " + Mathf.RoundToInt(GamePreferences.EffectsVolume * 100) + "%";
        musicLabel.text = "Volume da música: " + Mathf.RoundToInt(GamePreferences.MusicVolume * 100) + "%";
        brightnessLabel.text = "Brilho";
        float brightness = GamePreferences.Brightness;
        int selected = brightness < 1f ? 0 : brightness > 1f ? 2 : 1;
        for (int i = 0; i < brightnessButtons.Length; i++)
        {
            var button = brightnessButtons[i];
            bool active = i == selected;
            button.targetGraphic.color = active ? Lime : Purple;
            button.GetComponent<UrbanButtonStyle>().SetLabelColor(active ? UrbanButtonStyle.Ink : UrbanButtonStyle.Text);
        }
        muteLabel.text = GamePreferences.Muted ? "Áudio desligado · Ativar" : "Áudio ligado · Silenciar";
        testSound.interactable = !GamePreferences.Muted && GamePreferences.EffectsVolume > 0;
        effectsLabel.text = GamePreferences.ReducedEffects ? "Efeitos visuais: reduzidos" : "Efeitos visuais: completos";
    }
    void Update()
    {
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) Close();
#elif ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetKeyDown(KeyCode.Escape)) Close();
#endif
    }
    public void Close()
    {
        GamePreferences.Save();
        Restore();
        gameObject.SetActive(false);
    }
    void Restore()
    {
        if (current != this) return;
        foreach (var entry in suspended)
        {
            if (entry.group == null) continue;
            entry.group.interactable = entry.interactable;
            entry.group.blocksRaycasts = entry.blocksRaycasts;
            if (entry.created) Destroy(entry.group);
        }
        suspended.Clear();
        Time.timeScale = previousTimeScale;
        current = null; closedFrame = Time.frameCount;
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(previousSelection != null && previousSelection.activeInHierarchy ? previousSelection : null);
    }
    void OnDestroy() { GamePreferences.Save(); Restore(); }

    public static Button MakeButton(Transform parent, string text, float x0, float y0, float x1, float y1, UnityEngine.Events.UnityAction action)
    {
        var rect = Box(parent, string.IsNullOrEmpty(text) ? "Silenciar" : text, Purple);
        Stretch(rect, new Vector2(x0, y0), new Vector2(x1, y1));
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = rect.GetComponent<Image>();
        button.colors = UrbanLinkPalette.ButtonStates(button.colors);
        button.onClick.AddListener(action);
        Label(rect, text, 21, Color.white, .04f, .05f, .96f, .95f).alignment = TextAlignmentOptions.Center;
        rect.gameObject.AddComponent<ButtonSound>();
        UrbanButtonStyle.Apply(button);
        return button;
    }
    static RectTransform Box(Transform parent, string name, Color color)
    {
        var rect = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
        rect.SetParent(parent, false); rect.GetComponent<Image>().color = color;
        return rect;
    }
    static void Stretch(RectTransform rect, Vector2 min, Vector2 max)
    {
        rect.anchorMin = min; rect.anchorMax = max; rect.offsetMin = rect.offsetMax = Vector2.zero;
    }
    static TMP_Text Label(Transform parent, string text, int size, Color color, float x0, float y0, float x1, float y1)
    {
        var label = new GameObject("Texto", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
        label.transform.SetParent(parent, false);
        Stretch(label.rectTransform, new Vector2(x0, y0), new Vector2(x1, y1));
        UrbanTypography.Apply(label, size == 28 ? UrbanTypography.Role.Title
            : size == 21 || size == 23 ? UrbanTypography.Role.Subtitle : UrbanTypography.Role.Body);
        label.text = text; label.fontSize = size; label.color = color; label.raycastTarget = false;
        label.alignment = TextAlignmentOptions.MidlineLeft;
        return label;
    }
}
