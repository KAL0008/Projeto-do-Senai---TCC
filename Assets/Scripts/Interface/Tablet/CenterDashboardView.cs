using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Presentation only: values come from the existing operation and vehicle managers.
[DefaultExecutionOrder(250)]
public sealed class CenterDashboardView : MonoBehaviour
{
    [Header("Textos da aba Veículos")]
    [SerializeField] string useVehicleText = "Usar veículo";
    [SerializeField] string purchaseVehiclePrefix = "Comprar e usar · ";
    [Header("Cores dos ícones das abas")]
    [SerializeField] Color selectedTabIconColor = UrbanLinkPalette.DarkPurple;
    [SerializeField] Color idleTabIconColor = UrbanLinkPalette.SoftWhite;
    public CenterPanelView panel;
    public TabletTabsController tabs;
    public TMP_Text[] summary;
    public TMP_Text phaseBadge, phaseTitle, phaseDescription, phaseCount, goals, phaseTip;
    public TMP_Text vehicleTitle, vehicleTag, vehicleNotice;
    public TMP_Text[] vehicleStats, previewBadges;
    public GameObject vehicleArt, vehicleStatsRoot;
    public GameObject vehicleNoticeIcon;
    public ScrollRect details;
    public Button detailsButton;
    public TMP_Text detailsButtonLabel;
    public TMP_Text historyTitle, historySubtitle, historyEmpty;
    public TMP_Text[] historySummary;
    public RectTransform historyContent;
    public CenterHistoryRow historyTemplate;
    public CenterIcon[] tabIcons,goalIcons,goalChecks;
    public TMP_Text[] goalLabels,goalValues,goalLimits,vehicleLabels;
    public TMP_Text cargoVehicle,orderTiming;
    public CenterSurface[] vehicleCards;
    public DeliveryPlanningView planning;
    readonly List<CenterHistoryRow> rows=new List<CenterHistoryRow>();
    bool expanded;
    Transform orderSummaryParent;
    Vector2 orderMin,orderMax,orderOffsetMin,orderOffsetMax;
    float orderFontMin,orderFontMax;
    TextAlignmentOptions orderAlignment;
    bool cargoPresentation;
    void CacheOrderSummary()
    {
        if(orderSummaryParent!=null||panel==null||panel.deliveryManager==null)return;
        var text=panel.deliveryManager.orderPreviewText;if(text==null)return;
        var rect=text.rectTransform;orderSummaryParent=rect.parent;
        orderMin=rect.anchorMin;orderMax=rect.anchorMax;orderOffsetMin=rect.offsetMin;orderOffsetMax=rect.offsetMax;
        orderFontMin=text.fontSizeMin;orderFontMax=text.fontSizeMax;orderAlignment=text.alignment;
    }
    void ShowCargoSummary(bool active)
    {
        CacheOrderSummary();if(orderSummaryParent==null)return;
        var dm=panel.deliveryManager;var text=dm.orderPreviewText;var rect=text.rectTransform;
        if(planning!=null)
        {
            bool show=active;
            planning.gameObject.SetActive(show);
            text.gameObject.SetActive(!show);
        }
        if(dm.takeOrderButton!=null)dm.takeOrderButton.gameObject.SetActive(!active&&dm.HasPhaseStarted()&&!dm.IsPhaseCompleted());
        if(active!=cargoPresentation)
        {
            cargoPresentation=active;orderSummaryParent.gameObject.SetActive(!active);
            rect.SetParent(active?orderSummaryParent.parent:orderSummaryParent,false);
            rect.anchorMin=active?new Vector2(.10f,.35f):orderMin;rect.anchorMax=active?new Vector2(.90f,.70f):orderMax;
            rect.offsetMin=active?Vector2.zero:orderOffsetMin;rect.offsetMax=active?Vector2.zero:orderOffsetMax;
            text.fontSizeMin=active?18:orderFontMin;text.fontSizeMax=active?32:orderFontMax;
            text.alignment=active?TextAlignmentOptions.Center:orderAlignment;
        }
        if(active)
        {
            int count=dm.GetPendingOrderCount();
            text.text="<b>Carga em andamento</b>\n"+count+(count==1?" pedido restante":" pedidos restantes")+"\n\nVolte ao mapa para concluir as entregas.";
            panel.orderHintText.text="Conclua a carga atual antes de aceitar outra.";
        }
    }
    int historyCount=-1;
    int lastHistoryNumber=-1;
    static readonly CultureInfo Brazil=CultureInfo.GetCultureInfo("pt-BR");
    public static string Currency(float amount)=>"R$ "+amount.ToString("N2",Brazil);
    void Start(){CacheOrderSummary();if(detailsButton!=null)detailsButton.onClick.AddListener(ToggleDetails);}
    void OnEnable(){historyCount=-1;lastHistoryNumber=-1;expanded=false;}
    void ToggleDetails(){expanded=!expanded;ApplyDetails();}
    void ApplyDetails()
    {
        if(details!=null)details.gameObject.SetActive(expanded);
        if(vehicleArt!=null)vehicleArt.SetActive(!expanded);
        if(vehicleStatsRoot!=null)vehicleStatsRoot.SetActive(!expanded);
        if(detailsButtonLabel!=null)detailsButtonLabel.text=expanded?"Fechar detalhes":"Ver detalhes";
    }
    void LateUpdate()
    {
        if(panel==null||panel.deliveryManager==null)return;
        int tab=tabs.GetCurrentTab();
        if(tabIcons!=null)for(int i=0;i<tabIcons.Length;i++)if(tabIcons[i]!=null)
            tabIcons[i].color=tabIcons[i].KeepsIllustrationColors?Color.white:(i==tab?selectedTabIconColor:idleTabIconColor);
        if(tab==0)Profile();else if(tab==1)Vehicles();else if(tab==3)History();
        else if(tab==2&&cargoVehicle!=null)
        {
            var vm=panel.vehicleManager;var dm=panel.deliveryManager;
            cargoVehicle.text="Veículo atual: <b>"+vm.GetVehicleName(vm.currentVehicle)+"</b>  ·  Capacidade: <b>"+CargoManager.GetCapacity(vm.currentVehicle)+" espaços</b>";
            ShowCargoSummary(dm.HasActiveDelivery());
            if(dm.CanTakeOrder())dm.orderPreviewText.text=dm.SelectedOfferIndex<0?"Escolha uma carga compatível para continuar.":"Carga "+(dm.SelectedOfferIndex+1).ToString("00")+" selecionada · "+dm.cargoManager.PlannedSpaceCount+" de "+CargoManager.GetCapacity(vm.currentVehicle)+" espaços";
        }
    }
    void Profile()
    {
        var dm=panel.deliveryManager;var learning=dm.Learning;if(learning==null)return;
        int delivered=dm.GetCompletedDeliveries(),target=dm.GetDeliveriesToFinish(),phase=dm.FaseAtual;
        panel.centerBalanceText.text=Currency(dm.moneyManager.GetCurrentMoney());
        summary[0].text=delivered+(dm.IsFreePlay?"":" / "+target);
        if (TrainingSession.Active)
        {
            var operation = dm.gridManager.LogisticsPlan?.ActiveOperation;
            summary[1].text = delivered > 0 && operation != null ? $"{operation.onTime} / {delivered}" : "—";
            summary[2].text = $"{operation?.co2 ?? 0:0.#} g CO₂";
            phaseBadge.text = "TREINAMENTO";
            phaseTitle.text = "Seu primeiro dia";
            phaseDescription.text = "Planeje as duas entregas de bicicleta e retorne ao Centro.";
            phaseCount.text = $"{delivered} de {target}";
            goals.gameObject.SetActive(true);
            goals.text = "Confira o prazo e o custo antes de confirmar o percurso.";
            foreach (var label in goalLabels) label.transform.parent.gameObject.SetActive(false);
            if (learning.deliveryProgressFill != null)
                learning.deliveryProgressFill.fillAmount = (float)delivered / Mathf.Max(1, target);
            phaseTip.text = "A Capi orienta cada etapa do treinamento.";
            return;
        }
        summary[1].text=delivered>0?learning.SessionOnTime.ToString("0.#")+"%":"—";
        summary[2].text=learning.SessionCO2.ToString("0.#")+" g CO₂";
        phaseBadge.text=dm.IsFreePlay?"MODO LIVRE":"FASE "+phase+" / 5";
        phaseTitle.text=dm.IsFreePlay?dm.FreePlay.Title:PhaseLearningManager.GetPhaseTitle(phase);
        phaseDescription.text=dm.IsFreePlay?dm.FreePlay.Goal:PhaseLearningManager.GetPhaseContext(phase);
        phaseCount.text=dm.IsFreePlay?dm.FreePlay.Progress+" de 3":delivered+" de "+target;
        string noTime=delivered>0?learning.SessionOnTime.ToString("0.#")+"%":"—";
        string body="<b>Pontualidade</b>   "+noTime+"\n<size=75%>Meta: pelo menos "+learning.RequiredOnTimePercent.ToString("0")+"%</size>";
        if(phase==2)body+="\n\n<b>Trânsito no percurso</b>   "+learning.SessionTrafficPercent.ToString("0.#")+"%\n<size=75%>Limite: "+learning.phase2TrafficLimit.ToString("0")+"% dos trechos</size>";
        else if(phase==4)body+="\n\n<b>Emissões por pedido</b>   "+(delivered>0?learning.SessionCO2PerOrder.ToString("0.#")+" g":"—")+"\n<size=75%>Limite: "+learning.phase4CO2Limit.ToString("0")+" g por pedido</size>";
        else body+="\n\n<b>Custos da operação</b>   "+(learning.SessionRevenue>0?learning.SessionCostPercent.ToString("0.#")+"%":"—")+"\n<size=75%>Limite: "+learning.RequiredCostPercent.ToString("0")+"% da receita</size>";
        if(phase==5)body+="\n<size=75%>CO₂: "+(delivered>0?learning.SessionCO2PerOrder.ToString("0.#")+" g/pedido":"aguardando entregas")+" · limite "+learning.phase5CO2Limit.ToString("0")+" g</size>";
        goals.text=dm.IsFreePlay?dm.FreePlay.Summary:body;
        if(goalLabels!=null&&goalLabels.Length==2)
        {
            goals.gameObject.SetActive(dm.IsFreePlay);
            for(int i=0;i<2;i++){goalLabels[i].transform.parent.gameObject.SetActive(!dm.IsFreePlay);}
            goalLabels[0].text="Pontualidade";goalValues[0].text=noTime;
            goalLimits[0].text="Meta: pelo menos "+learning.RequiredOnTimePercent.ToString("0")+"%";
            bool data=delivered>0;
            SetGoal(0,CenterIcon.Kind.Clock,data&&learning.SessionOnTime>=learning.RequiredOnTimePercent,data);
            if(phase==2){goalLabels[1].text="Trânsito no percurso";goalValues[1].text=data?learning.SessionTrafficPercent.ToString("0.#")+"%":"—";goalLimits[1].text="Limite: "+learning.phase2TrafficLimit.ToString("0")+"% dos trechos";SetGoal(1,CenterIcon.Kind.Truck,data&&learning.SessionTrafficPercent<=learning.phase2TrafficLimit,data);}
            else if(phase==4){goalLabels[1].text="Emissões por pedido";goalValues[1].text=data?learning.SessionCO2PerOrder.ToString("0.#")+" g":"—";goalLimits[1].text="Limite: "+learning.phase4CO2Limit.ToString("0")+" g/pedido";SetGoal(1,CenterIcon.Kind.Leaf,data&&learning.SessionCO2PerOrder<=learning.phase4CO2Limit,data);}
            else{goalLabels[1].text="Custos da operação";goalValues[1].text=learning.SessionRevenue>0?learning.SessionCostPercent.ToString("0.#")+"%":"—";goalLimits[1].text="Limite: "+learning.RequiredCostPercent.ToString("0")+"% da receita"+(phase==5?"\nCO₂: "+(data?learning.SessionCO2PerOrder.ToString("0.#"):"—")+" / "+learning.phase5CO2Limit.ToString("0")+" g":"");goalLimits[1].rectTransform.anchorMax=new Vector2(.89f,phase==5?.63f:.48f);goalValues[1].rectTransform.anchorMin=new Vector2(.46f,phase==5?.66f:.48f);goalLimits[1].enableAutoSizing=true;goalLimits[1].fontSizeMin=12;goalLimits[1].fontSizeMax=18;SetGoal(1,CenterIcon.Kind.Coins,data&&learning.SessionCostPercent<=learning.RequiredCostPercent&&(phase!=5||learning.SessionCO2PerOrder<=learning.phase5CO2Limit),data);}
        }
        phaseTip.text="Planeje o retorno ao Centro e reserve recursos para os serviços.";
    }
    void SetGoal(int index,CenterIcon.Kind icon,bool good,bool hasData)
    {
        goalIcons[index].kind=icon;goalIcons[index].SetVerticesDirty();
        goalChecks[index].gameObject.SetActive(hasData);goalChecks[index].kind=good?CenterIcon.Kind.Check:CenterIcon.Kind.Warning;
        goalChecks[index].color=CenterIcon.IconColor;goalChecks[index].SetVerticesDirty();
    }
    void Vehicles()
    {
        panel.orderHintText.text="Compare capacidade, custos e impacto ambiental.";
        var vm=panel.vehicleManager;if(!vm.TryGetPreviewVehicle(out var type))type=vm.currentVehicle;
        bool bike=type==VehicleManager.VehicleType.Bicycle,electric=type==VehicleManager.VehicleType.ElectricVan;
        vehicleTitle.text=vm.GetVehicleName(type);
        vehicleTag.text=bike?"Sem combustível":electric?"Energia elétrica":"Combustão";
        vehicleStats[0].text=CargoManager.GetCapacity(type)+" espaços";
        vehicleStats[1].text=(bike?vm.bicycleCO2:electric?vm.electricVanCO2:vm.vanCO2).ToString("0.#")+" g/trecho";
        vehicleStats[2].text=bike?"Não utiliza":electric?"Bateria":"Combustível";
        vehicleStats[3].text=bike?"Pequenos":"Pequenos e volumosos";
        for(int i=0;i<previewBadges.Length;i++)
        {
            bool preview=(int)type==i&&type!=vm.currentVehicle;
            var badge=previewBadges[i];
            if(badge.transform.parent.name=="ChipPrevia")badge.transform.parent.gameObject.SetActive(preview);
            else badge.gameObject.SetActive(preview);
            if(vehicleCards!=null&&i<vehicleCards.Length){var surface=vehicleCards[i];Color target=(int)type==i?CenterSurface.SelectedArtworkStroke:Color.white;if(surface.stroke!=target){surface.stroke=target;surface.SetVerticesDirty();}}
        }
        bool owned=vm.IsVehicleUnlocked(type);
        if(vehicleLabels!=null)for(int i=0;i<vehicleLabels.Length;i++)
        {
            var candidate=(VehicleManager.VehicleType)i;bool current=candidate==vm.currentVehicle,unlocked=vm.IsVehicleUnlocked(candidate);
            vehicleLabels[i].text="<b>"+vm.GetVehicleName(candidate)+"</b>\n<size=68%><color="+(current?"#CBF03E":"#C5A5EE")+">●</color> "+(current?"Em uso":unlocked?"Adquirida":"Não adquirida · "+Currency(vm.GetPurchasePrice(candidate)))+"</size>";
        }
        vehicleNotice.text=type==vm.currentVehicle?"Veículo em uso na operação.":!owned
            ?vm.moneyManager.GetCurrentMoney()<vm.GetPurchasePrice(type)?"Saldo insuficiente para a compra. Consulte o Perfil.":"Compra e seleção disponíveis no Centro. Confira seus recursos no Perfil."
            :"Veículo adquirido. Selecione para utilizá-lo na operação.";
        vehicleNotice.gameObject.SetActive(!owned||bike);
        // The purchase footer and notice used different nested coordinate
        // spaces, allowing the notice to overlap the action at small sizes.
        var noticeParent=vm.vehicleActionButton.transform.parent.parent;
        var noticeRect=vehicleNotice.rectTransform;
        if(noticeRect.parent!=noticeParent)noticeRect.SetParent(noticeParent,false);
        noticeRect.anchorMin=new Vector2(.12f,.16f);noticeRect.anchorMax=new Vector2(.96f,.235f);
        noticeRect.offsetMin=noticeRect.offsetMax=Vector2.zero;
        vehicleNotice.enableAutoSizing=true;vehicleNotice.fontSizeMin=14;vehicleNotice.fontSizeMax=19;
        vehicleNotice.alignment=TextAlignmentOptions.MidlineLeft;
        if(vehicleNoticeIcon!=null)
        {
            var iconRect=(RectTransform)vehicleNoticeIcon.transform;
            if(iconRect.parent!=noticeParent)iconRect.SetParent(noticeParent,false);
            iconRect.anchorMin=new Vector2(.04f,.17f);iconRect.anchorMax=new Vector2(.09f,.225f);
            iconRect.offsetMin=iconRect.offsetMax=Vector2.zero;
        }
        if(vehicleNoticeIcon!=null)vehicleNoticeIcon.SetActive(vehicleNotice.gameObject.activeSelf);
        if(vm.vehicleActionButton.gameObject.activeInHierarchy)
            vm.vehicleActionButtonText.text=owned?useVehicleText:purchaseVehiclePrefix+Currency(vm.GetPurchasePrice(type));
        ApplyDetails();
    }
    void History()
    {
        var dm=panel.deliveryManager;var entries=dm.HistoryEntries;
        historyTitle.text="Histórico de entregas";
        historySubtitle.text=dm.IsFreePlay?"MODO LIVRE · ATÉ 80 REGISTROS RECENTES":"FASE "+dm.FaseAtual+" · "+PhaseLearningManager.GetPhaseTitle(dm.FaseAtual).ToUpper();
        int last=entries.Count>0?entries[entries.Count-1].number:-1;
        if(historyCount==entries.Count&&lastHistoryNumber==last)return;historyCount=entries.Count;lastHistoryNumber=last;
        int onTime=0;float result=0;for(int i=0;i<entries.Count;i++){if(!entries[i].late)onTime++;result+=entries[i].result;}
        historySummary[0].text=entries.Count.ToString();historySummary[1].text=onTime+" de "+entries.Count;historySummary[2].text=Currency(result);
        historyEmpty.gameObject.SetActive(entries.Count==0);
        while(rows.Count<entries.Count){var row=Instantiate(historyTemplate,historyContent);row.name="EntregaRegistrada"+(rows.Count+1);rows.Add(row);}
        for(int i=0;i<rows.Count;i++)
        {
            rows[i].gameObject.SetActive(i<entries.Count);if(i>=entries.Count)continue;
            var r=(RectTransform)rows[i].transform;r.anchorMin=new Vector2(0,1);r.anchorMax=Vector2.one;r.pivot=new Vector2(.5f,1);r.offsetMin=new Vector2(0,-(i+1)*86);r.offsetMax=new Vector2(0,-i*86);
            rows[i].Show(entries[entries.Count-1-i]);
        }
        historyContent.sizeDelta=new Vector2(0,Mathf.Max(180,entries.Count*86));
    }
}
