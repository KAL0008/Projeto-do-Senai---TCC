using UnityEngine;

public static class PhaseProgress
{
    public const int TotalPhases = 5;
    private const string UnlockedKey = "UrbanLinkFlow.UnlockedPhase";
    private const string CompletedKey = "UrbanLinkFlow.CompletedPhase";
    private const string LastKey = "UrbanLinkFlow.LastPlayedPhase";
    private const string SnapshotKey = "UrbanLinkFlow.Progress.v1";
    private static int selectedPhase;
    private static bool freePlaySelected;
    public static bool FreePlayUnlocked=>HighestCompletedPhase>=TotalPhases;
    public static bool FreePlaySelected=>freePlaySelected&&FreePlayUnlocked;
    public static bool SelectFreePlay()
    {
        if(!FreePlayUnlocked)return false;
        selectedPhase=TotalPhases;freePlaySelected=true;return true;
    }

    [System.Serializable]
    class ProgressData
    {
        public int version = 1;
        public int unlocked = 1;
        public int completed;
        public int lastPlayed = 1;
    }

    static ProgressData ReadSnapshot(string key)
    {
        try
        {
            var data = JsonUtility.FromJson<ProgressData>(PlayerPrefs.GetString(key, ""));
            return data != null && data.version == 1 && data.unlocked >= 1 && data.unlocked <= TotalPhases
                && data.completed >= 0 && data.completed <= TotalPhases && data.lastPlayed >= 1
                && data.lastPlayed <= data.unlocked ? data : null;
        }
        catch (System.ArgumentException) { return null; }
    }

    static ProgressData Read()
    {
        var data = ReadSnapshot(SnapshotKey) ?? ReadSnapshot(SnapshotKey + ".Backup") ?? new ProgressData();
        // Migra dados antigos sem apagar desbloqueios ou recordes.
        int completed = PlayerPrefs.GetInt(CompletedKey, 0);
        int unlocked = PlayerPrefs.GetInt(UnlockedKey, 1);
        if (completed >= 0 && completed <= TotalPhases) data.completed = Mathf.Max(data.completed, completed);
        if (unlocked >= 1 && unlocked <= TotalPhases) data.unlocked = Mathf.Max(data.unlocked, unlocked);
        data.unlocked = Mathf.Max(data.unlocked, Mathf.Min(TotalPhases, data.completed + 1));
        int last = PlayerPrefs.GetInt(LastKey, data.lastPlayed);
        if (last >= 1 && last <= data.unlocked) data.lastPlayed = last;
        return data;
    }

    static void Write(ProgressData data)
    {
        string json = JsonUtility.ToJson(data);
        PlayerPrefs.SetString(SnapshotKey, json);
        PlayerPrefs.SetString(SnapshotKey + ".Backup", json);
        PlayerPrefs.SetInt(UnlockedKey, data.unlocked);
        PlayerPrefs.SetInt(CompletedKey, data.completed);
        PlayerPrefs.SetInt(LastKey, data.lastPlayed);
        PlayerPrefs.Save();
    }

    public static int HighestUnlockedPhase => Read().unlocked;
    public static int HighestCompletedPhase => Read().completed;
    public static int LastPlayedPhase => Read().lastPlayed;
    public static int SelectedPhase => Mathf.Clamp(selectedPhase == 0 ? LastPlayedPhase : selectedPhase, 1, HighestUnlockedPhase);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSessionSelection()
    {
        selectedPhase = 0;freePlaySelected=false;
    }

    public static bool IsUnlocked(int phase)
    {
        return phase >= 1 && phase <= TotalPhases && phase <= HighestUnlockedPhase;
    }

    public static bool SelectPhase(int phase)
    {
        if (!IsUnlocked(phase)) return false;
        selectedPhase = phase;freePlaySelected=false;
        var data = Read();
        data.lastPlayed = phase;
        Write(data);
        return true;
    }

    public static void CompletePhase(int phase)
    {
        if (!IsUnlocked(phase)) return;
        var data = Read();
        data.completed = Mathf.Max(data.completed, phase);
        data.unlocked = Mathf.Max(data.unlocked, Mathf.Min(TotalPhases, phase + 1));
        Write(data);
    }
}
