using System;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public static class FirstDayTrainingSceneSetup
{
    public static void Install()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (EditorApplication.isPlaying || scene.name != "Tutorial")
            throw new InvalidOperationException("Abra a cena Tutorial fora do modo de jogo.");
        var delivery = Object.FindAnyObjectByType<DeliveryManager>();
        var dashboard = Object.FindAnyObjectByType<CenterDashboardView>(FindObjectsInactive.Include);
        if (delivery == null || dashboard == null)
            throw new InvalidOperationException("O Tutorial precisa do Centro e dos gerenciadores da operação.");
        if (dashboard.planning == null) DeliveryPlanningSceneSetup.Install();
        RouteDraftSceneSetup.Install();

        var controller = delivery.GetComponent<FirstDayTraining>() ?? delivery.gameObject.AddComponent<FirstDayTraining>();
        if (controller.presentation != null) Object.DestroyImmediate(controller.presentation.gameObject);
        var uiRoot = new GameObject("PrimeiroDiaNaUrbanLink", typeof(RectTransform), typeof(Canvas),
            typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(GuidedTraining));
        uiRoot.layer = delivery.gridManager.mapArea.gameObject.layer;
        var canvas = uiRoot.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 90;
        var scaler = uiRoot.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = .5f;
        var view = uiRoot.GetComponent<GuidedTraining>();
        controller.presentation = view;

        var surface = Resources.Load<Sprite>("SpriteArt/surface-p-14-1.1-1A132BFF160F26FF704F9EFF");
        var line = SpriteArt.Get("line");
        var buttonSurface = UrbanVisualTheme.Current?.buttonSurface ?? line;
        var portrait = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/City/Assistant/Capi-Central.png");
        if (surface == null || line == null || portrait == null)
            throw new InvalidOperationException("Sprites do painel, do destaque ou da Capi ausentes.");
        var font = delivery.gridManager.RouteSketch.instruction.font;
        var light = UrbanLinkPalette.SoftWhite;
        var lime = UrbanLinkPalette.Lime;
        var lavender = UrbanLinkPalette.SoftWhite;

        RectTransform Rect(Transform parent, string name, float x0, float y0, float x1, float y1)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.gameObject.layer = uiRoot.layer;
            rect.anchorMin = new Vector2(x0, y0);
            rect.anchorMax = new Vector2(x1, y1);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }
        Image Image(Transform parent, string name, Sprite sprite, Color color, float x0, float y0, float x1, float y1)
        {
            var image = Rect(parent, name, x0, y0, x1, y1).gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }
        TMP_Text Label(Transform parent, string name, string caption, float x0, float y0, float x1, float y1,
            int size, Color color, bool bold = false)
        {
            var text = Rect(parent, name, x0, y0, x1, y1).gameObject.AddComponent<TextMeshProUGUI>();
            text.font = font;
            text.text = caption;
            text.fontSize = size;
            text.enableAutoSizing = true;
            text.fontSizeMin = size * .7f;
            text.fontSizeMax = size;
            text.color = color;
            text.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            text.alignment = TextAlignmentOptions.MidlineLeft;
            text.raycastTarget = false;
            return text;
        }
        Button Button(Transform parent, string name, string caption, float x0, float x1, bool primary = false)
        {
            var background = Image(parent, name, buttonSurface, primary ? lime : UrbanLinkPalette.Purple, x0, .055f, x1, .207f);
            background.type = UnityEngine.UI.Image.Type.Sliced;
            background.raycastTarget = true;
            var button = background.gameObject.AddComponent<Button>();
            button.targetGraphic = background;
            var text = Label(button.transform, "Texto", caption, .025f, .035f, .975f, .965f, 21,
                primary ? UrbanLinkPalette.DarkPurple : light, true);
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            button.gameObject.AddComponent<ButtonSound>();
            return button;
        }

        view.shades = new RectTransform[4];
        view.borders = new RectTransform[4];
        for (int i = 0; i < 4; i++)
        {
            view.shades[i] = Image(uiRoot.transform, "Sombra" + i, line, new Color(0, 0, 0, .16f), 0, 0, 0, 0).rectTransform;
            view.borders[i] = Image(uiRoot.transform, "Contorno" + i, line, lime, 0, 0, 0, 0).rectTransform;
            view.shades[i].gameObject.SetActive(false);
            view.borders[i].gameObject.SetActive(false);
        }
        var card = Image(uiRoot.transform, "PainelDaCapi", surface, Color.white, .025f, .13f, .525f, .372f);
        card.type = UnityEngine.UI.Image.Type.Sliced;
        view.card = card.rectTransform;
        view.mascotPortrait = Image(view.card, "RetratoDaCapi", portrait, Color.white, .025f, .25f, .19f, .94f);
        view.mascotPortrait.preserveAspect = true;
        view.progressLabel = Label(view.card, "Progresso", "", .205f, .845f, .905f, .95f, 22, lavender, true);
        var grip = Label(view.card, "AlcaDeArraste", ":::", .91f, .825f, .978f, .975f, 30, lavender, true);
        grip.alignment = TextAlignmentOptions.Center;
        grip.characterSpacing = 7;
        grip.raycastTarget = true;
        view.dragHandle = grip;
        view.title = Label(view.card, "Título", "Seu primeiro dia na UrbanLink", .205f, .66f, .965f, .81f, 32, lime, true);
        view.instruction = Label(view.card, "Instrução", "", .205f, .32f, .965f, .625f, 25, light);
        Image(view.card, "Trilho", line, UrbanLinkPalette.Purple, .205f, .265f, .965f, .28f);
        view.progressFill = Image(view.card, "Avanço", line, lime, .205f, .265f, .965f, .28f);
        view.progressFill.type = UnityEngine.UI.Image.Type.Filled;
        view.progressFill.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
        view.progressFill.fillAmount = 0;
        view.repeat = Button(view.card, "Repetir", "Repetir instrução", .025f, .225f);
        view.restart = Button(view.card, "Reiniciar", "Reiniciar treino", .235f, .435f);
        view.skip = Button(view.card, "Pular", "Pular tutorial", .445f, .625f);
        view.action = Button(view.card, "Ação", "Começar missão", .635f, .975f, true);
        view.actionLabel = view.action.GetComponentInChildren<TMP_Text>();

        foreach (var legacy in Object.FindObjectsByType<EditablePanelView>(FindObjectsInactive.Include))
            if (legacy.name == "TreinamentoGuiado" || legacy.name == "CartaoTreinamento")
                Object.DestroyImmediate(legacy.gameObject);
        EditorUtility.SetDirty(controller);
        EditorSceneManager.MarkSceneDirty(scene);
    }
}
