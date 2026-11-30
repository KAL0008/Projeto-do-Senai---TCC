using UnityEngine;
using UnityEngine.EventSystems;
public sealed class HudToolHint : MonoBehaviour,IPointerEnterHandler,IPointerExitHandler,ISelectHandler,IDeselectHandler,IPointerClickHandler
{
    public CornerGameplayHud hud;public string caption;
    public void OnPointerEnter(PointerEventData e){hud.ShowHint(caption);}
    public void OnPointerExit(PointerEventData e){hud.HideHint();}
    public void OnSelect(BaseEventData e){hud.ShowHint(caption);}
    public void OnDeselect(BaseEventData e){hud.HideHint();}
    public void OnPointerClick(PointerEventData e){hud.HideHint();}
    void OnDisable(){if(hud!=null)hud.HideHint();}
}

