using System;
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class SceneInterfaceIcons
{
    static readonly Dictionary<string, CenterIcon.Kind> Icons = new Dictionary<string, CenterIcon.Kind>
    {
        ["Jogar"] = CenterIcon.Kind.Arrow,
        ["Continuar"] = CenterIcon.Kind.Arrow,
        ["Treinamento"] = CenterIcon.Kind.Training,
        ["Configurações"] = CenterIcon.Kind.Gear,
        ["ConfiguracoesDoTablet"] = CenterIcon.Kind.Gear,
        ["Configuracoes"] = CenterIcon.Kind.Gear,
        ["Créditos"] = CenterIcon.Kind.Info,
        ["Voltar ao menu"] = CenterIcon.Kind.Arrow,
        ["IniciarFase"] = CenterIcon.Kind.Arrow,
        ["ModoLivre"] = CenterIcon.Kind.City,
        ["RepetirTreinamento"] = CenterIcon.Kind.Training,
        ["Voltar"] = CenterIcon.Kind.Arrow,
        ["Concluir"] = CenterIcon.Kind.Check,
        ["EfeitosVisuais"] = CenterIcon.Kind.Bulb,
        ["AbrirCentroBotao"] = CenterIcon.Kind.Home,
        ["IniciarRotaBotao"] = CenterIcon.Kind.Arrow,
        ["ConfirmarEntrega"] = CenterIcon.Kind.Parcel,
        ["ComoJogarBotao"] = CenterIcon.Kind.Help,
        ["ConfirmarPlanejamento"] = CenterIcon.Kind.Check,
        ["GerarPercursoCompleto"] = CenterIcon.Kind.Pin,
        ["DesenharRota"] = CenterIcon.Kind.Paper,
        ["UsarRota"] = CenterIcon.Kind.Check,
        ["ReplanejarOperacao"] = CenterIcon.Kind.Pin,
        ["ConfirmarResgate"] = CenterIcon.Kind.Truck,
        ["CancelarSaida"] = CenterIcon.Kind.Arrow,
        ["ConfirmarSaida"] = CenterIcon.Kind.Warning,
        ["BotaoPausa"] = CenterIcon.Kind.Pause,
        ["Repetir"] = CenterIcon.Kind.Paper,
        ["Reiniciar"] = CenterIcon.Kind.Training,
        ["Pular"] = CenterIcon.Kind.Arrow,
        ["Ação"] = CenterIcon.Kind.Arrow
    };

    static void InstallOpenScene()
    {
        if (EditorApplication.isPlaying) return;
        var scene = EditorSceneManager.GetActiveScene();
        foreach (var root in scene.GetRootGameObjects())
            foreach (var button in root.GetComponentsInChildren<Button>(true))
                Apply(button);
        EditorSceneManager.MarkSceneDirty(scene);
    }

    public static void InstallProjectScenes()
    {
        foreach (string name in new[] { "MainMenu", "SelecionarFases", "Game", "Tutorial" })
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/" + name + ".unity");
            InstallOpenScene();
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Falha ao salvar " + name);
        }
    }

    static void Apply(Button button)
    {
        string name = button.name;
        if (!Icons.TryGetValue(name, out var kind)) return;
        var label = button.GetComponentInChildren<TMP_Text>(true);
        if (label == null || button.GetComponentInChildren<CenterIcon>(true) != null ||
            button.GetComponentInChildren<OperationsMenuGraphic>(true) != null) return;
        var sprite = CenterIcon.GetArtwork(kind.ToString());
        if (sprite == null) throw new InvalidOperationException("Ícone ausente: " + kind);
        var existing = button.GetComponentInChildren<UrbanMenuGraphic>(true);
        if (existing != null)
        {
            var settings = new SerializedObject(existing);
            var customSprite = settings.FindProperty("customSprite");
            if (customSprite.objectReferenceValue != null) return;
            customSprite.objectReferenceValue = sprite;
            settings.ApplyModifiedProperties();
            return;
        }
        var rect = label.rectTransform;
        if (rect.parent != button.transform || rect.anchorMax.x - rect.anchorMin.x < .65f) return;
        var obj = new GameObject("Ícone " + kind, typeof(RectTransform), typeof(CanvasRenderer), typeof(CenterIcon));
        Undo.RegisterCreatedObjectUndo(obj, "Adicionar ícone");
        obj.layer = button.gameObject.layer;
        obj.transform.SetParent(button.transform, false);
        var icon = obj.GetComponent<CenterIcon>();
        icon.kind = kind;
        icon.sprite = sprite;
        icon.preserveAspect = true;
        icon.raycastTarget = false;
        icon.color = button.targetGraphic != null && button.targetGraphic.color.g > .65f &&
            button.targetGraphic.color.r > .4f ? UrbanButtonStyle.Ink : CenterIcon.IconColor;
        icon.rectTransform.anchorMin = new Vector2(.04f, .26f);
        icon.rectTransform.anchorMax = new Vector2(.17f, .74f);
        icon.rectTransform.offsetMin = icon.rectTransform.offsetMax = Vector2.zero;
        if (name.StartsWith("Voltar", StringComparison.Ordinal) || name == "CancelarSaida")
            icon.rectTransform.localScale = new Vector3(-1, 1, 1);
        Undo.RecordObject(rect, "Reservar espaço para o ícone");
        rect.anchorMin = new Vector2(.19f, rect.anchorMin.y);
    }
}
