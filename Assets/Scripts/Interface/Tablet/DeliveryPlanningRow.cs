using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class DeliveryPlanningRow : MonoBehaviour,IBeginDragHandler,IDragHandler,IEndDragHandler
{
    public DeliveryPlanningView owner;
    public TMP_Text caption;
    public Button select,locate,up,down;
    public Image surface;
    public int Index {get;private set;}
    void Start()
    {
        select.onClick.AddListener(()=>owner.Select(Index));
        locate.onClick.AddListener(()=>owner.Locate(Index));
        up.onClick.AddListener(()=>owner.Move(Index,Index-1));
        down.onClick.AddListener(()=>owner.Move(Index,Index+1));
    }
    public void Display(int index,DeliveryPlanning.Stop stop,int count,bool editable,bool selected)
    {
        Index=index;
        string arrival=float.IsInfinity(stop.arrivalSeconds)?"indisponível":"~"+stop.arrivalSeconds.ToString("0.0")+" s";
        caption.text="<b>Parada "+(index+1)+" · Entrega "+stop.destination.DeliveryNumber+"</b>  ·  "+stop.spaces+" espaço(s)"
            +"\n<size=85%>Chegada: "+arrival+" · prazo: "+Mathf.CeilToInt(stop.deadline)+" s · "+CenterDashboardView.Currency(stop.payment)+"</size>";
        surface.color = selected ? UrbanLinkPalette.Lime : UrbanLinkPalette.Purple;
        // The selection changes the outline; the button behind the label stays purple.
        caption.color = UrbanLinkPalette.SoftWhite;
        select.GetComponent<UrbanButtonStyle>()?.SetLabelColor(caption.color);
        select.interactable=locate.interactable=editable;
        up.interactable=editable&&index>0;down.interactable=editable&&index<count-1;
    }
    public void OnBeginDrag(PointerEventData e){if(e.button==PointerEventData.InputButton.Left)owner.BeginDrag(this,e);}
    public void OnDrag(PointerEventData e){owner.Drag(e);}
    public void OnEndDrag(PointerEventData e){owner.EndDrag(e);}
}
