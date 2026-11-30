using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public enum GameSound { Click, Select, Route, Delivery, PhaseComplete, Warning, Critical, Service, Rescue }

// Efeitos em Resources/Audio/Effects; síntese original como reserva de carregamento.
public sealed class GameAudio : MonoBehaviour
{
    static GameAudio instance;
    public static bool AlertPlaying=>instance!=null&&instance.alertSource!=null&&instance.alertSource.isPlaying;
    AudioSource source;
    AudioSource alertSource;
    int pendingClickFrame = -1, semanticFrame = -1;
    readonly AudioClip[] clips = new AudioClip[Enum.GetValues(typeof(GameSound)).Length];
    readonly bool[] authored = new bool[Enum.GetValues(typeof(GameSound)).Length];
    readonly float[] authoredGain = new float[Enum.GetValues(typeof(GameSound)).Length];
    readonly float[] lastPlayed = new float[Enum.GetValues(typeof(GameSound)).Length];
    float bindAt;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { instance = null; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Boot()
    {
        if (instance != null) return;
        new GameObject("UrbanLinkAudio").AddComponent<GameAudio>();
    }

    void Awake()
    {
        if (instance != null && instance != this) { Destroy(gameObject); return; }
        instance = this;
        DontDestroyOnLoad(gameObject);
        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0;
        source.ignoreListenerPause = true;
        alertSource = gameObject.AddComponent<AudioSource>();
        alertSource.playOnAwake = false;
        alertSource.spatialBlend = 0;
        alertSource.ignoreListenerPause = true;
        for (int i = 0; i < clips.Length; i++) lastPlayed[i] = -100;
        clips[(int)GameSound.Click] = Cue("Clique", .045f, 0, Voice.Tap, 900);
        clips[(int)GameSound.Select] = Cue("Seleção", .055f, .012f, Voice.Tap, 540, 720);
        clips[(int)GameSound.Route] = Cue("Saída", .09f, .015f, Voice.Chime, 392, 587);
        clips[(int)GameSound.Delivery] = Cue("Entrega", .115f, .015f, Voice.Chime, 659, 831, 988);
        clips[(int)GameSound.PhaseComplete] = Cue("Fase concluída", .16f, .02f, Voice.Chime, 523, 659, 784, 1047);
        clips[(int)GameSound.Warning] = Cue("Atenção", .13f, .09f, Voice.Alert, 440, 440);
        clips[(int)GameSound.Critical] = Cue("Alerta crítico", .13f, .045f, Voice.Alert, 740, 520, 740);
        clips[(int)GameSound.Service] = Cue("Serviço concluído", .13f, .02f, Voice.Chime, 550, 825);
        clips[(int)GameSound.Rescue] = Cue("Resgate solicitado", .12f, .035f, Voice.Chime, 330, 440, 392);
        UseAuthored(GameSound.Click, 1f);
        UseAuthored(GameSound.Select, 1f);
        UseAuthored(GameSound.Warning, 1f);
        UseAuthored(GameSound.Critical, 1f);
        UseAuthored(GameSound.Route, .8732f);
        UseAuthored(GameSound.Delivery, .7544f);
        UseAuthored(GameSound.PhaseComplete, .6612f);
        UseAuthored(GameSound.Service, .8401f);
        UseAuthored(GameSound.Rescue, .9077f);
        RefreshVolume();
        gameObject.AddComponent<GameMusic>();
        SceneManager.sceneLoaded += SceneLoaded;
    }

    enum Voice { Tap, Chime, Alert }
    void UseAuthored(GameSound sound,float trim)
    {
        var clip=Resources.Load<AudioClip>("Audio/Effects/"+sound);
        if(clip==null)return;
        int index=(int)sound;
        Destroy(clips[index]);clips[index]=clip;authored[index]=true;authoredGain[index]=trim;
    }
    // Timbres próprios, envelopes suaves e silêncio entre os pulsos; sem sorteios no áudio.
    static AudioClip Cue(string name, float noteLength, float gap, Voice voice, params float[] notes)
    {
        const int sampleRate = 22050;
        var data = new float[Mathf.CeilToInt(notes.Length * (noteLength + gap) * sampleRate)];
        for (int i = 0; i < data.Length; i++)
        {
            float t = i / (float)sampleRate;
            int note = Mathf.Min(notes.Length - 1, (int)(t / (noteLength + gap)));
            float local = t - note * (noteLength + gap);
            if (local >= noteLength) continue;
            float attack = voice == Voice.Tap ? .003f : .008f;
            float release = Mathf.Min(.035f, noteLength * .4f);
            float envelope = Mathf.SmoothStep(0, 1, Mathf.Clamp01(local / attack))
                * Mathf.SmoothStep(0, 1, Mathf.Clamp01((noteLength - local) / release));
            if (voice != Voice.Alert) envelope *= Mathf.Exp(-local * (voice == Voice.Tap ? 55f : 12f));
            float phase = 2 * Mathf.PI * notes[note] * (voice == Voice.Tap
                ? local - .35f * local * local / (2 * noteLength) : local);
            float wave = voice == Voice.Alert
                ? (Mathf.Sin(phase) + .3f * Mathf.Sin(3 * phase) + .12f * Mathf.Sin(5 * phase)) / 1.42f
                : (Mathf.Sin(phase) + .24f * Mathf.Sin(2 * phase) + .09f * Mathf.Sin(3 * phase)) / 1.33f;
            data[i] = .3f * envelope * wave;
        }
        var clip = AudioClip.Create(name, data.Length, 1, sampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    public static void Play(GameSound sound)
    {
        if (instance == null || GamePreferences.Muted || GamePreferences.EffectsVolume <= 0) return;
        if (sound == GameSound.Click) { instance.pendingClickFrame = Time.frameCount; return; }
        instance.Emit(sound);
    }

    void Emit(GameSound sound)
    {
        int index = (int)sound;
        if (index < 0 || index >= clips.Length) return;
        float interval = sound == GameSound.Warning ? 1.2f : sound == GameSound.Critical ? .8f : .08f;
        if (Time.unscaledTime - lastPlayed[index] < interval) return;
        bool alert = sound == GameSound.Warning || sound == GameSound.Critical;
        // Um aviso comum não interrompe um alerta crítico ainda em reprodução.
        if (sound == GameSound.Warning && alertSource.isPlaying
            && Time.unscaledTime - lastPlayed[(int)GameSound.Critical] < clips[(int)GameSound.Critical].length) return;
        lastPlayed[index] = Time.unscaledTime;
        if (sound != GameSound.Click) semanticFrame = Time.frameCount;
        float gain = sound == GameSound.Click ? .38f : sound == GameSound.Select ? .5f
            : sound == GameSound.Route ? .6f : sound == GameSound.Critical ? 1.5f : .8f;
        if(authored[index])gain*=authoredGain[index];
        if (alert)
        {
            GameMusic.DuckFor(clips[index].length + .2f);
            alertSource.Stop();
            alertSource.PlayOneShot(clips[index], gain);
        }
        else source.PlayOneShot(clips[index], gain);
        ApplyVolume();
    }

    public static void RefreshVolume()
    {
        CityAmbience.RefreshSettings();
        if (instance == null || instance.source == null || instance.alertSource == null) return;
        if (GamePreferences.Muted || GamePreferences.EffectsVolume <= 0) Stop();
        instance.ApplyVolume();
    }
    void ApplyVolume()
    {
        float volume = GamePreferences.Muted ? 0 : GamePreferences.EffectsVolume;
        alertSource.volume = volume;
        source.volume = volume * (alertSource.isPlaying ? .45f : 1f);
    }
    public static void Stop()
    {
        if (instance == null) return;
        instance.pendingClickFrame = -1;
        instance.source.Stop(); instance.alertSource.Stop();
    }
    void LateUpdate()
    {
        if (pendingClickFrame < 0) return;
        bool audible = semanticFrame < pendingClickFrame && !GamePreferences.Muted && GamePreferences.EffectsVolume > 0;
        pendingClickFrame = -1;
        if (audible) Emit(GameSound.Click);
    }

    void SceneLoaded(Scene scene, LoadSceneMode mode) { BindButtons(); }
    void Update()
    {
        ApplyVolume();
        // Inclui botões criados depois do carregamento (tutorial, opções e tablet).
        if (Time.unscaledTime < bindAt) return;
        bindAt = Time.unscaledTime + .75f;
        BindButtons();
    }
    void BindButtons()
    {
        foreach (var control in FindObjectsByType<Selectable>(FindObjectsInactive.Include))
        {
            if (control is Button button && button.GetComponent<ButtonSound>() == null)
                button.gameObject.AddComponent<ButtonSound>();
            UIFocusRing.Attach(control);
        }
    }
    void OnApplicationPause(bool paused) { if (paused) PlayerPrefs.Save(); }
    void OnApplicationFocus(bool focused) { if (!focused) PlayerPrefs.Save(); }
    void OnApplicationQuit() { PlayerPrefs.Save(); }
    void OnDestroy()
    {
        if (instance != this) return;
        SceneManager.sceneLoaded -= SceneLoaded;
        for(int i=0;i<clips.Length;i++)if(clips[i]!=null&&!authored[i])Destroy(clips[i]);
        instance = null;
    }
}
