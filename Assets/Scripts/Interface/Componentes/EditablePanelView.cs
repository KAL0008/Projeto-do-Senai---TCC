using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

// Objetos reais salvos nas cenas; os controladores só fornecem dados e ações.
public sealed class EditablePanelView : MonoBehaviour
{
    [Serializable]
    public struct Element
    {
        public string key;
        public GameObject target;
    }
    [SerializeField] Element[] elements;
    readonly Dictionary<string, UnityAction> boundActions = new Dictionary<string, UnityAction>();

    void OnEnable()
    {
        // Only opaque purple panel fills: never artwork, dimmers, icons or sliders.
        foreach(var image in GetComponentsInChildren<Image>(true))
        {
            var c=image.color;var rect=image.rectTransform.rect;
            if(image.GetType()!=typeof(Image)||image.GetComponent<UIGradient>()!=null||c.a<.95f
                ||c.b<c.g+.12f||c.b<c.r||rect.width<160||rect.height<100
                ||image.GetComponent<UrbanButtonBackground>()!=null)continue;
            image.gameObject.AddComponent<UrbanButtonBackground>();
        }
        // Authored card sprites carry their purple in the texture rather than the tint.
        foreach(var element in elements)
        {
            if(element.key!="card"||element.target==null)continue;
            var image=element.target.GetComponent<Image>();
            if(image==null||image.GetType()!=typeof(Image))continue;
            if (image.sprite != null && image.sprite.name == "interface-hud") continue;
            var background=image.GetComponent<UrbanButtonBackground>();
            if(background==null)background=image.gameObject.AddComponent<UrbanButtonBackground>();
            background.UseArtworkPalette();
        }
    }

    public T Get<T>(string key) where T : Component
    {
        foreach (var element in elements)
            if (element.key == key && element.target != null)
            {
                var component = element.target.GetComponent<T>();
                if (component != null) return component;
                break;
            }
        throw new InvalidOperationException("Referência do painel ausente: " + name + " / " + key);
    }

    public Button Bind(string key, UnityAction action)
    {
        var button = Get<Button>(key);
        if (boundActions.TryGetValue(key, out var previous)) button.onClick.RemoveListener(previous);
        button.onClick.AddListener(action);
        boundActions[key] = action;
        return button;
    }

    public static EditablePanelView Show(string panelName)
    {
        foreach (var view in FindObjectsByType<EditablePanelView>(FindObjectsInactive.Include))
            if (view.name == panelName)
            {
                view.gameObject.SetActive(true);
                return view;
            }
        throw new InvalidOperationException("Painel ausente no Hierarchy da cena: " + panelName);
    }
}
