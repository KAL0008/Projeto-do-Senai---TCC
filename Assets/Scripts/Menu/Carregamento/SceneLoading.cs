using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class SceneLoading
{
    static DeliveryLoadingView current;
    public static bool IsBusy => current != null;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset() => current = null;

    public static bool Load(string sceneName)
    {
        if (IsBusy) return false;
        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogError("Cena ausente na lista da build: " + sceneName);
            return false;
        }

        var prefab = Resources.Load<GameObject>("UI/TelaDeCarregamento");
        if (prefab == null || prefab.GetComponentInChildren<DeliveryLoadingView>(true) == null)
        {
            Debug.LogError("O prefab da tela de carregamento está ausente ou incompleto.");
            return false;
        }

        var root = UnityEngine.Object.Instantiate(prefab);
        UnityEngine.Object.DontDestroyOnLoad(root);
        current = root.GetComponentInChildren<DeliveryLoadingView>(true);
        current.Begin(sceneName);
        current.StartCoroutine(LoadAsync(sceneName, root, current));
        return true;
    }

    static IEnumerator LoadAsync(string sceneName, GameObject root, DeliveryLoadingView view)
    {
        GamePreferences.Save();
        yield return null;

        AsyncOperation operation = null;
        try { operation = SceneManager.LoadSceneAsync(sceneName); }
        catch (Exception error) { Debug.LogException(error); }
        if (operation == null)
        {
            current = null;
            UnityEngine.Object.Destroy(root);
            yield break;
        }

        operation.allowSceneActivation = false;
        float started = Time.unscaledTime;
        while (operation.progress < .9f)
        {
            view.SetProgress(operation.progress);
            yield return null;
        }
        view.SetProgress(.9f);
        while (!GamePreferences.ReducedEffects && Time.unscaledTime - started < view.MinimumLoadingSeconds)
            yield return null;

        view.PrepareActivation();
        Time.timeScale = 1;
        operation.allowSceneActivation = true;
        yield return operation;
        yield return null;

        view.SetProgress(1);
        while (!view.IsDeliveryComplete) yield return null;
        yield return view.Finish();
        current = null;
        UnityEngine.Object.Destroy(root);
    }
}