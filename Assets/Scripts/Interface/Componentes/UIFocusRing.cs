using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// Foco discreto nos controles; o mapa já possui seus próprios marcadores.
public sealed class UIFocusRing : Image
{
    Selectable owner;
    bool showing;
    static bool keyboardNavigation;
    public static void Attach(Selectable control)
    {
        if (control == null || control.GetComponent<GridCell>() != null
            || control.transform.Find("FocoAcessivel") != null) return;
        var ring = new GameObject("FocoAcessivel", typeof(RectTransform), typeof(CanvasRenderer), typeof(UIFocusRing)).GetComponent<UIFocusRing>();
        ring.transform.SetParent(control.transform, false);
        ring.rectTransform.anchorMin = Vector2.zero;
        ring.rectTransform.anchorMax = Vector2.one;
        ring.rectTransform.offsetMin = ring.rectTransform.offsetMax = Vector2.zero;
        ring.raycastTarget = false;
        ring.owner = control;
    }
    void LateUpdate()
    {
#if ENABLE_INPUT_SYSTEM
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) keyboardNavigation = false;
        else if (Keyboard.current != null && (Keyboard.current.tabKey.wasPressedThisFrame
            || Keyboard.current.upArrowKey.wasPressedThisFrame || Keyboard.current.downArrowKey.wasPressedThisFrame
            || Keyboard.current.leftArrowKey.wasPressedThisFrame || Keyboard.current.rightArrowKey.wasPressedThisFrame)) keyboardNavigation = true;
#elif ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetMouseButtonDown(0)) keyboardNavigation = false;
        else if (Input.GetKeyDown(KeyCode.Tab) || Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.DownArrow)
            || Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.RightArrow)) keyboardNavigation = true;
#endif
        bool visible = keyboardNavigation && owner != null && owner.IsInteractable() && EventSystem.current != null
            && EventSystem.current.currentSelectedGameObject == owner.gameObject;
        if (visible == showing) return;
        showing = visible;
        SetVerticesDirty();
    }
    // The child draws the focus line. The container must never draw Image's
    // default white rectangle, including the frame it becomes active.
    protected override void OnPopulateMesh(VertexHelper mesh) => mesh.Clear();

    void Update(){parts??=new SpriteParts(rectTransform);parts.Begin();if(showing&&owner!=null&&owner.targetGraphic!=null){float pixel=1f/Mathf.Max(.1f,canvas!=null?canvas.scaleFactor:1);var area=rectTransform.rect;float half=Mathf.Min(area.width*.27f,55*pixel);bool bright=owner.targetGraphic.color.g>.6f&&owner.targetGraphic.color.r>.4f;parts.Line(new Vector2(area.center.x-half,area.yMin+5*pixel),new Vector2(area.center.x+half,area.yMin+5*pixel),2*pixel,bright?UrbanLinkPalette.DarkPurple:UrbanLinkPalette.Lime);}parts.End();}
 SpriteParts parts;
}
