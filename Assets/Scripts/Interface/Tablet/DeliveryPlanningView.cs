using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Serialized scene UI. Does not create panels or artwork at runtime.
[DefaultExecutionOrder(300)]
public sealed class DeliveryPlanningView : MonoBehaviour
{
    public DeliveryPlanning planning;
    public TMP_Text heading,summary,notice;
    public TMP_Text pageTitle,pageSubtitle;
    public string originalTitle,originalSubtitle;
    public Button suggest,viewMap;
    public DeliveryPlanningRow[] rows;
    int dragFrom=-1,dragTo=-1;float refreshAt;
    void Start()
    {
        suggest.onClick.AddListener(()=>{if(planning.Suggest())Refresh();});
        viewMap.onClick.AddListener(()=>{if(planning.Current.stops.Count>0)Locate(Mathf.Max(0,planning.SelectedIndex));});
    }
    void OnEnable(){refreshAt=0;dragFrom=dragTo=-1;if(pageTitle!=null)pageTitle.text="Planeje suas entregas";if(pageSubtitle!=null)pageSubtitle.text="Organize a sequência e confira as estimativas antes de preparar sua rota.";}
    void OnDisable(){dragFrom=dragTo=-1;if(pageTitle!=null)pageTitle.text=originalTitle;if(pageSubtitle!=null)pageSubtitle.text=originalSubtitle;}
    void Update(){if(planning!=null&&dragFrom<0&&Time.unscaledTime>=refreshAt)Refresh();}
    public void Refresh()
    {
        if(planning==null)return;
        planning.Refresh();refreshAt=Time.unscaledTime+2;
        var state=planning.Current;int count=state.stops.Count;
        heading.text="ORGANIZE AS ENTREGAS  ·  "+state.vehicle;
        for(int i=0;i<rows.Length;i++)
        {
            bool active=i<count;rows[i].gameObject.SetActive(active);
            if(active)rows[i].Display(i,state.stops[i],count,planning.CanEdit,i==planning.SelectedIndex);
        }
        suggest.interactable=planning.CanEdit&&count>1;viewMap.interactable=planning.CanEdit&&count>0;
        var total=state.total;
        summary.text="<b>ESTIMATIVA COM RETORNO AO CENTRO</b>\n";
        if(!state.reachable||!state.returnAvailable)summary.text+="Percurso indisponível.\n\n";
        else summary.text+="<b>~"+total.seconds.ToString("0.0")+" s</b>  ·  "+total.cells+" trechos\n"
            +"Percurso: "+CenterDashboardView.Currency(total.cost)+"\nCO₂: "+total.co2.ToString("0.#")+" g\n"
            +"Desgaste previsto: +"+total.wear+"%\n"
            +(state.energyLabel.Length>0?state.energyLabel+": ~"+state.energyRequired.ToString("0.#")+"% / "+state.energyAvailable.ToString("0.#")+"% disponível\n":"Bicicleta: sem consumo de combustível.\n")
            +"Receita prevista: "+CenterDashboardView.Currency(state.revenue)
            +"\nResultado estimado: "+CenterDashboardView.Currency(state.revenue-total.cost);
        notice.text=state.warning;
    }
    public void Select(int index){planning.SelectStop(index);Refresh();}
    public void Locate(int index){planning.Locate(index);}
    public void Move(int from,int to){if(planning.MoveStop(from,to))Refresh();}
    public void BeginDrag(DeliveryPlanningRow row,PointerEventData e)
    {
        if(!planning.CanEdit)return;dragFrom=dragTo=row.Index;e.eligibleForClick=false;
    }
    public void Drag(PointerEventData e)
    {
        if(dragFrom<0)return;
        foreach(var row in rows)
            if(row.gameObject.activeInHierarchy&&RectTransformUtility.RectangleContainsScreenPoint((RectTransform)row.transform,e.position,e.pressEventCamera))dragTo=row.Index;
        notice.text="Mover parada "+(dragFrom+1)+" para a posição "+(dragTo+1)+". Solte para reorganizar.";
        e.eligibleForClick=false;
    }
    public void EndDrag(PointerEventData e)
    {
        if(dragFrom<0)return;int from=dragFrom,to=dragTo;dragFrom=dragTo=-1;
        bool inside=RectTransformUtility.RectangleContainsScreenPoint((RectTransform)transform,e.position,e.pressEventCamera);
        if(inside&&planning.CanEdit)planning.MoveStop(from,to);
        Refresh();
    }
}
