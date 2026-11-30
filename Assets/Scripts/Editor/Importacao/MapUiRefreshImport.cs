using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Vincula os PNGs individuais do mapa ao tema e às cenas.
public static class MapUiRefreshImport
{
    public const string Folder="Assets/Art/City/MapUiRefresh/";
    public static void Apply()
    {
        Sprite Get(string name)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Folder + name + ".png");
            if (sprite == null) throw new InvalidOperationException("Ícone do mapa ausente: " + name);
            return sprite;
        }
        var theme=AssetDatabase.LoadAssetAtPath<UrbanVisualTheme>("Assets/Resources/Icons/UrbanVisualTheme.asset");
        theme.profileAvatar=Get("Anonimo");theme.workshopMarker=Get("Oficina");theme.fuelMarker=Get("Posto");
        theme.serviceMarker=Get("Centro");theme.supportMarker=Get("Servico");theme.selectedMarker=Get("Selecionado");
        theme.deliveryMarker=Get("Entrega");theme.deliveryMarkerActive=Get("Proxima");theme.parcelIcon=Get("Encomenda");
        theme.arrivalCheck=Get("Concluido");theme.arrivalParking=Get("Estacionado");
        theme.starEarned=Get("EstrelaAtiva");theme.starPending=Get("EstrelaPendente");theme.focusRing=Get("Foco");theme.routeArrow=Get("Seta");
        EditorUtility.SetDirty(theme);AssetDatabase.SaveAssets();
        foreach(string sceneName in new[]{"Game","Tutorial"})
        {
            var scene=EditorSceneManager.OpenScene("Assets/Scenes/"+sceneName+".unity");
            var avatar=scene.GetRootGameObjects().SelectMany(root=>root.GetComponentsInChildren<Image>(true)).Single(image=>image.name=="Avatar");
            avatar.sprite=theme.profileAvatar;avatar.preserveAspect=true;avatar.raycastTarget=false;
            var previous=scene.GetRootGameObjects().FirstOrDefault(root=>root.name=="SelecaoDeAvatar");if(previous!=null)UnityEngine.Object.DestroyImmediate(previous);
            var button=avatar.GetComponent<Button>();if(button!=null)UnityEngine.Object.DestroyImmediate(button);
            var caption=avatar.transform.Find("TrocarAvatar");if(caption!=null)UnityEngine.Object.DestroyImmediate(caption.gameObject);
            EditorSceneManager.SaveScene(scene);
        }
    }
}
