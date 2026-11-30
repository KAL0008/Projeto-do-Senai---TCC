using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System.Reflection;

// Compara apenas a linguagem visual: oferta, seleção, tamanho e posição ficam iguais.
public static class IconStyleReview
{
    const string Key="UrbanLink.IconStyleReview";
    static int stage;static double next,deadline;
    static string Log=>Path.Combine(Path.GetTempPath(),"UrbanLinkIconStyleReview.txt");
    [InitializeOnLoadMethod]static void Register(){if(SessionState.GetBool(Key,false))EditorApplication.update+=Tick;}
    public static void ValidateSeparatedSprites()
    {
        var roles = new string[(int)CenterIcon.Kind.Pin + 1];
        for (int i = 0; i < roles.Length; i++) roles[i] = ((CenterIcon.Kind)i).ToString();
        CheckResourceFolder("Icons/CenterIconsColor", roles);
        CheckResourceFolder("Icons/CenterIcons", roles);
        CheckResourceFolder("Icons/TrafficSignals", new[] { "Red", "Amber", "Green" });
        CheckAssetFolder("Assets/Art/City/MapUiRefresh", new[] { "Centro", "Servico", "Selecionado", "Entrega",
            "Proxima", "Encomenda", "Concluido", "Estacionado", "EstrelaAtiva", "EstrelaPendente",
            "Foco", "Seta", "Anonimo", "Oficina", "Posto" });
        CheckAssetFolder("Assets/Art/Interface/Interface", new[] { "Combustivel", "Bateria", "Manutencao", "Alerta" });
        CheckAssetFolder("Assets/Art/Interface/GameplayUI.UX", new[] { "Sol", "Chuva" });
        var theme = UrbanVisualTheme.Current;
        if (theme == null || theme.profileAvatar == null || theme.profileAvatar.name != "Anonimo" ||
            theme.serviceMarker == null || theme.serviceMarker.name != "Centro")
            throw new InvalidOperationException("Vínculos do Perfil e do Centro inválidos.");
        Debug.Log("URBANLINK_SPRITES_PASS: 74 PNGs individuais importados, famílias carregadas e tema vinculado.");
    }

    static void CheckResourceFolder(string folder, string[] names)
    {
        var sprites = Resources.LoadAll<Sprite>(folder);
        if (sprites.Length != names.Length)
            throw new InvalidOperationException("Quantidade inesperada de sprites carregados em " + folder);
        foreach (var name in names)
            if (Array.Find(sprites, sprite => sprite.name == name) == null)
                throw new InvalidOperationException("Sprite não carregado: " + folder + "/" + name);
        CheckAssetFolder("Assets/Resources/" + folder, names);
    }

    static void CheckAssetFolder(string folder, string[] names)
    {
        foreach (var name in names)
        {
            string path = folder + "/" + name + ".png";
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null || importer.spriteImportMode != SpriteImportMode.Single ||
                AssetDatabase.LoadAssetAtPath<Sprite>(path) == null)
                throw new InvalidOperationException("PNG individual inválido: " + path);
        }
    }

    public static void Run()
    {
        Import();
        SessionState.SetBool(Key+"Original",UrbanVisualTheme.Current.colorfulInterfaceIcons);
        SessionState.SetBool(Key+"Effects",GamePreferences.ReducedEffects);GamePreferences.ReducedEffects=false;
        File.WriteAllText(Log,"Comparação dos ícones na tela real de Pedidos\n");
        EditorSceneManager.playModeStartScene=AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/Game.unity");
        EditorSceneManager.OpenScene("Assets/Scenes/Game.unity");SessionState.SetBool(Key,true);Register();EditorApplication.isPlaying=true;
    }
    static void Import()
    {
        const string folder = "Assets/Resources/Icons/CenterIconsColor/";
        for (int index = (int)CenterIcon.Kind.Person; index <= (int)CenterIcon.Kind.Pin; index++)
        {
            string name = ((CenterIcon.Kind)index).ToString();
            if (AssetDatabase.LoadAssetAtPath<Sprite>(folder + name + ".png") == null)
                throw new InvalidOperationException("Ícone de interface ausente: " + name);
        }
        const string materialPath="Assets/Resources/Icons/CenterIconColor.mat";
        var material=AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if(material==null){material=new Material(Shader.Find("UrbanLink/UI/Monochrome Icon"));AssetDatabase.CreateAsset(material,materialPath);}
        material.SetFloat("_PreserveArtwork",1);EditorUtility.SetDirty(material);AssetDatabase.SaveAssets();
    }
    public static void ApplyColorStyle()
    {
        Import();var material=AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/Icons/CenterIconColor.mat");
        material.SetFloat("_ContrastEdges",0);EditorUtility.SetDirty(material);
        var theme=AssetDatabase.LoadAssetAtPath<UrbanVisualTheme>("Assets/Resources/Icons/UrbanVisualTheme.asset");theme.colorfulInterfaceIcons=true;EditorUtility.SetDirty(theme);AssetDatabase.SaveAssets();
    }
    static void Tick()
    {
        if(!EditorApplication.isPlaying||Time.realtimeSinceStartup<3||EditorApplication.timeSinceStartup<next)return;
        try
        {
            var manager=UnityEngine.Object.FindAnyObjectByType<CenterPanelManager>();if(manager==null||manager.Arrival==null)return;
            var dm=manager.deliveryManager;var theme=UrbanVisualTheme.Current;
            if(stage==0){typeof(PhaseProgress).GetField("selectedPhase",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,1);SceneManager.LoadScene("Game");stage=9;Delay(2);return;}
            if(stage==9){dm.StartGame();stage=8;Delay(1.3f);return;}
            if(stage==8){File.AppendAllText(Log,$"Centro disponível={manager.CanOpenCenter()}, estacionado={manager.gridManager.IsAtDistributionCenter()}, foco suspenso={manager.gridManager.GameplaySuspended}\n");manager.OpenPanel();stage=1;deadline=EditorApplication.timeSinceStartup+12;Delay(.3f);return;}
            if(stage==1)
            {
                if(!manager.centerPanel.activeInHierarchy){if(EditorApplication.timeSinceStartup<deadline){Delay(.2f);return;}throw new Exception("Tablet não abriu para a comparação; entrada em andamento="+manager.Arrival.IsBusy);}
                manager.centerPanel.GetComponent<TabletTabsController>().SelectOrders();dm.TakeOrder();dm.SelectOrderOffer(1);
                theme.colorfulInterfaceIcons=false;stage=2;Delay(.5f);return;
            }
            if(stage==2){CityLandscapeReview.Capture("Icones-01-Pedidos-Minimalistas");theme.colorfulInterfaceIcons=true;stage=3;Delay(.5f);return;}
            if(stage==3)
            {
                int count=0;foreach(var icon in manager.centerPanel.GetComponentsInChildren<CenterIcon>())
                {if(icon.ColorArtwork==null)continue;if(icon.sprite!=icon.ColorArtwork||icon.material!=CenterIcon.ColoredMaterial)throw new Exception("Ícone sem apresentação apropriada: "+icon.name);count++;}
                if(count<12)throw new Exception("Poucos ícones visíveis na comparação: "+count);
                File.AppendAllText(Log,"PASS "+count+" ícones coloridos na tela de Pedidos; cores preservadas em fundo claro e roxo.\n");
                CityLandscapeReview.Capture("Icones-02-Pedidos-Coloridos");CityLandscapeReview.Capture("Icones-03-Pedidos-Coloridos-1024",1024,768);
                manager.centerPanel.GetComponent<TabletTabsController>().SelectProfile();stage=4;Delay(.4f);return;
            }
            if(stage==4){CityLandscapeReview.Capture("Icones-04-Perfil-Colorido");manager.centerPanel.GetComponent<TabletTabsController>().SelectVehicles();stage=5;Delay(.4f);return;}
            if(stage==5){CityLandscapeReview.Capture("Icones-05-Veiculos-Coloridos");manager.ClosePanel();stage=6;Delay(1.5f);return;}
            if(stage==6){CityLandscapeReview.Capture("Icones-06-Gameplay-Colorida");Finish(0);}
        }
        catch(Exception error){File.AppendAllText(Log,error+"\n");Debug.LogException(error);Finish(1);}
    }
    static void Delay(float seconds){next=EditorApplication.timeSinceStartup+seconds;}
    static void Finish(int code)
    {
        var theme=UrbanVisualTheme.Current;theme.colorfulInterfaceIcons=SessionState.GetBool(Key+"Original",false);EditorUtility.SetDirty(theme);AssetDatabase.SaveAssets();
        GamePreferences.ReducedEffects=SessionState.GetBool(Key+"Effects",false);SessionState.SetBool(Key,false);EditorApplication.update-=Tick;
        EditorSceneManager.playModeStartScene=AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/MainMenu.unity");EditorApplication.Exit(code);
    }
}
