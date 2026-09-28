using UnityEngine;

public static class PhaseProgress
{
    public const int TotalPhases = 5;
    private const string UnlockedKey = "UrbanLinkFlow.UnlockedPhase";
    private const string CompletedKey = "UrbanLinkFlow.CompletedPhase";
    private static int selectedPhase = 1;

    public static int HighestUnlockedPhase => Mathf.Clamp(PlayerPrefs.GetInt(UnlockedKey, 1), 1, TotalPhases);
    public static int HighestCompletedPhase => Mathf.Clamp(PlayerPrefs.GetInt(CompletedKey, 0), 0, TotalPhases);
    public static int SelectedPhase => Mathf.Clamp(selectedPhase, 1, HighestUnlockedPhase);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSessionSelection()
    {
        selectedPhase = 1;
    }

    public static bool IsUnlocked(int phase)
    {
        return phase >= 1 && phase <= TotalPhases && phase <= HighestUnlockedPhase;
    }

    public static bool SelectPhase(int phase)
    {
        if (!IsUnlocked(phase)) return false;
        selectedPhase = phase;
        return true;
    }

    public static void CompletePhase(int phase)
    {
        if (!IsUnlocked(phase)) return;
        PlayerPrefs.SetInt(CompletedKey, Mathf.Max(HighestCompletedPhase, phase));
        PlayerPrefs.SetInt(UnlockedKey, Mathf.Max(HighestUnlockedPhase, Mathf.Min(TotalPhases, phase + 1)));
        PlayerPrefs.Save();
    }
}