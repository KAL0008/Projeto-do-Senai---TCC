using System;
using UnityEngine;

[Serializable]
public class PhaseAttemptRecord
{
    public int version = 1;
    public int phase;
    public int stars;
    public float onTime;
    public float costPercent;
    public float co2PerOrder;
    public float trafficPercent;

    public bool IsBetterThan(PhaseAttemptRecord other)
    {
        if (other == null) return true;
        if (stars != other.stars) return stars > other.stars;
        if (!Mathf.Approximately(onTime, other.onTime)) return onTime > other.onTime;
        if (!Mathf.Approximately(costPercent, other.costPercent)) return costPercent < other.costPercent;
        if (!Mathf.Approximately(co2PerOrder, other.co2PerOrder)) return co2PerOrder < other.co2PerOrder;
        return trafficPercent < other.trafficPercent && !Mathf.Approximately(trafficPercent, other.trafficPercent);
    }

    static string Key(int number) => "UrbanLinkFlow.BestAttempt.Phase" + number;

    public static PhaseAttemptRecord Load(int number)
    {
        if (number < 1 || number > PhaseProgress.TotalPhases) return null;
        return Read(Key(number), number) ?? Read(Key(number) + ".Backup", number);
    }

    static PhaseAttemptRecord Read(string key, int number)
    {
        string json = PlayerPrefs.GetString(key, "");
        if (string.IsNullOrEmpty(json)) return null;
        try
        {
            var result = JsonUtility.FromJson<PhaseAttemptRecord>(json);
            return result != null && result.phase == number && result.IsValid() ? result : null;
        }
        catch (ArgumentException) { return null; }
    }

    bool IsValid() => version == 1 && phase >= 1 && phase <= PhaseProgress.TotalPhases
        && stars >= 0 && stars <= 5 && Percent(onTime) && Percent(trafficPercent)
        && NonNegative(costPercent) && NonNegative(co2PerOrder);
    static bool NonNegative(float value) => !float.IsNaN(value) && !float.IsInfinity(value) && value >= 0;
    static bool Percent(float value) => NonNegative(value) && value <= 100;

    public static int BestStars(int number) => Mathf.Max(Load(number)?.stars ?? 0,
        Mathf.Clamp(PlayerPrefs.GetInt("UrbanLinkFlow.BestStars.Phase" + number, 0), 0, 5));

    public void Save()
    {
        if (!IsValid() || !IsBetterThan(Load(phase))) return;
        string json = JsonUtility.ToJson(this);
        PlayerPrefs.SetString(Key(phase), json);
        PlayerPrefs.SetString(Key(phase) + ".Backup", json);
        PlayerPrefs.SetInt("UrbanLinkFlow.BestStars.Phase" + phase, Mathf.Max(BestStars(phase), stars));
        PlayerPrefs.Save();
    }
}
