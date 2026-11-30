using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Authored scene panel, populated from recorded operation data only.
public sealed class OperationReportView : MonoBehaviour
{
    public TMP_Text title,context,plannedHeading,analysis;
    public TMP_Text[] planned,actual;
    public Button closeButton,previousPlan,nextPlan;
    static OperationReportView opened;static int closedFrame=-1;
    public static bool BlocksInput=>opened!=null||closedFrame==Time.frameCount;
    DeliveryPlanning owner;DeliveryPlanning.Operation operation;int planIndex;float previousScale;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset(){opened=null;closedFrame=-1;}
    void Start()
    {
        closeButton.onClick.AddListener(Close);
        previousPlan.onClick.AddListener(()=>Change(-1));
        nextPlan.onClick.AddListener(()=>Change(1));
        ApplyContrast();
    }

    void ApplyContrast()
    {
        var panel=title.transform.parent;
        GameplayBackgroundSkin.Surface(panel,GameplayBackgroundSkin.Cyan);
        if(TryGetComponent<Image>(out var backdrop))
            backdrop.color=new Color32(9,6,18,185);

        var subdued=new Color32(222,214,235,255);
        title.color=UrbanLinkPalette.SoftWhite;
        title.fontStyle|=FontStyles.Bold;
        context.color=subdued;
        analysis.color=subdued;
        plannedHeading.color=GameplayBackgroundSkin.Cyan;
        var achievedHeading=panel.Find("Realizado")?.GetComponent<TMP_Text>();
        if(achievedHeading!=null)achievedHeading.color=GameplayBackgroundSkin.Lime;
        for(int i=0;i<actual.Length;i++)
        {
            actual[i].color=GameplayBackgroundSkin.Lime;
            actual[i].fontStyle|=FontStyles.Bold;
            planned[i].color=UrbanLinkPalette.SoftWhite;
            if(i%2!=0)continue;
            var reference=actual[i].rectTransform;
            var stripe=new GameObject("Fundo do indicador",typeof(RectTransform),typeof(CanvasRenderer),typeof(Image));
            stripe.layer=panel.gameObject.layer;
            var rect=(RectTransform)stripe.transform;
            rect.SetParent(panel,false);rect.SetSiblingIndex(1);
            rect.anchorMin=new Vector2(.045f,reference.anchorMin.y);
            rect.anchorMax=new Vector2(.955f,reference.anchorMax.y);
            rect.offsetMin=rect.offsetMax=Vector2.zero;
            var image=stripe.GetComponent<Image>();
            image.color=new Color32(182,159,231,18);image.raycastTarget=false;
        }
        GameplayBackgroundSkin.ButtonSurface(previousPlan,GameplayBackgroundSkin.Cyan);
        GameplayBackgroundSkin.ButtonSurface(nextPlan,GameplayBackgroundSkin.Cyan);
        GameplayBackgroundSkin.ButtonSurface(closeButton,GameplayBackgroundSkin.Lime,true);
        var caption=closeButton.GetComponentInChildren<TMP_Text>();
        if(caption!=null)caption.color=UrbanLinkPalette.DarkPurple;
    }
    public void Show(DeliveryPlanning model,DeliveryPlanning.Operation completed)
    {
        if(completed==null||completed.plans.Count==0)return;
        owner=model;operation=completed;planIndex=0;previousScale=Time.timeScale;opened=this;
        gameObject.SetActive(true);transform.SetAsLastSibling();Time.timeScale=0;Refresh();
    }
    void Change(int delta){planIndex=Mathf.Clamp(planIndex+delta,0,operation.plans.Count-1);Refresh();}
    void Refresh()
    {
        var record=operation.plans[planIndex];var estimate=record.estimate;
        title.text="Resultado da operação";
        context.text=operation.delivered+" entrega(s) · retorno ao Centro concluído · "+record.vehicle;
        plannedHeading.text=planIndex==0?"PLANO ORIGINAL":"REVISÃO "+planIndex;
        planned[0].text="~"+estimate.seconds.ToString("0.0")+" s";actual[0].text=operation.seconds.ToString("0.0")+" s";
        planned[1].text=estimate.cells+" trechos";actual[1].text=operation.cells+" trechos";
        planned[2].text=CenterDashboardView.Currency(estimate.cost);actual[2].text=CenterDashboardView.Currency(operation.actualCost);
        planned[3].text=record.predictedOnTime+" no prazo";actual[3].text=operation.onTime+" de "+operation.delivered;
        planned[4].text=estimate.co2.ToString("0.#")+" g";actual[4].text=operation.co2.ToString("0.#")+" g";
        planned[5].text="+"+estimate.wear+"%";actual[5].text="+"+operation.wear.ToString("0.#")+"%";
        string text=operation.cells<=estimate.cells?"O percurso realizado ficou dentro da distância prevista.":"Foram percorridos "+(operation.cells-estimate.cells)+" trechos além da previsão.";
        if(operation.trafficWaitSeconds>=1)text+=" Foram registrados "+operation.trafficWaitSeconds.ToString("0.0")+" s aguardando passagem no trânsito.";
        if(operation.onTime<operation.delivered)text+=" Revise o tempo total e a ordem das paradas para reduzir o risco de atraso.";
        text+="\n"+operation.plans.Count+" plano(s) confirmado(s). Compare o original e as revisões pelas setas. Custos previstos incluem serviços desenhados; os reais incluem serviços e penalidades registrados.";
        if (TrainingSession.Active) text = "Capi: compare o tempo e o custo previstos com os valores reais. Depois, feche o relatório para seguir. " + text;
        analysis.text=text;previousPlan.interactable=planIndex>0;nextPlan.interactable=planIndex+1<operation.plans.Count;
    }
    public void Close()
    {
        if(opened!=this)return;opened=null;closedFrame=Time.frameCount;Time.timeScale=previousScale;
        gameObject.SetActive(false);TrainingSession.Signal("operation.report.closed");owner?.deliveries.CompletePhaseAfterOperation();
    }
    void OnDestroy(){if(opened==this){opened=null;Time.timeScale=previousScale;}}
}
