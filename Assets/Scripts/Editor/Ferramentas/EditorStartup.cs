using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class EditorStartup
{
    const string MenuPath = "Assets/Scenes/MainMenu.unity";

    static EditorStartup()
    {
        EditorApplication.delayCall += Configure;
    }

    static void Configure()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || UnityEditorInternal.InternalEditorUtility.inBatchMode)
            return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating)
        {
            EditorApplication.delayCall += Configure;
            return;
        }
        var menu = AssetDatabase.LoadAssetAtPath<SceneAsset>(MenuPath);
        if (menu == null) return;
        EditorSceneManager.playModeStartScene = menu;
        var active = SceneManager.GetActiveScene();
        if (SceneManager.sceneCount == 0 || (SceneManager.sceneCount == 1 && active.IsValid() && string.IsNullOrEmpty(active.path) && !active.isDirty))
            EditorSceneManager.OpenScene(MenuPath);
    }
}
