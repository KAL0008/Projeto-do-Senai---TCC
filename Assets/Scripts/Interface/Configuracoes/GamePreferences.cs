using UnityEngine;

public static class GamePreferences
{
    const string VolumeKey = "UrbanLinkFlow.Settings.EffectsVolume";
    const string MutedKey = "UrbanLinkFlow.Settings.Muted";
    const string EffectsKey = "UrbanLinkFlow.Settings.ReducedEffects";
    const string MusicKey = "UrbanLinkFlow.Settings.MusicVolume";
    const string BrightnessKey = "UrbanLinkFlow.Settings.Brightness";
    public const float DarkBrightness = .90f;
    public const float LightBrightness = 1.12f;
    public static float Brightness
    {
        get => NormalizeBrightness(PlayerPrefs.GetFloat(BrightnessKey, 1f));
        set
        {
            PlayerPrefs.SetFloat(BrightnessKey, NormalizeBrightness(value));
            ScreenBrightness.Apply();
        }
    }

    static float NormalizeBrightness(float value) => float.IsNaN(value) || float.IsInfinity(value)
        ? 1f : value < .95f ? DarkBrightness : value > 1.06f ? LightBrightness : 1f;
    public static float MusicVolume
    {
        get
        {
            float value = PlayerPrefs.GetFloat(MusicKey, .35f);
            return float.IsNaN(value) || float.IsInfinity(value) ? .35f : Mathf.Clamp01(value);
        }
        set
        {
            PlayerPrefs.SetFloat(MusicKey, float.IsNaN(value) || float.IsInfinity(value) ? .35f : Mathf.Clamp01(value));
            GameMusic.RefreshVolume();
        }
    }
    public static bool ReducedEffects
    {
        get => PlayerPrefs.GetInt(EffectsKey, 0) == 1;
        set { PlayerPrefs.SetInt(EffectsKey, value ? 1 : 0); PlayerPrefs.Save(); }
    }
    public static float EffectsVolume
    {
        get
        {
            float value = PlayerPrefs.GetFloat(VolumeKey, .65f);
            return float.IsNaN(value) || float.IsInfinity(value) ? .65f : Mathf.Clamp01(value);
        }
        set { PlayerPrefs.SetFloat(VolumeKey, float.IsNaN(value) || float.IsInfinity(value) ? .65f : Mathf.Clamp01(value)); GameAudio.RefreshVolume(); }
    }
    public static bool Muted
    {
        get => PlayerPrefs.GetInt(MutedKey, 0) == 1;
        set { PlayerPrefs.SetInt(MutedKey, value ? 1 : 0); GameAudio.RefreshVolume(); GameMusic.RefreshVolume(); }
    }
    public static void Save() { PlayerPrefs.Save(); }
}
