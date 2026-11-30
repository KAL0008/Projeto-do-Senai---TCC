using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class GameplayTutorial : MonoBehaviour
{
    public DeliveryManager deliveryManager;
    public CenterPanelManager centerPanelManager;
    public GridManager gridManager;
    public RouteInfoManager routeInfoManager;
    public TMP_Text pageTitle;
    public TMP_Text pageCounter;
    public TMP_Text bodyText;
    public TMP_Text nextButtonText;
    public Button previousButton;
    public Button skipButton;
    public GameObject controlsPanel;
    public GameObject guidancePanel;
    public TMP_Text guidanceText;
    public Button helpButton;
    public Button centerHelpButton;

    OperationsAssistant assistant;
    void Start()
    {
        assistant=FindAnyObjectByType<OperationsAssistant>();
        if(helpButton==null)return;
        var rootCanvas=helpButton.GetComponentInParent<Canvas>().rootCanvas;
        helpButton.transform.SetParent(rootCanvas.transform,false);
        var rect=(RectTransform)helpButton.transform;
        rect.anchorMin=rect.anchorMax=rect.pivot=Vector2.one;
        rect.sizeDelta=new Vector2(64,64);rect.anchoredPosition=new Vector2(-24,-104);
    }
    public int CurrentPage { get; private set; }
    private bool reviewing;
    private const int PageCount = 4;
    private int VisiblePageCount => reviewing ? PageCount : 1;

    public void ShowIntro()
    {
        ConfigureText();
        reviewing = false;
        CurrentPage = 0;
        RenderPage();
    }

    public void OpenHelp()
    {
        if (deliveryManager == null || !deliveryManager.HasPhaseStarted()
            || deliveryManager.HasActiveDelivery() || deliveryManager.IsPhaseCompleted()
            || gridManager == null || gridManager.IsMoving()) return;
        reviewing = true;
        ConfigureText();
        CurrentPage = 0;
        deliveryManager.instructionsPanel.SetActive(true);
        deliveryManager.instructionsPanel.transform.SetAsLastSibling();
        RenderPage();
    }

    void ConfigureText()
    {
        if (bodyText != null)
        {
            bodyText.enableAutoSizing = true;
            bodyText.fontSizeMin = 18f;
            bodyText.fontSizeMax = 29f;
        }
        if (guidanceText != null)
        {
            guidanceText.enableAutoSizing = true;
            guidanceText.fontSizeMin = 18f;
            guidanceText.fontSizeMax = 22f;
        }
    }

    public void NextPage()
    {
        if (CurrentPage < VisiblePageCount - 1)
        {
            CurrentPage++;
            RenderPage();
        }
        else FinishIntro();
    }

    public void PreviousPage()
    {
        CurrentPage = Mathf.Max(0, CurrentPage - 1);
        RenderPage();
    }

    public void FinishIntro()
    {
        if (reviewing) deliveryManager.instructionsPanel.SetActive(false);
        else deliveryManager.StartGame();
    }

    const string FreePlayIntro="<b>Uma operação sem fase final.</b>\nComece no Centro, aceite cargas e continue entregando enquanto quiser. Saldo, combustível e desgaste continuam valendo.\n\n<b>Desafios de 3 pedidos</b>\nAlterne entre pontualidade, custos, emissões e trânsito. Cada desafio tem seu próprio objetivo no Perfil.\n\nSeu recorde de entregas do modo livre fica separado da campanha. Use Pausa para sair; esta sessão não é retomada depois de sair.";

    void RenderPage()
    {
        if (deliveryManager == null) return;
        string title;
        string text;
        switch (CurrentPage)
        {
            case 0:
                title = "Fase " + deliveryManager.FaseAtual + " — " + PhaseLearningManager.GetPhaseTitle(deliveryManager.FaseAtual);
                text = "<b>" + PhaseLearningManager.GetPhaseScenario(deliveryManager.FaseAtual) + "</b>\n"
                    + PhaseLearningManager.GetPhaseContext(deliveryManager.FaseAtual)
                    + "\n\n<b>Meta da fase " + deliveryManager.FaseAtual + ": concluir "
                    + deliveryManager.GetDeliveriesToFinish() + " pedidos.</b>"
                    + "\n\n" + (deliveryManager.Learning != null
                        ? deliveryManager.Learning.GetLearningGoal(deliveryManager.FaseAtual) : "Planeje as entregas da cidade.")
                    + "\nPontualidade: pelo menos " + deliveryManager.Learning.RequiredOnTimeOrders(deliveryManager.FaseAtual, deliveryManager.GetDeliveriesToFinish())
                    + " pedidos no prazo."
                    + (reviewing ? "\n\nVocê está revendo as instruções. Ao terminar, volte para sua partida."
                        : "\n\nA fase começa quando você terminar estas instruções ou clicar em <b>Ir para a fase</b>.");
                break;
            case 1:
                title = "1. Escolha uma carga no Centro";
                text = "Você começa estacionado no <b>Centro de distribuição</b>, indicado pelo galpão. Clique em <b>Abrir Centro</b> ou pressione <b>E</b>. Depois, abra a aba <b>Pedidos</b>."
                    + "\n\nClique em um papel ou use as setas e Enter para selecionar a carga. Confira pagamento, prazo e espaços."
                    + "\n\n<b>Bicicleta:</b> 2 espaços, apenas pedidos pequenos.\n<b>Vans:</b> 5 espaços, aceitam pedidos volumosos."
                    + "\n\nPedido pequeno ocupa 1 espaço; volumoso ocupa 3. Se necessário, troque o veículo na aba <b>Veículos</b>."
                    + "\n\n<b>Aceitar carga</b> confirma a escolha e ajusta o prazo mínimo ao percurso e ao clima. Ele começa na primeira saída.";
                break;
            case 2:
                title = "2. Escolha a rota e entregue";
                text = "Depois de aceitar uma carga, revise o caminho em <b>Rota</b> e clique em <b>Confirmar plano</b>. O marcador <b>PRÓXIMA</b> identifica o endereço da vez."
                    + "\n\n<b>Manual:</b> dirija com WASD ou setas. Pare na faixa do endereço e pressione <b>Espaço</b> ou clique em <b>Entregar</b>."
                    + "\n\n<b>Automático:</b> clique em <b>Iniciar rota</b> ou pressione <b>Enter</b>. O veículo segue o plano e realiza as entregas."
                    + "\n\nO prazo começa na primeira saída e continua nas paradas. A linha verde mostra o trecho ativo."
                    + "\n\nConcluiu a carga? Siga o retorno ao <b>Centro</b> para retirar os próximos pedidos.";
                break;
            default:
                title = "3. Cuide da sua operação";
                text = "<b>Posto (bomba):</b> abastece a van e recarrega a van elétrica. A bicicleta não usa combustível.\n<b>Oficina (chave):</b> repara o desgaste de qualquer veículo. Vá ao local e confirme o serviço."
                    + "\n\n<b>Metas desta fase</b>\n"
                    + (deliveryManager.Learning != null
                        ? deliveryManager.Learning.GetObjectives(deliveryManager.FaseAtual) : "Conclua os pedidos com eficiência.")
                    + "\n\nChuva pode aparecer em todas as fases; trânsito começa na 2 e bloqueios na 3. Preserve reserva para chegar aos serviços. Atrasos afetam a avaliação, mas não impedem a entrega."
                    + "\n\nReveja a ajuda em <b>Como jogar</b>, parado e sem carga ativa.";
                break;
        }
        if(deliveryManager.IsFreePlay&&CurrentPage==0)
        {title="Modo livre — operação contínua";text=FreePlayIntro;}
        if(CurrentPage==2 && gridManager.ManualDriver!=null && gridManager.ManualDriver.ManualEnabled)
            text="Selecione um endereço para consultar a rota e os riscos. <b>Mostrar rota</b> mantém o caminho como guia."
                +"\n\n<b>WASD ou setas:</b> conduzem nas direções do mapa. Segure para avançar, solte para parar. Você escolhe por onde dirigir; mantenha a faixa da direita e pare nos sinais."
                +"\n\nPare junto ao endereço, na faixa da casa, e pressione <b>Espaço</b> ou <b>Entregar</b>. O prazo começa na primeira saída e continua nas paradas."
                +"\n\nEntre nos serviços pelo acesso. Use <b>E</b> no Centro e <b>F</b> no Posto ou na Oficina. Você pode trocar para <b>Condução automática</b> na aba <b>Veículos</b> do tablet do Centro.\n\nNa primeira prática manual da fase 1 não há multas nem dano por colisão até entregar e voltar ao Centro. Depois, avançar vermelho gera multa, contramão é cobrada com intervalo e colisões leves têm punição menor.";
        Set(pageTitle, title);
        Set(bodyText, text);
        if (!reviewing)
            text = "<b>OBJETIVO</b>\nConclua " + deliveryManager.GetDeliveriesToFinish() + " pedidos e volte ao Centro.\n\n"
                + "<b>METAS DA FASE</b>\n" + deliveryManager.Learning.GetObjectives(deliveryManager.FaseAtual, includeTitle: false)
                + "\n\n<b>O QUE FAZER PRIMEIRO</b>\n" + PhaseLearningManager.GetPhaseFirstAction(deliveryManager.FaseAtual);
        if (!reviewing && IsIntroPhase)
            text = "<b>OBJETIVO</b>\nEntregue " + deliveryManager.GetDeliveriesToFinish() + " pedidos e volte ao Centro."
                + "\n\n<b>PRIMEIRO PASSO</b>\nAbra o Centro [E], entre em Pedidos e aceite uma carga."
                + "\n\n<b>PARA PASSAR</b>\n" + deliveryManager.Learning.GetObjectives(1, includeTitle: false);
        if(deliveryManager.IsFreePlay&&!reviewing)text=FreePlayIntro;
        Set(bodyText, text);
        Set(pageCounter, reviewing ? "COMO JOGAR  •  " + (CurrentPage + 1) + " / " + PageCount : "OBJETIVO DESTA FASE");
        if(deliveryManager.IsFreePlay&&!reviewing)Set(pageCounter,"MODO LIVRE");
        Set(nextButtonText, CurrentPage == VisiblePageCount - 1
            ? reviewing ? "Voltar ao jogo" : "Começar fase" : "Próximo");
        if(deliveryManager.IsFreePlay&&!reviewing)Set(nextButtonText,"Começar operação");
        if (previousButton != null) previousButton.interactable = CurrentPage > 0;
        if (skipButton != null) skipButton.gameObject.SetActive(false);
    }

    void LateUpdate()
    {
        if (deliveryManager == null || gridManager == null) return;
        bool started = deliveryManager.HasPhaseStarted() && !deliveryManager.IsPhaseCompleted();
        bool instructionsOpen = deliveryManager.instructionsPanel != null
            && deliveryManager.instructionsPanel.activeInHierarchy;
        bool centerOpen = centerPanelManager != null && centerPanelManager.centerPanel != null
            && centerPanelManager.centerPanel.activeInHierarchy;
        bool helpAvailable = started && !instructionsOpen && !deliveryManager.HasActiveDelivery()
            && !gridManager.IsMoving();
        if (helpButton != null) helpButton.gameObject.SetActive(helpAvailable && !centerOpen && (assistant==null || !assistant.CanOfferHelp));
        if (centerHelpButton != null) centerHelpButton.gameObject.SetActive(helpAvailable && centerOpen);
        bool showGuidance = started && !instructionsOpen && !centerOpen && !gridManager.RecoveryActive;
        if (controlsPanel != null) controlsPanel.SetActive(showGuidance && !IsIntroPhase);
        if (guidancePanel != null) guidancePanel.SetActive(showGuidance&&!gridManager.DrawingRoute);
        if (!showGuidance||gridManager.DrawingRoute) return;

        string instruction;
        if(gridManager.LogisticsPlan!=null&&gridManager.LogisticsPlan.MovementLocked)
            instruction = gridManager.PlannedRoute != null && gridManager.PlannedRoute.Count > 0
                ? "<b>Próximo passo:</b> abra Rota, confira o percurso e confirme o plano."
                : "<b>Próximo passo:</b> abra Rota e gere ou desenhe o percurso.";
        else if (deliveryManager.HasActiveDelivery() && deliveryManager.IsTimeExpired())
            instruction = "<color=#FFD54F><b>Entrega em atraso.</b></color> Você ainda pode entregar; o atraso afeta a avaliação.";
        else if (gridManager.IsConfirmingDelivery)
            instruction = "<b>Entregando no endereço.</b> Aguarde a confirmação do pedido.";
        else if (gridManager.IsWaitingForTraffic)
            instruction = "<b>Aguardando o trânsito.</b> O veículo mantém distância e espera a passagem no cruzamento.";
        else if (gridManager.IsMoving())
            instruction = deliveryManager.HasActiveDelivery()
                ? "<b>Em rota.</b> O veículo anda sozinho e faz uma breve parada para entregar. Acompanhe o prazo."
                : "<b>Em deslocamento, sem carga.</b> O veículo anda sozinho até o destino escolhido.";
        else if (gridManager.SelectedDestination != null && routeInfoManager != null && !routeInfoManager.CanStartRoute)
            instruction = "<color=#FFD54F><b>Rota bloqueada.</b></color> Abra a aba Rota para ver o motivo e planejar um serviço.";
        else if (deliveryManager.HasActiveDelivery())
            instruction = routeInfoManager != null && routeInfoManager.CanStartRoute
                ? deliveryManager.IsPlanningDelivery
                    ? "<b>Rota pronta.</b> Iniciar rota começa o prazo da carga."
                    : "<b>Rota pronta.</b> Confira a prévia e clique em Iniciar rota. O prazo continua contando."
                : "<b>Escolha um destino da carga no mapa.</b> Confira o caminho antes de iniciar a rota.";
        else if (gridManager.SelectedDestination != null && routeInfoManager != null && routeInfoManager.CanStartRoute)
            instruction = "<b>Rota pronta, sem carga.</b> Confira a prévia e clique em Iniciar rota para seguir ao destino escolhido.";
        else if (gridManager.IsAtDistributionCenter())
            instruction = "<b>Próximo passo:</b> abra o Centro e aceite uma carga em Pedidos.";
        else
            instruction = "<b>Sem carga.</b> Selecione o Centro no mapa e inicie a volta ao Centro para retirar pedidos.";
        if(gridManager.ManualDriver!=null&&gridManager.ManualDriver.ManualEnabled && !gridManager.IsConfirmingDelivery && !gridManager.IsWaitingForTraffic && !(gridManager.LogisticsPlan!=null&&gridManager.LogisticsPlan.MovementLocked))
        {
            if(gridManager.CanHandOverDelivery)instruction="<b>No endereço.</b> Pressione Espaço ou Entregar para confirmar a entrega.";
            else if(gridManager.IsMoving())instruction="<b>Condução manual.</b> WASD ou setas escolhem o caminho; solte para parar. Acompanhe o prazo.";
            else if(deliveryManager.HasActiveDelivery())instruction="<b>Dirija até o endereço.</b> WASD ou setas. Selecione o balão para consultar a rota; Espaço confirma a entrega.";
            else if(!gridManager.IsAtDistributionCenter())instruction="<b>Sem carga.</b> Dirija de volta ao Centro para retirar pedidos.";
        }
        if (!TrainingSession.Active && !deliveryManager.IsFreePlay) instruction = PhaseInstruction();
        bool blockedRoute = gridManager.SelectedDestination != null && routeInfoManager != null && !routeInfoManager.CanStartRoute && !gridManager.IsMoving();
        bool penalty = deliveryManager.IsPenaltyNotice;
        bool notice = (!blockedRoute || deliveryManager.IsServiceNotice || deliveryManager.IsRouteBlockedNotice || penalty) && !string.IsNullOrEmpty(deliveryManager.OperationNotice)
            && (!gridManager.IsMoving() || deliveryManager.IsDeliveryNotice || penalty)
            && (deliveryManager.IsDeliveryNotice || deliveryManager.IsServiceNotice || deliveryManager.IsRouteBlockedNotice || penalty
                || !(deliveryManager.HasActiveDelivery() && deliveryManager.IsTimeExpired()));
        bool overdue = deliveryManager.HasActiveDelivery() && deliveryManager.IsTimeExpired()
            && !gridManager.IsConfirmingDelivery
            && (gridManager.LogisticsPlan == null || !gridManager.LogisticsPlan.MovementLocked);
        var kind = notice && deliveryManager.IsDeliveryNotice ? CenterIcon.Kind.Parcel :
            notice && deliveryManager.IsServiceNotice ? CenterIcon.Kind.Check :
            notice && deliveryManager.IsRouteBlockedNotice ? CenterIcon.Kind.Warning :
            !notice && overdue ? CenterIcon.Kind.Clock : (CenterIcon.Kind?)null;
        Color accent = kind == CenterIcon.Kind.Parcel ? UrbanLinkPalette.Lime : new Color32(255, 209, 122, 255);
        UpdateGuidanceIcon(kind, accent);
        bool fineNotice = notice && penalty;
        string noticeColor = fineNotice ? "#FFAAAA" : deliveryManager.IsRouteBlockedNotice ? "#FFD17A" : "#B2D925";
        Set(guidanceText, notice ? "<color=" + noticeColor + ">" + deliveryManager.OperationNotice + "</color>" : instruction);
        if (guidanceText != null)
        {
            // O recibo usa duas linhas dentro da mesma faixa, sem aumentar o painel.
            bool receipt = notice && (deliveryManager.IsDeliveryNotice || deliveryManager.IsServiceNotice);
            var rect = guidanceText.rectTransform;
            rect.anchorMin = new Vector2(rect.anchorMin.x, receipt ? .04f : .13f);
            rect.anchorMax = new Vector2(rect.anchorMax.x, receipt ? .96f : .87f);
            rect.offsetMin = new Vector2(kind.HasValue ? 46f : guidanceTextInset, rect.offsetMin.y);
        }
        if (guidancePanel != null)
        {
            var group = guidancePanel.GetComponent<CanvasGroup>();
            if (group == null) group = guidancePanel.AddComponent<CanvasGroup>();
            group.alpha = notice && !GamePreferences.ReducedEffects
                ? Mathf.Lerp(.65f, 1f, Mathf.Clamp01(deliveryManager.NoticeAge / .2f)) : 1f;
        }
    }

    CenterIcon guidanceIcon;
    float guidanceTextInset;
    bool guidanceInsetStored;

    void UpdateGuidanceIcon(CenterIcon.Kind? kind, Color color)
    {
        if (guidancePanel == null || guidanceText == null) return;
        if (!guidanceInsetStored)
        {
            guidanceTextInset = guidanceText.rectTransform.offsetMin.x;
            guidanceInsetStored = true;
        }
        if (guidanceIcon == null && kind.HasValue)
        {
            var icon = new GameObject("Ícone do aviso", typeof(RectTransform), typeof(CenterIcon));
            icon.layer = guidancePanel.layer;
            icon.transform.SetParent(guidancePanel.transform, false);
            guidanceIcon = icon.GetComponent<CenterIcon>();
            guidanceIcon.raycastTarget = false;
            var rect = guidanceIcon.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(0f, .5f);
            rect.anchoredPosition = new Vector2(23f, 0f);
            rect.sizeDelta = new Vector2(24f, 24f);
        }
        if (guidanceIcon == null) return;
        guidanceIcon.gameObject.SetActive(kind.HasValue);
        if (!kind.HasValue) return;
        guidanceIcon.kind = kind.Value;
        guidanceIcon.color = color;
    }

    bool IsIntroPhase => deliveryManager.UsesIntroInterface;

    string PhaseInstruction()
    {
        if (gridManager.LogisticsPlan != null && gridManager.LogisticsPlan.MovementLocked)
        {
            bool hasDraft = gridManager.PlannedRoute != null && gridManager.PlannedRoute.Count > 0;
            bool routeOpen = gridManager.routeInfoManager != null && gridManager.routeInfoManager.IsPlannerOpen;
            if (hasDraft)
            {
                switch (deliveryManager.FaseAtual)
                {
                    case 2: return routeOpen ? "Compare tempo e trânsito. Depois, <b>confirme o plano</b>." : "Abra <b>Rota</b> para comparar tempo e trânsito.";
                    case 3: return routeOpen ? "Confira o custo e <b>confirme o plano</b>." : "Abra <b>Rota</b> para conferir o custo do percurso.";
                    case 4: return routeOpen ? "Confira as emissões e <b>confirme o plano</b>." : "Abra <b>Rota</b> para conferir as emissões.";
                    case 5: return routeOpen ? "Confira tempo, custo e emissões. Depois, <b>confirme o plano</b>." : "Abra <b>Rota</b> para revisar o percurso.";
                }
            }
            return routeOpen
                ? hasDraft ? "Revise o caminho e clique em <b>Confirmar plano</b>." : "Escolha <b>Gerar percurso</b> ou <b>Desenhar rota</b>."
                : hasDraft
                ? "Abra <b>Rota</b>, revise o percurso e confirme o plano."
                : "Abra <b>Rota</b> e desenhe ou gere o percurso.";
        }
        if (gridManager.IsConfirmingDelivery) return "Aguarde a confirmação da entrega.";
        if (deliveryManager.HasActiveDelivery() && deliveryManager.IsTimeExpired())
            return "<color=#FFD17A><b>Entrega em atraso.</b></color> Você ainda pode entregar.";
        if (gridManager.IsWaitingForTraffic) return gridManager.IsWaitingForTurn
            ? "Aguardando espaço livre para retornar com segurança."
            : "Aguarde a passagem no cruzamento.";

        bool manual = gridManager.ManualDriver != null && gridManager.ManualDriver.ManualEnabled;
        if (manual && gridManager.CanHandOverDelivery)
            return "Pare e pressione <b>Espaço</b> ou clique em <b>Entregar</b>.";
        if (deliveryManager.HasActiveDelivery())
            return manual ? "Siga a linha verde até o pedido com <b>WASD</b> ou as <b>setas</b>."
                : gridManager.IsMoving() ? "Acompanhe o veículo até o próximo pedido."
                : "Clique em <b>Iniciar rota</b> para seguir até o próximo pedido.";
        if (gridManager.IsAtDistributionCenter())
            return "Abra o <b>Centro [E]</b> e aceite uma carga em <b>Pedidos</b>.";
        if (gridManager.IsMoving() || manual)
            return manual ? "Siga a rota de volta ao <b>Centro</b>." : "Acompanhe o veículo de volta ao <b>Centro</b>.";
        return "Selecione o <b>Centro</b> no mapa e inicie o retorno.";
    }

    static void Set(TMP_Text label, string text)
    {
        if (label != null && label.text != text) label.text = text;
    }
}



