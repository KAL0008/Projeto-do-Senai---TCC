using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

// Reconstrói somente MainMenu. Os elementos finais são salvos na cena, não criados em Start.
public static class UrbanMenuSceneBuilder
{
    const string Art = "Assets/Art/Menu/";
    static Color Lime = UrbanLinkPalette.Lime, Cream = UrbanLinkPalette.SoftWhite;
    static Color Deep = UrbanLinkPalette.Purple;
    static MainMenuController controller;

    public static void RebuildFromMenu() { if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) Rebuild(); }
    public static void Rebuild()
    {
        ImportArt();
        // Preserva o painel real da cena ao reconstruir somente a composição do menu.
        var savedMenu = SceneManager.GetSceneByPath("Assets/Scenes/MainMenu.unity");
        if (!savedMenu.isLoaded) savedMenu = EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity", OpenSceneMode.Additive);
        var options = savedMenu.GetRootGameObjects().FirstOrDefault(obj => obj.name == "Configuracoes");
        if (options == null) throw new System.Exception("Painel Configuracoes ausente na cena MainMenu.");
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        var optionsCopy = UnityEngine.Object.Instantiate(options);
        SceneManager.MoveGameObjectToScene(optionsCopy, scene);
        optionsCopy.name = "Configuracoes";
        optionsCopy.SetActive(false);
        for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
        {
            var previous = SceneManager.GetSceneAt(i);
            if (previous != scene) EditorSceneManager.CloseScene(previous, true);
        }
        SceneManager.SetActiveScene(scene);
        var camera = new GameObject("Main Camera",typeof(Camera),typeof(AudioListener));
        camera.tag="MainCamera";camera.transform.position=new Vector3(0,0,-10);
        camera.GetComponent<Camera>().clearFlags=CameraClearFlags.SolidColor;
        camera.GetComponent<Camera>().backgroundColor=UrbanLinkPalette.DarkPurple;
        camera.GetComponent<Camera>().orthographic=true;
        var events = new GameObject("EventSystem",typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
        events.AddComponent<InputSystemUIInputModule>();
#else
        events.AddComponent<StandaloneInputModule>();
#endif
        var root = new GameObject("Menu · UrbanLink Flow",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
        var canvas=root.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;
        var scaler=root.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1920,1080);scaler.matchWidthOrHeight=.5f;
        controller=root.AddComponent<MainMenuController>();
        var main=Node(root.transform,"Composição do menu",0,0,1,1);controller.menuGroup=main.gameObject.AddComponent<CanvasGroup>();
        var backdrop=Picture(main,"Fundo simples",AssetDatabase.LoadAssetAtPath<Sprite>(Art+"UrbanLink-Menu-Depot.png"),0,0,1,1);
        backdrop.preserveAspect=false;
        var fit=backdrop.gameObject.AddComponent<AspectRatioFitter>();fit.aspectMode=AspectRatioFitter.AspectMode.EnvelopeParent;fit.aspectRatio=16f/9;
        var gradient=Node(main,"Véu roxo · leitura",0,0,1,1).gameObject.AddComponent<UrbanMenuGraphic>();gradient.kind=UrbanMenuGraphic.Kind.Gradient;gradient.color=UrbanLinkPalette.WithAlpha(UrbanLinkPalette.DarkPurple, 70 / 255f);gradient.rightColor=UrbanLinkPalette.WithAlpha(UrbanLinkPalette.DarkPurple, 0 / 255f);gradient.raycastTarget=false;
        var darkBase=Box(main,"Sombra inferior",UrbanLinkPalette.WithAlpha(UrbanLinkPalette.DarkPurple, 45 / 255f),0,0,1,.04f);darkBase.raycastTarget=false;
        // Logo feito de texto real: legível, selecionável no editor e independente da arte.
        Text(main,"URBANLINK","URBANLINK",.055f,.785f,.37f,.95f,106,Cream,UrbanTypography.Role.Title);
        Text(main,"FLOW","FLOW",.055f,.675f,.30f,.825f,122,Lime,UrbanTypography.Role.Title);
        var logoRoute=Node(main,"Rota da marca",.29f,.705f,.35f,.79f).gameObject.AddComponent<UrbanMenuGraphic>();logoRoute.kind=UrbanMenuGraphic.Kind.Route;logoRoute.color=Lime;logoRoute.raycastTarget=false;
        Text(main,"Categoria","GESTÃO DE LOGÍSTICA URBANA",.058f,.635f,.39f,.68f,18,Cream,UrbanTypography.Role.Subtitle);
        Text(main,"Manifesto","Cada entrega é uma decisão.",.058f,.59f,.39f,.635f,24,Cream,UrbanTypography.Role.Body);
        controller.playButton=Action(main,"Jogar",.055f,.475f,.35f,.565f,Lime,UrbanMenuGraphic.Kind.Play,controller.OnPlayButton);
        controller.continueButton=Action(main,"Continuar",.055f,.393f,.35f,.463f,UrbanLinkPalette.Purple,UrbanMenuGraphic.Kind.Continue,controller.OnContinueButton);
        var contLabel=controller.continueButton.GetComponentInChildren<TMP_Text>();SetRect(contLabel.rectTransform,.20f,.36f,.94f,.94f);contLabel.fontSize=29;
        controller.continueHint=Text(controller.continueButton.transform,"Detalhe do progresso","Disponível após o treinamento",.20f,.04f,.95f,.43f,16,UrbanLinkPalette.SoftWhite,UrbanTypography.Role.Body);
        Action(main,"Treinamento",.055f,.312f,.35f,.382f,UrbanLinkPalette.Purple,UrbanMenuGraphic.Kind.Training,controller.OnTrainingButton,27);
        Action(main,"Configurações",.055f,.231f,.35f,.301f,UrbanLinkPalette.Purple,UrbanMenuGraphic.Kind.Settings,controller.OnSettingsButton,27);
        Action(main,"Créditos",.055f,.15f,.35f,.22f,UrbanLinkPalette.Purple,UrbanMenuGraphic.Kind.Credits,controller.OnCreditsButton,27);
        Action(main,"Sair",.055f,.069f,.23f,.125f,UrbanLinkPalette.DarkPurple,UrbanMenuGraphic.Kind.Exit,controller.OnExitButton,23);
        controller.versionText=Text(main,"Versão","PROTÓTIPO EM DESENVOLVIMENTO",.058f,.007f,.45f,.036f,14,UrbanLinkPalette.SoftWhite,UrbanTypography.Role.Body);
        // Fundo único, sem sprites decorativos sobrepostos.
        var presentation=root.AddComponent<UrbanMenuPresentation>();presentation.content=controller.menuGroup;
        BuildDialog(root.transform);
        ConfigureNavigation(main);
        EditorSceneManager.SaveScene(scene,"Assets/Scenes/MainMenu.unity");AssetDatabase.SaveAssets();
        Debug.Log("URBAN_MENU_SCENE_READY");
    }
    static void ImportArt()
    {
        AssetDatabase.Refresh();
        var importer=(TextureImporter)AssetImporter.GetAtPath(Art+"UrbanLink-Menu-Depot.png");
        importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.alphaIsTransparency=true;importer.mipmapEnabled=false;importer.maxTextureSize=4096;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.isReadable=false;importer.SaveAndReimport();
    }

    static void BuildDialog(Transform parent)
    {
        var shade=Box(parent,"Janela do menu",UrbanLinkPalette.WithAlpha(UrbanLinkPalette.DarkPurple, 228 / 255f),0,0,1,1);controller.dialogPanel=shade.gameObject;
        var panel=Box(shade.transform,"Cartão",UrbanLinkPalette.Purple,.23f,.10f,.77f,.90f);
        controller.dialogTitle=Text(panel.transform,"Título","QUEM CONECTOU ESTA CIDADE",.08f,.79f,.92f,.94f,42,Lime,UrbanTypography.Role.Title);
        controller.dialogBody=Text(panel.transform,"Conteúdo","",.09f,.21f,.91f,.79f,26,Cream,UrbanTypography.Role.Body);
        controller.dialogBody.enableAutoSizing=true;controller.dialogBody.fontSizeMin=20;controller.dialogBody.fontSizeMax=26;
        controller.dialogBackButton=Action(panel.transform,"Voltar ao menu",.09f,.07f,.91f,.17f,Lime,UrbanMenuGraphic.Kind.Continue,controller.OnBackButton,27);
        shade.gameObject.SetActive(false);
    }
    static Image Picture(Transform p,string n,Sprite sprite,float x0,float y0,float x1,float y1){var i=Node(p,n,x0,y0,x1,y1).gameObject.AddComponent<Image>();i.sprite=sprite;i.preserveAspect=true;i.raycastTarget=false;return i;}
    static Image Box(Transform p,string n,Color c,float x0,float y0,float x1,float y1){var i=Node(p,n,x0,y0,x1,y1).gameObject.AddComponent<Image>();i.color=c;i.sprite=UrbanVisualTheme.Current.buttonSurface;i.type=Image.Type.Sliced;return i;}
    static TMP_Text Text(Transform p,string n,string value,float x0,float y0,float x1,float y1,float size,Color color,UrbanTypography.Role role){var t=Node(p,n,x0,y0,x1,y1).gameObject.AddComponent<TextMeshProUGUI>();t.text=value;t.fontSize=size;t.enableAutoSizing=true;t.fontSizeMin=size*.6f;t.fontSizeMax=size;t.color=color;t.raycastTarget=false;t.alignment=TextAlignmentOptions.MidlineLeft;t.textWrappingMode=TextWrappingModes.Normal;t.overflowMode=TextOverflowModes.Overflow;UrbanTypography.Apply(t,role);return t;}
    static Button Action(Transform p,string name,float x0,float y0,float x1,float y1,Color color,UrbanMenuGraphic.Kind icon,UnityAction callback,float size=30){
        var image=Box(p,name,color,x0,y0,x1,y1);var shadow=image.gameObject.AddComponent<Shadow>();shadow.effectColor=new Color(0,0,0,.25f);shadow.effectDistance=new Vector2(0,-7);
        var b=image.gameObject.AddComponent<Button>();b.targetGraphic=image;var label=Text(b.transform,"Legenda",name,.20f,.08f,.95f,.92f,size,color==Lime?UrbanButtonStyle.Ink:Cream,UrbanTypography.Role.Subtitle);
        var symbol=Node(b.transform,"Símbolo",.04f,.23f,.14f,.77f).gameObject.AddComponent<UrbanMenuGraphic>();symbol.kind=icon;symbol.color=color==Lime?UrbanButtonStyle.Ink:Lime;symbol.raycastTarget=false;
        string artwork = icon switch
        {
            UrbanMenuGraphic.Kind.Play => "play",
            UrbanMenuGraphic.Kind.Continue => color == Lime ? "play" : "arrow",
            UrbanMenuGraphic.Kind.Exit => "arrow",
            UrbanMenuGraphic.Kind.Training => "training",
            UrbanMenuGraphic.Kind.Settings => "settings",
            UrbanMenuGraphic.Kind.Credits => "credits",
            _ => null
        };
        if (artwork != null)
            symbol.UseAuthoredArtwork(AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/SpriteArt/menu-outlined-" + artwork + ".png"));
        UnityEventTools.AddPersistentListener(b.onClick,callback);image.gameObject.AddComponent<UrbanButtonStyle>();image.gameObject.AddComponent<MenuButtonMotion>().labelSize=size;return b;
    }
    static void ConfigureNavigation(Transform parent){var buttons=parent.GetComponentsInChildren<Button>(true);for(int i=0;i<buttons.Length;i++){var nav=new Navigation{mode=Navigation.Mode.Explicit,selectOnUp=buttons[(i+buttons.Length-1)%buttons.Length],selectOnDown=buttons[(i+1)%buttons.Length]};buttons[i].navigation=nav;}}
    static RectTransform Node(Transform p,string name,float x0,float y0,float x1,float y1){var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();r.SetParent(p,false);SetRect(r,x0,y0,x1,y1);return r;}
    static void SetRect(RectTransform r,float x0,float y0,float x1,float y1){r.anchorMin=new Vector2(x0,y0);r.anchorMax=new Vector2(x1,y1);r.offsetMin=r.offsetMax=Vector2.zero;}
}

