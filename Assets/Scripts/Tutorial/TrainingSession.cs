using UnityEngine;
using UnityEngine.SceneManagement;

public static class TrainingSession
{
    const string StatusKey = "UrbanLinkFlow.FirstDay.v2.Seen";
    public static void Signal(string action) { if (Active) FirstDayTraining.Observe(action); }
    static bool skipIntro;
    public static bool Active => SceneManager.GetActiveScene().name == "Tutorial";
    public static bool Seen => PlayerPrefs.GetInt(StatusKey, 0) > 0;
    public static bool Completed => PlayerPrefs.GetInt(StatusKey, 0) == 2;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset() { skipIntro = false; }
    public static void Replay() { SceneLoading.Load("Tutorial"); }
    public static void Finish(bool completed)
    {
        PlayerPrefs.SetInt(StatusKey, Mathf.Max(PlayerPrefs.GetInt(StatusKey, 0), completed ? 2 : 1));
        PlayerPrefs.Save();
    }
    public static void StartPhaseOne()
    {
        Finish(false);
        if (!PhaseProgress.SelectPhase(1)) return;
        skipIntro = true;
        if (!SceneLoading.Load("Game")) skipIntro = false;
    }
    public static bool ConsumeIntroSkip()
    {
        bool result = skipIntro;
        skipIntro = false;
        return result;
    }
}
