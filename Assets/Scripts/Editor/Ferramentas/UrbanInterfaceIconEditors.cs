using UnityEditor;
using UnityEditor.UI;
using UnityEngine;
using UnityEngine.UI;

internal static class InspectorButtonAppearanceMenu
{
    [MenuItem("CONTEXT/Button/Usar aparência do Inspector")]
    static void UseInspectorAppearance(MenuCommand command)
    {
        var button = (Button)command.context;
        var style = button.GetComponent<UrbanButtonStyle>();
        if (style == null) style = Undo.AddComponent<UrbanButtonStyle>(button.gameObject);
        SetFlag(style, "useInspectorAppearance");

        var motion = button.GetComponent<MenuButtonMotion>();
        if (motion != null) SetFlag(motion, "useInspectorLabel");
    }

    static void SetFlag(Component component, string property)
    {
        var settings = new SerializedObject(component);
        settings.FindProperty(property).boolValue = true;
        settings.ApplyModifiedProperties();
    }
}

[CustomEditor(typeof(CenterIcon)), CanEditMultipleObjects]
internal sealed class CenterIconEditor : ImageEditor
{
    public override void OnInspectorGUI()
    {
        base.OnInspectorGUI();
        serializedObject.Update();
        EditorGUILayout.PropertyField(serializedObject.FindProperty("kind"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("illustration"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("keepIllustrationColors"));
        serializedObject.ApplyModifiedProperties();
    }
}

[CustomEditor(typeof(UrbanMenuGraphic)), CanEditMultipleObjects]
internal sealed class UrbanMenuGraphicEditor : ImageEditor
{
    // The Inspector can repaint its preview after a scene unload destroys the icon.
    public override bool HasPreviewGUI() => target != null && base.HasPreviewGUI();

    public override GUIContent GetPreviewTitle() =>
        target != null ? base.GetPreviewTitle() : GUIContent.none;

    public override void OnInspectorGUI()
    {
        if (target == null) return;
        base.OnInspectorGUI();
        serializedObject.Update();
        EditorGUILayout.PropertyField(serializedObject.FindProperty("kind"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("customSprite"));
        serializedObject.ApplyModifiedProperties();
    }
}
