using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

internal static class PhaseReviewPlaytest
{
static void Three() => Open(3);
static void Four() => Open(4);
static void Five() => Open(5);

    static void Open(int phase)
    {
        if (!EditorApplication.isPlaying) return;
        const string key = "UrbanLinkFlow.UnlockedPhase";
        bool existed = PlayerPrefs.HasKey(key);
        int previous = PlayerPrefs.GetInt(key);
        try
        {
            PlayerPrefs.SetInt(key, PhaseProgress.TotalPhases);
            typeof(PhaseProgress).GetField("selectedPhase", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, phase);
            typeof(PhaseProgress).GetField("freePlaySelected", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, false);
            SceneManager.sceneLoaded += Restore;
            SceneManager.LoadScene("Game");
        }
        catch
        {
            Restore(default, LoadSceneMode.Single);
            throw;
        }

        void Restore(Scene scene, LoadSceneMode mode)
        {
            SceneManager.sceneLoaded -= Restore;
            if (existed) PlayerPrefs.SetInt(key, previous);
            else PlayerPrefs.DeleteKey(key);
        }
    }
}