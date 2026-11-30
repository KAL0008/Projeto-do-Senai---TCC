using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public sealed class UrbanLinkIntro : MonoBehaviour
{
    static bool shown;
    public static bool IsPlaying { get; private set; }
    VideoPlayer player;
    RenderTexture videoTexture;
    bool skipRequested, playbackEnded, playbackFailed;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetSession()
    {
        shown = false;
        IsPlaying = false;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Show()
    {
        if (shown || SceneManager.GetActiveScene().name != "MainMenu") return;
        shown = true;
        IsPlaying = true;
        new GameObject("AberturaUrbanLink").AddComponent<UrbanLinkIntro>();
    }

    IEnumerator Start()
    {
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32000;
        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = .5f;
        gameObject.AddComponent<GraphicRaycaster>();
        var group = gameObject.AddComponent<CanvasGroup>();

        var background = new GameObject("Fundo", typeof(RectTransform), typeof(Image));
        background.transform.SetParent(transform, false);
        var backgroundImage = background.GetComponent<Image>();
        backgroundImage.color = Color.black;
        Stretch(backgroundImage.rectTransform);

        var picture = new GameObject("Video", typeof(RectTransform), typeof(RawImage), typeof(AspectRatioFitter));
        picture.transform.SetParent(transform, false);
        var image = picture.GetComponent<RawImage>();
        image.raycastTarget = false;
        image.color = Color.clear;
        var fitter = picture.GetComponent<AspectRatioFitter>();
        fitter.aspectRatio = 16f / 9f;
        fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;

        CreateSkipButton();
        if (GamePreferences.ReducedEffects)
            yield return ShowPoster(image);
        else
            yield return PlayMovie(image);

        float fade = 0;
        while (fade < .2f)
        {
            fade += Time.unscaledDeltaTime;
            group.alpha = 1 - Mathf.Clamp01(fade / .2f);
            yield return null;
        }
        Destroy(gameObject);
    }

    IEnumerator PlayMovie(RawImage image)
    {
        videoTexture = new RenderTexture(1920, 1080, 0, RenderTextureFormat.ARGB32);
        videoTexture.Create();
        var previous = RenderTexture.active;
        RenderTexture.active = videoTexture;
        GL.Clear(true, true, Color.black);
        RenderTexture.active = previous;

        player = gameObject.AddComponent<VideoPlayer>();
        player.playOnAwake = false;
        player.source = VideoSource.Url;
#if UNITY_EDITOR
        player.url = System.IO.Path.Combine(Application.dataPath, "Art/Menu/UrbanLinkFlowIntro.mp4").Replace(System.IO.Path.DirectorySeparatorChar, '/');
#else
        player.url = System.IO.Path.Combine(Application.streamingAssetsPath, "Video", "UrbanLinkFlowIntro.mp4").Replace(System.IO.Path.DirectorySeparatorChar, '/');
#endif
        player.renderMode = VideoRenderMode.RenderTexture;
        player.targetTexture = videoTexture;
        player.audioOutputMode = VideoAudioOutputMode.None;
        player.aspectRatio = VideoAspectRatio.FitInside;
        player.timeUpdateMode = VideoTimeUpdateMode.UnscaledGameTime;
        player.waitForFirstFrame = true;
        player.skipOnDrop = true;
        player.loopPointReached += OnPlaybackEnded;
        player.errorReceived += OnPlaybackError;
        player.Prepare();

        float started = Time.realtimeSinceStartup;
        while (!player.isPrepared && !playbackFailed && !skipRequested && Time.realtimeSinceStartup - started < 4)
            yield return null;

        if (player.isPrepared && !playbackFailed && !skipRequested)
        {
            image.texture = videoTexture;
            image.color = Color.white;
            player.Play();
            started = Time.realtimeSinceStartup;
            while (!playbackEnded && !playbackFailed && !skipRequested && Time.realtimeSinceStartup - started < 8)
            {
                if (Time.realtimeSinceStartup - started > 2 && player.time <= .01)
                    playbackFailed = true;
                yield return null;
            }
        }
        if (!skipRequested && (!player.isPrepared || playbackFailed))
            yield return ShowPoster(image);
    }

    IEnumerator ShowPoster(RawImage image)
    {
        image.texture = Resources.Load<Texture2D>("UI/UrbanLinkIntroPoster");
        image.color = image.texture != null ? Color.white : Color.clear;
        float started = Time.realtimeSinceStartup;
        while (!skipRequested && Time.realtimeSinceStartup - started < 1)
            yield return null;
    }

    void CreateSkipButton()
    {
        var root = new GameObject("PularAbertura", typeof(RectTransform), typeof(Image), typeof(Button));
        root.transform.SetParent(transform, false);
        var rect = root.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(.86f, .025f);
        rect.anchorMax = new Vector2(.975f, .08f);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        root.GetComponent<Image>().color = new Color32(41, 17, 140, 190);
        root.GetComponent<Button>().onClick.AddListener(() => skipRequested = true);
        var textObject = new GameObject("Texto", typeof(RectTransform), typeof(TextMeshProUGUI));
        textObject.transform.SetParent(root.transform, false);
        var label = textObject.GetComponent<TextMeshProUGUI>();
        var menu = FindAnyObjectByType<MainMenuController>();
        label.font = menu != null && menu.versionText != null ? menu.versionText.font : TMP_Settings.defaultFontAsset;
        label.text = "Pular [Espaço]";
        label.fontSize = 24;
        label.color = UrbanLinkPalette.SoftWhite;
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;
        Stretch(label.rectTransform);
    }

    static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    void Update()
    {
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null && (Keyboard.current.spaceKey.wasPressedThisFrame || Keyboard.current.escapeKey.wasPressedThisFrame))
            skipRequested = true;
#else
        if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Escape)) skipRequested = true;
#endif
    }

    void OnPlaybackEnded(VideoPlayer source) => playbackEnded = true;

    void OnPlaybackError(VideoPlayer source, string message)
    {
        if (!playbackFailed) Debug.LogWarning("Não foi possível reproduzir a abertura em vídeo. " + message);
        playbackFailed = true;
    }

    void OnDestroy()
    {
        IsPlaying = false;
        if (player != null)
        {
            player.loopPointReached -= OnPlaybackEnded;
            player.errorReceived -= OnPlaybackError;
            player.Stop();
        }
        if (videoTexture != null)
        {
            videoTexture.Release();
            Destroy(videoTexture);
        }
    }
}


