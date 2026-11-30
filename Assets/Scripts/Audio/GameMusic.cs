using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// Two licensed, bundled tracks. Scene changes crossfade without restarting the
// same track when opening the tablet or moving between phases.
public sealed class GameMusic : MonoBehaviour
{
    static GameMusic instance;
    public static bool PlaybackUnlocked=>instance!=null&&instance.unlocked;
    readonly AudioSource[] channels = new AudioSource[2];
    readonly float[] weights = new float[2];
    readonly bool[] started = new bool[2];
    bool gameplay, unlocked;
    float gain, duckUntil;
    CenterPanelManager center;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetState() { instance = null; }

    void Awake()
    {
        if (instance != null && instance != this) { enabled = false; Destroy(this); return; }
        instance = this;
        unlocked = Application.platform != RuntimePlatform.WebGLPlayer;
        for (int i = 0; i < channels.Length; i++)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = true;
            source.spatialBlend = 0;
            source.ignoreListenerPause = true;
            source.priority = 200;
            source.volume = 0;
            channels[i] = source;
        }
        SceneManager.sceneLoaded += SceneLoaded;
        SceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    IEnumerator Start()
    {
        var menu = Resources.LoadAsync<AudioClip>("Audio/Music/Menu");
        var operation = Resources.LoadAsync<AudioClip>("Audio/Music/Gameplay");
        yield return menu;
        channels[0].clip = menu.asset as AudioClip;
        yield return operation;
        channels[1].clip = operation.asset as AudioClip;
        if (channels[0].clip == null || channels[1].clip == null)
            Debug.LogWarning("Trilha nÃ£o encontrada em Resources/Audio/Music.", this);
    }

    void SceneLoaded(Scene scene, LoadSceneMode mode)
    {
        gameplay = scene.name == "Game" || scene.name == "Tutorial";
        center = FindAnyObjectByType<CenterPanelManager>(FindObjectsInactive.Include);
    }

    static bool UserInteracted()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame
            || Mouse.current != null && (Mouse.current.leftButton.wasPressedThisFrame || Mouse.current.rightButton.wasPressedThisFrame)
            || Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
        return Input.anyKeyDown || Input.touchCount > 0;
#else
        return false;
#endif
    }

    void Update()
    {
        // Browsers require a user gesture before starting audio.
        if (!unlocked) unlocked = UserInteracted();
        int wanted = gameplay ? 1 : 0;
        float context = !gameplay ? .9f : center != null && center.centerPanel != null && center.centerPanel.activeInHierarchy ? .42f : .65f;
        if (GameplayPause.BlocksInput || Time.timeScale == 0 && !GameOptions.IsOpen) context *= .45f;
        if (Time.unscaledTime < duckUntil) context *= .25f;
        gain = Mathf.MoveTowards(gain, context, Time.unscaledDeltaTime * (context < gain ? 8f : 1.2f));
        for (int i = 0; i < channels.Length; i++)
        {
            if (channels[i] == null) continue;
            bool ready = unlocked && channels[i].clip != null && channels[i].clip.loadState == AudioDataLoadState.Loaded;
            weights[i] = Mathf.MoveTowards(weights[i], i == wanted && ready ? 1f : 0f, Time.unscaledDeltaTime / 1.2f);
            if (unlocked && i == wanted && !started[i] && channels[i].clip != null
                && channels[i].clip.loadState == AudioDataLoadState.Loaded)
            {
                channels[i].Play();
                started[i] = true;
            }
            if (i != wanted && weights[i] == 0 && started[i])
            {
                channels[i].Stop();
                started[i] = false;
            }
        }
        ApplyVolume();
    }

    public static void RefreshVolume() { if (instance != null) instance.ApplyVolume(); }
    void ApplyVolume()
    {
        float volume = GamePreferences.Muted || !unlocked ? 0 : GamePreferences.MusicVolume;
        for (int i = 0; i < channels.Length; i++)
            if (channels[i] != null) channels[i].volume = volume * gain * weights[i];
    }
    public static void DuckFor(float seconds)
    {
        if (instance != null) instance.duckUntil = Mathf.Max(instance.duckUntil, Time.unscaledTime + seconds);
    }
    void OnDestroy()
    {
        SceneManager.sceneLoaded -= SceneLoaded;
        if (instance == this) instance = null;
    }
}
