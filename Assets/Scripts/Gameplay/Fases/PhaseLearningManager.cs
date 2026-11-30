using System.Text;
using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class PhaseLearningManager : MonoBehaviour
{
    [Header("Interface opcional")]
    public TMP_Text objectivesText;
    public GameObject objectivesPanel;
    public Image deliveryProgressFill;

    [Header("Metas iniciais para testar e ajustar")]
    [Range(0f, 100f)] public float phase1OnTime = 60f;
    [Range(0f, 100f)] public float phase2OnTime = 65f;
    [Range(0f, 100f)] public float phase2TrafficLimit = 35f;
    [Range(0f, 100f)] public float phase3OnTime = 75f;
    [Range(0f, 100f)] public float phase3CostLimit = 75f;
    [Min(0f)] public float phase4CO2Limit = 70f;
    [Range(0f, 100f)] public float phase4OnTime = 80f;
    [Range(0f, 100f)] public float phase5OnTime = 85f;
    [Range(0f, 100f)] public float phase5CostLimit = 55f;
    [Min(0f)] public float phase5CO2Limit = 55f;

    private DeliveryManager delivery;
    private CostManager costs;
    private int phase, delivered, late, cells, congestedCells;
    private float co2, revenue, initialCost;
    private float initialMovement, initialFuel, initialMaintenance, initialRecovery, initialTrafficFines, initialCollisions;
    private int emptyCells;
    private float emptyCO2;
    private bool running;
    private bool hasCO2Data = true;
    private bool hasMoneyData = true;
    private string finalReport;
    private int currentStars;
    private int announcedGoals;
    public string LatestMilestone { get; private set; } = "";
    private PhaseAttemptRecord previousBest;
    private int previousBestStars;
    private string comparisonReport;

    void Awake() { delivery = GetComponent<DeliveryManager>(); }
    public void BeginPhase(DeliveryManager manager)
    {
        if (TrainingSession.Active) return;
        delivery = manager;
        costs = manager.costManager;
        phase = manager.FaseAtual;
        delivered = late = cells = congestedCells = 0;
        co2 = revenue = 0f;
        initialCost = costs != null ? costs.GetTotalCost() : 0f;
        initialMovement = costs != null ? costs.MovementCost : 0f;
        initialFuel = costs != null ? costs.FuelCost : 0f;
        initialMaintenance = costs != null ? costs.MaintenanceCost : 0f;
        initialRecovery = costs != null ? costs.RecoveryCost : 0f;
        initialTrafficFines = costs != null ? costs.TrafficFineCost : 0f;
        initialCollisions = costs != null ? costs.CollisionCost : 0f;
        emptyCells = 0;
        emptyCO2 = 0f;
        hasCO2Data = manager.co2Manager != null;
        hasMoneyData = manager.moneyManager != null;
        finalReport = null;
        currentStars = 0;
        announcedGoals = 0; LatestMilestone = "";
        previousBest = manager.IsFreePlay?null:PhaseAttemptRecord.Load(phase);
        previousBestStars = PhaseAttemptRecord.BestStars(phase);
        comparisonReport = null;
        running = true;
        RefreshHUD();
    }

    public static string GetPhaseTitle(int number)
    {
        switch (number)
        {
            case 1: return "Entregas básicas";
            case 2: return "Planejamento no trânsito";
            case 3: return "Controle de custos";
            case 4: return "Entregas sustentáveis";
            default: return "Operação completa";
        }
    }

    public static string GetPhaseFocus(int number)
    {
        switch (number)
        {
            case 1: return "Aprender a operação";
            case 2: return "Escolher caminhos";
            case 3: return "Controlar gastos";
            case 4: return "Reduzir emissões";
            default: return "Equilibrar decisões";
        }
    }

    public static string GetPhaseScenario(int number)
    {
        switch (number)
        {
            case 1: return "Seu primeiro turno";
            case 2: return "A cidade em horário de pico";
            case 3: return "Cada trajeto entra na conta";
            case 4: return "Entregar com menos emissões";
            default: return "Um turno de decisões";
        }
    }

    public static string GetPhaseContext(int number)
    {
        switch (number)
        {
            case 1: return "O Centro recebeu seus primeiros pedidos. Aprenda a organizar as saídas e a voltar para buscar a próxima carga.";
            case 2: return "As ruas estão mais movimentadas. Escolha caminhos que evitem congestionamentos sem perder os prazos das entregas.";
            case 3: return "A operação precisa controlar os gastos. Ruas bloqueadas exigem desvios; cada trecho, abastecimento e reparo entra na conta.";
            case 4: return "O desafio agora é entregar com menor impacto ambiental. Escolha o veículo e planeje o percurso para reduzir o CO₂ por pedido.";
            default: return "Você assume a operação completa da cidade. Equilibre entregas no prazo, gastos e emissões, cuidando também da energia e do desgaste dos veículos.";
        }
    }

    public static string GetPhaseStrategy(int number)
    {
        switch (number)
        {
            case 1: return "Aceite a carga e clique no número da entrega para consultar a rota. Dirija com WASD ou setas e confirme com Espaço; se preferir, escolha Condução automática. Depois, volte ao Centro, indicado pelo ícone de galpão.";
            case 2: return "Compare Menor distância e Evitar trânsito antes de cada saída. Escolha pelo tempo e custo previstos, não só pela distância.";
            case 3: return "Bloqueios exigem desvios. Agrupe destinos e conte os gastos de percurso, energia e manutenção.";
            case 4: return "O CO₂ depende do veículo e dos trechos, inclusive sem carga. Um desvio rápido pode emitir mais. Agrupe pedidos e compare bicicleta e elétrica.";
            default: return "Combine prazos, custos e CO₂. Agrupe cargas, compare caminhos e reserve energia e condição para entregas, retornos e serviços.";
        }
    }

    public string GetLearningGoal(int number)
    {
        switch (number)
        {
            case 1: return "Entregue no prazo e cuide dos gastos.";
            case 2: return "Compare caminhos para reduzir o trajeto em congestionamentos.";
            case 3: return "Controle percurso, energia e manutenção. A compra do veículo é investimento separado.";
            case 4: return "Reduza o CO₂ por pedido. Retornos e idas aos serviços também contam na média da fase.";
            default: return "Equilibre pontualidade, custos e emissões.";
        }
    }

    float OnTimeTarget => phase == 1 ? phase1OnTime : phase == 2 ? phase2OnTime
        : phase == 3 ? phase3OnTime : phase == 4 ? phase4OnTime : phase5OnTime;
    public int RequiredOnTimeOrders(int number, int totalOrders)
    {
        float target = number == 1 ? phase1OnTime : number == 2 ? phase2OnTime
            : number == 3 ? phase3OnTime : number == 4 ? phase4OnTime : phase5OnTime;
        return Mathf.CeilToInt(Mathf.Max(1, totalOrders) * target / 100f);
    }
    public bool AreObjectivesMet { get { Evaluate(out bool first, out bool second); return first && second; } }
    float CostTarget => phase == 1 ? 100f : phase == 3 ? phase3CostLimit : phase5CostLimit;
    float CostPercent => revenue > 0f ? PhaseCost / revenue * 100f : 0f;
    public float SessionOnTime => OnTime;
    public float SessionCO2 => co2;
    public float SessionCO2PerOrder => CO2PerOrder;
    public float SessionCostPercent => CostPercent;
    public float SessionTrafficPercent => Traffic;
    public float SessionRevenue => revenue;
    public float RequiredOnTimePercent => OnTimeTarget;
    public float RequiredCostPercent => CostTarget;
    static string Status(bool met) => met ? "<color=#B2D925>ATINGIDA</color>" : "<color=#FFD54F>NÃO ATINGIDA</color>";

    string SpecificResults(bool hasResults)
    {
        string text = "";
        if (phase == 1 || phase == 3 || phase == 5)
            text = "Custos/receita: " + (hasResults && hasMoneyData && costs != null ? CostPercent.ToString("0.#") + "%" : "--")
                + "\nMeta: até " + CostTarget.ToString("0") + "% da receita."
                + (phase == 5 ? "\nCustos: " + Status(CostWithin(CostTarget)) : "");
        if (phase == 2)
            text = "Percurso congestionado: " + (cells > 0 ? Traffic.ToString("0.#") + "%" : "--")
                + "\nMeta: até " + phase2TrafficLimit.ToString("0") + "% do percurso.";
        if (phase >= 4)
            text += (text.Length > 0 ? "\n" : "") + "CO₂/pedido: "
                + (hasResults && hasCO2Data ? CO2PerOrder.ToString("0.#") + " g" : "--")
                + "\nMeta: até " + (phase == 4 ? phase4CO2Limit : phase5CO2Limit).ToString("0") + " g/pedido."
                + (phase == 5 ? "\nEmissões: " + Status(hasResults && hasCO2Data && CO2PerOrder <= phase5CO2Limit) : "");
        return text;
    }

    public static string GetPhaseFirstAction(int number)
    {
        switch (number)
        {
            case 1: return "Abra Centro [E] → Pedidos → Aceitar carga. Revise o trajeto em Rota, confirme o plano e siga até a entrega.";
            case 2: return "Aceite uma carga no Centro. Em Rota, compare Menor distância e Evitar trânsito pelo tempo previsto.";
            case 3: return "Aceite uma carga e confira o custo da rota com retorno. Se a rua estiver bloqueada, revise o desvio antes de confirmar.";
            case 4: return "Abra Centro [E] → Veículos e compare o CO₂. Depois, escolha uma carga que caiba no veículo.";
            default: return "Confira a capacidade e a autonomia do veículo. Aceite uma carga e revise prazo, custo e CO₂ antes de confirmar.";
        }
    }

    public string GetObjectives(int number, bool includeTitle = true)
    {
        switch (number)
        {
            case 1:
                return (includeTitle ? "ENTREGAS BÁSICAS\n" : "") + "No prazo: pelo menos " + phase1OnTime.ToString("0")
                + "%\nGaste no máximo o valor recebido pelas entregas.";
            case 2:
                return (includeTitle ? "PLANEJAMENTO NO TRÂNSITO\n" : "") + "No prazo: pelo menos " + phase2OnTime.ToString("0")
                + "%\nTrânsito moderado a crítico: até " + phase2TrafficLimit.ToString("0") + "% do trajeto.";
            case 3:
                return (includeTitle ? "CONTROLE DE CUSTOS\n" : "") + "No prazo: pelo menos " + phase3OnTime.ToString("0")
                + "%\nCustos: até " + phase3CostLimit.ToString("0") + "% da receita.";
            case 4:
                return (includeTitle ? "ENTREGAS SUSTENTÁVEIS\n" : "") + "No prazo: pelo menos " + phase4OnTime.ToString("0")
                + "%\nCO₂ médio (inclui retornos): até " + phase4CO2Limit.ToString("0") + " g/pedido.";
            default:
                return (includeTitle ? "OPERAÇÃO COMPLETA\n" : "") + "No prazo: pelo menos " + phase5OnTime.ToString("0")
                + "%\nCustos: até " + phase5CostLimit.ToString("0")
                + "% da receita.\nCO₂ médio: até " + phase5CO2Limit.ToString("0") + " g/pedido, incluindo retornos.";
        }
    }

    public void RecordMovement(float emittedCO2, bool congested)
    {
        if (!running) return;
        cells++;
        float emission = Mathf.Max(0f, emittedCO2);
        if (delivery != null && !delivery.HasActiveDelivery()) { emptyCells++; emptyCO2 += emission; }
        if (congested) congestedCells++;
        co2 += emission;
        RefreshHUD();
    }

    public void RecordDelivery(bool wasLate, float payment)
    {
        if (!running) return;
        delivered++;
        if (wasLate) late++;
        revenue += payment;
        if (delivery != null && delivery.IsFreePlay)
        {
            LatestMilestone = "";
            RefreshHUD();
            return;
        }
        Evaluate(out bool first, out bool second);
        int met = (first ? 1 : 0) | (second ? 2 : 0);
        int fresh = met & ~announcedGoals;
        LatestMilestone = fresh == 0 ? "" : "Meta provisória atingida: "
            + (fresh == 3 ? "prazos e operação" : fresh == 1 ? "pontualidade" : "operação") + ". Mantenha até o fim!";
        announcedGoals |= met;
        RefreshHUD();
    }
    public void RecordPickupRevenue(float payment)
    {
        if(!running||payment<=0)return;revenue+=payment;RefreshHUD();
    }

    float PhaseCost => costs != null ? Mathf.Max(0f, costs.GetTotalCost() - initialCost) : 0f;
    float OnTime => delivered > 0 ? 100f * (delivered - late) / delivered : 0f;
    float Traffic => cells > 0 ? 100f * congestedCells / cells : 0f;
    float CO2PerOrder => delivered > 0 ? co2 / delivered : 0f;

    bool CostWithin(float percent)
    {
        return costs != null && hasMoneyData && delivered > 0
            && PhaseCost <= revenue * percent / 100f;
    }

    void Evaluate(out bool first, out bool second)
    {
        float target = phase == 1 ? phase1OnTime : phase == 2 ? phase2OnTime
            : phase == 3 ? phase3OnTime : phase == 4 ? phase4OnTime : phase5OnTime;
        first = delivered > 0 && OnTime >= target;
        switch (phase)
        {
            case 1: second = CostWithin(100f); break;
            case 2: second = cells > 0 && Traffic <= phase2TrafficLimit; break;
            case 3: second = CostWithin(phase3CostLimit); break;
            case 4: second = hasCO2Data && delivered > 0 && CO2PerOrder <= phase4CO2Limit; break;
            default:
                second = CostWithin(phase5CostLimit) && hasCO2Data
                && CO2PerOrder <= phase5CO2Limit; break;
        }
    }

    public int GetCurrentStars()
    {
        if (!running || delivery == null)
            return currentStars;

        Evaluate(out bool first, out bool second);
        if(delivery.IsFreePlay)return delivered==0?0:1+(OnTime>=75?1:0)+(CostWithin(75)?1:0)+(CO2PerOrder<=70?1:0)+(late==0?1:0);
        bool deliveryGoalCompleted = delivered >= delivery.GetDeliveriesToFinish();
        return CalculateStars(first, second, deliveryGoalCompleted);
    }

    int CalculateStars(bool onTimeGoalMet, bool learningGoalMet, bool deliveryGoalCompleted)
    {
        int deliveryGoal = delivery.GetDeliveriesToFinish();
        int halfwayGoal = Mathf.CeilToInt(deliveryGoal / 2f);
        int stars = 0;

        // 1 estrela: concluir pelo menos metade das entregas da fase.
        if (delivered >= halfwayGoal)
            stars++;

        // 1 estrela: concluir a quantidade total de entregas exigida.
        if (deliveryGoalCompleted)
            stars++;

        // 1 estrela: atingir a meta de pontualidade da fase.
        if (onTimeGoalMet)
            stars++;

        // 1 estrela: cumprir a meta educativa específica da fase.
        if (learningGoalMet)
            stars++;

        // 1 estrela de excelência: concluir todos os pedidos sem atrasos.
        if (deliveryGoalCompleted && delivered > 0 && late == 0)
            stars++;

        return Mathf.Clamp(stars, 0, 5);
    }

    public string GetSustainabilityPlanningHint(float routeCO2, int deliveriesOnRoute)
    {
        if (phase < 4 || !hasCO2Data) return "";
        int expectedOrders = delivered + Mathf.Max(0, deliveriesOnRoute);
        if (expectedOrders == 0) return "Sem entrega neste trajeto; o CO₂ contará na média futura.";
        float average = (co2 + Mathf.Max(0, routeCO2)) / expectedOrders;
        float limit = phase == 4 ? phase4CO2Limit : phase5CO2Limit;
        string text = "Média da fase após trajeto: ~" + average.ToString("0.#") + " g CO₂/pedido (meta: até " + limit.ToString("0.#") + " g).";
        return average > limit ? "<color=#FFD54F>" + text + " Acima da meta.</color>" : text;
    }

    public string GetCostBudgetText()
    {
        if (costs == null || !hasMoneyData) return "Custos: — / até " + CostTarget.ToString("0") + "%";
        string text = "Custos: R$ " + PhaseCost.ToString("0.00");
        if (revenue <= 0f) return text + "\nMeta: até " + CostTarget.ToString("0") + "% da receita recebida.";
        float limit = revenue * CostTarget / 100f;
        float margin = limit - PhaseCost;
        return text + " / limite R$ " + limit.ToString("0.00")
            + "\n" + (margin >= 0f ? "Folga na meta: R$ " : "Excesso na meta: R$ ") + Mathf.Abs(margin).ToString("0.00")
            + " • meta: " + CostTarget.ToString("0") + "% da receita";
    }

    public void RefreshSessionHUD(){RefreshHUD();}
    void RefreshHUD()
    {
        if (objectivesText == null) return;
        if(delivery!=null&&delivery.IsFreePlay&&delivery.FreePlay!=null)
        {
            objectivesText.text=delivery.FreePlay.Summary+"\nNo prazo: "+(delivered>0?OnTime.ToString("0")+"%":"—")+" • CO₂/pedido: "+(delivered>0?CO2PerOrder.ToString("0.#")+" g":"—");
            if(deliveryProgressFill!=null)deliveryProgressFill.fillAmount=delivery.FreePlay.Progress/3f;
            return;
        }
        Evaluate(out bool first, out bool second);
        string text = "<color=#B2D925><b>" + GetPhaseTitle(phase) + "</b></color>\n"
            + "No prazo: " + (delivered > 0 ? OnTime.ToString("0") + "%" : "—")
            + "\nMeta: " + RequiredOnTimeOrders(phase, delivery.GetDeliveriesToFinish())
            + "/" + delivery.GetDeliveriesToFinish() + " no prazo";
        if (phase == 2) text += "\nTrânsito: " + (cells > 0 ? Traffic.ToString("0") + "%" : "—") + " / até " + phase2TrafficLimit.ToString("0") + "%";
        if (phase == 3) text += "\n" + GetCostBudgetText();
        else if (phase == 1 || phase == 5)
            text += "\nCustos: " + (delivered > 0 && hasMoneyData && costs != null ? CostPercent.ToString(phase == 5 ? "0.#" : "0") + "%" : "—") + " / até " + CostTarget.ToString("0") + "%";
        if (phase == 5 && delivered > 0 && hasMoneyData && costs != null)
        {
            float margin = revenue * CostTarget / 100f - PhaseCost;
            text += "\n" + (margin >= 0f ? "Folga na meta: R$ " : "Excesso na meta: R$ ") + Mathf.Abs(margin).ToString("0.00");
        }
        if (phase >= 4)
            text += "\nCO₂: " + (delivered > 0 && hasCO2Data ? CO2PerOrder.ToString("0.#") : "—") + " / até " + (phase == 4 ? phase4CO2Limit : phase5CO2Limit).ToString("0") + " g/pedido";

        if (phase == 4 && hasCO2Data)
            text += "\nTotal: " + co2.ToString("0.#") + " g • sem carga: " + emptyCO2.ToString("0.#") + " g";

        if (objectivesText.text != text) objectivesText.text = text;
        if (deliveryProgressFill != null) deliveryProgressFill.fillAmount = (float)delivered / Mathf.Max(1, delivery.GetDeliveriesToFinish());
    }

    void LateUpdate()
    {
        if (objectivesPanel != null)
        {
            bool visible = (running || TrainingSession.Active) && delivery != null && delivery.HasPhaseStarted() && !delivery.IsPhaseCompleted()
                && (delivery.gridManager == null || !delivery.gridManager.RecoveryActive)
                && (delivery.instructionsPanel == null || !delivery.instructionsPanel.activeInHierarchy)
                && delivery.centerPanel != null && delivery.centerPanel.activeInHierarchy
                && objectivesPanel.transform.parent != null && objectivesPanel.transform.parent.gameObject.activeInHierarchy;
            if (objectivesPanel.activeSelf != visible) objectivesPanel.SetActive(visible);
        }
        // Typography and bounds are authored in the tablet scene, like the other cards.
        // Inclui abastecimento e manutenção mesmo quando o veículo está parado.
        if (running) RefreshHUD();
    }

    public string GetComparisonReport() { return comparisonReport ?? "Conclua a fase para comparar os resultados."; }

    public string FinishPhase()
    {
        if (finalReport != null) return finalReport;
        if (!running || delivery == null) return "Relatório da fase indisponível.";
        Evaluate(out bool first, out bool second);
        bool completed = !delivery.IsFreePlay&&delivered >= delivery.GetDeliveriesToFinish();
        currentStars = completed ? CalculateStars(first, second, true) : 0;
        var attempt = new PhaseAttemptRecord
        {
            phase = phase, stars = currentStars, onTime = OnTime,
            costPercent = CostPercent, co2PerOrder = CO2PerOrder, trafficPercent = Traffic
        };
        bool newBest = completed && currentStars >= previousBestStars && attempt.IsBetterThan(previousBest);
        if (completed)
        {
            if (newBest) attempt.Save();
            PlayerPrefs.SetInt("UrbanLinkFlow.BestStars.Phase" + phase, Mathf.Max(previousBestStars, currentStars));
            PlayerPrefs.Save();
        }
        finalReport = BuildResults(first, second, completed);
        comparisonReport = BuildComparison(attempt, newBest, first, second);
        running = false;
        RefreshHUD();
        return finalReport;
    }

    string BuildResults(bool first, bool second, bool completed)
    {
        return "<color=#B2D925><b>RESULTADO DA OPERAÇÃO</b></color>\n"
            + GetPhaseTitle(phase) + "\nEntregas: " + delivered + "/" + delivery.GetDeliveriesToFinish()
            + (completed ? phase < DeliveryManager.TotalPhases ? " • avanço liberado" : " • última fase concluída" : " • incompleta")
            + "\n<b>Resultado operacional: R$ " + (revenue - PhaseCost).ToString("0.00") + "</b>"
            + "\n\n<b>PONTUALIDADE</b>\n" + (delivered - late) + " de " + delivered + " pedidos no prazo"
            + "\nMeta: pelo menos " + OnTimeTarget.ToString("0")
            + "% | Resultado: " + OnTime.ToString("0.#") + "%\n" + Status(first)
            + "\n\n<b>META DA OPERAÇÃO</b>\n" + SpecificResults(delivered > 0) + "\n" + Status(second)
            + "\n\n<b>RECEITA E CUSTOS</b>\nReceita: R$ " + revenue.ToString("0.00")
            + " | Custos: R$ " + PhaseCost.ToString("0.00")
            + BuildCostBreakdown()
            + "\nCO₂ médio: " + CO2PerOrder.ToString("0.#") + " g/pedido"
            + (phase >= 4 && hasCO2Data ? "\nCO₂ total: " + co2.ToString("0.#") + " g | Sem carga: " + emptyCO2.ToString("0.#") + " g" : "")
            + "\n\n<size=85%>Custos incluem percurso, energia, manutenção, assistência, multas e colisões, sem duplicar serviços do resgate."
            + " Compra de veículo é investimento separado. CO₂ é uma estimativa didática.</size>";
    }

    string BuildCostBreakdown()
    {
        if (costs == null) return "";
        return "\nPercurso: R$ " + Mathf.Max(0, costs.MovementCost - initialMovement).ToString("0.00")
            + " | Energia: R$ " + Mathf.Max(0, costs.FuelCost - initialFuel).ToString("0.00")
            + "\nManutenção: R$ " + Mathf.Max(0, costs.MaintenanceCost - initialMaintenance).ToString("0.00")
            + " | Assistência: R$ " + Mathf.Max(0, costs.RecoveryCost - initialRecovery).ToString("0.00")
            + "\nMultas: R$ " + Mathf.Max(0, costs.TrafficFineCost - initialTrafficFines).ToString("0.00")
            + " | Colisões: R$ " + Mathf.Max(0, costs.CollisionCost - initialCollisions).ToString("0.00")
            + "\nPercurso: " + cells + " quadras; " + emptyCells + " sem carga.";
    }

    string BuildComparison(PhaseAttemptRecord attempt, bool newBest, bool first, bool second)
    {
        var text = new StringBuilder("<color=#B2D925><b>AVALIAÇÃO: " + currentStars + "/5 ESTRELAS</b></color>\n");
        text.Append(first && second ? late == 0 ? "Metas cumpridas e nenhuma entrega atrasada." : "Metas cumpridas; os atrasos custaram a estrela de excelência."
            : first ? "Você cumpriu os prazos, mas faltou a meta da operação."
            : second ? "A operação atingiu a meta; a pontualidade precisa melhorar."
            : "Pontualidade e meta da operação precisam melhorar.");
        text.Append("\n\n<b>DE ONDE VIERAM AS ESTRELAS</b>\n");
        int goal = delivery.GetDeliveriesToFinish();
        AppendStar(text, delivered >= goal && delivered >= Mathf.CeilToInt(goal / 2f), "Metade dos pedidos: " + delivered + " entregues / mínimo " + Mathf.CeilToInt(goal / 2f));
        AppendStar(text, delivered >= goal, "Todos os pedidos: " + delivered + "/" + goal);
        AppendStar(text, delivered >= goal && first, "Pontualidade: " + OnTime.ToString("0.#") + "% / mínimo " + OnTimeTarget.ToString("0.#") + "%");
        AppendStar(text, delivered >= goal && second, "Operação: " + (second ? "meta cumprida" : "meta não cumprida"));
        if (phase == 5)
            text.Append("<size=85%>Custos e CO₂ precisam cumprir as duas metas para esta estrela.</size>\n");
        AppendStar(text, delivered >= goal && late == 0, "Excelência: " + late + " atraso(s) / meta: nenhum");
        text.Append("\n<b>NA PRÓXIMA TENTATIVA</b>\n").Append(BuildAdvice(first, second));
        text.Append("\n\n<b>SEU RECORDE</b>\n");
        if (previousBest != null)
        {
            text.Append(newBest ? "Novo recorde! " : "Recorde anterior → tentativa atual: ")
                .Append(previousBest.stars).Append("/5 → ").Append(attempt.stars).Append("/5")
                .Append("\n<size=85%>No prazo: ").Append(previousBest.onTime.ToString("0.#")).Append("% → ").Append(OnTime.ToString("0.#")).Append('%')
                .Append(" | Custos: ").Append(previousBest.costPercent.ToString("0.#")).Append("% → ").Append(CostPercent.ToString("0.#")).Append('%')
                .Append("\nCO₂/pedido: ").Append(previousBest.co2PerOrder.ToString("0.#")).Append(" g → ").Append(CO2PerOrder.ToString("0.#")).Append(" g")
                .Append(" | Trânsito: ").Append(previousBest.trafficPercent.ToString("0.#")).Append("% → ").Append(Traffic.ToString("0.#")).Append("%</size>");
        }
        else text.Append(previousBestStars > 0 ? "Melhor avaliação: " + Mathf.Max(previousBestStars, currentStars) + "/5. Registro anterior sem detalhes." : "Primeira conclusão registrada nesta fase.");
        text.Append("\n\n<size=85%>Cada critério vale 1 estrela. Repetir reinicia saldo, veículo e pedidos; mantém desbloqueios e recordes. Mapas e cargas podem variar.</size>");
        return text.ToString();
    }

    static void AppendStar(StringBuilder text, bool earned, string reason)
    {
        text.Append(earned ? "<color=#B2D925>+1</color> " : "<color=#FFD54F>0</color> ")
            .Append(reason).Append('\n');
    }

    string BuildAdvice(bool onTimeMet, bool operationMet)
    {
        var advice = new StringBuilder();
        if (!onTimeMet || late > 0)
        {
            int required = RequiredOnTimeOrders(phase, delivery.GetDeliveriesToFinish());
            int missing = Mathf.Max(0, required - (delivered - late));
            advice.Append(missing > 0 ? "• Faltaram " + missing + " pedidos no prazo para a meta. "
                : "• A meta foi atingida, mas houve " + late + " atraso(s). ")
                .Append("Compare o tempo previsto antes de sair. O prazo é da carga inteira e inclui paradas; escolha uma sequência que caiba nele.");
        }
        if ((phase == 1 || phase == 3 || phase == 5) && !CostWithin(CostTarget))
        {
            AddAdviceLine(advice);
            if (costs == null || !hasMoneyData)
                advice.Append("• Dados de custos indisponíveis; não foi possível avaliar a economia.");
            else
                advice.Append("• Reduza R$ ").Append(Mathf.Max(0f, PhaseCost - revenue * CostTarget / 100f).ToString("0.00"))
                    .Append(" em custos para a mesma receita. Compare o custo da rota e use bicicleta para cargas pequenas quando viável.");
        }
        if (phase == 2 && !operationMet)
        {
            AddAdviceLine(advice);
            advice.Append(cells > 0 ? "• Trânsito acima da meta em " + (Traffic - phase2TrafficLimit).ToString("0.#") + " pontos percentuais. "
                : "• Sem dados de percurso para avaliar o trânsito. ")
                .Append("Compare Evitar trânsito e Menor distância; escolha pelo tempo previsto, não só pela distância.");
        }
        if (phase >= 4 && (!hasCO2Data || CO2PerOrder > (phase == 4 ? phase4CO2Limit : phase5CO2Limit)))
        {
            AddAdviceLine(advice);
            if (!hasCO2Data) advice.Append("• Dados de CO₂ indisponíveis; não foi possível avaliar as emissões.");
            else advice.Append("• Reduza ").Append((CO2PerOrder - (phase == 4 ? phase4CO2Limit : phase5CO2Limit)).ToString("0.#"))
                .Append(" g de CO₂ por pedido para a meta. Compare bicicleta e van elétrica, respeitando a capacidade da carga.");
        }
        float recoveryCost = costs != null ? Mathf.Max(0, costs.RecoveryCost - initialRecovery) : 0;
        if (recoveryCost > 0)
        {
            AddAdviceLine(advice);
            advice.Append("• Assistência custou R$ ").Append(recoveryCost.ToString("0.00"))
                .Append(". Confira os alertas antes da saída e inclua Posto/Oficina no planejamento para evitar novo resgate.");
        }
        else if (emptyCells > 0 && !operationMet)
        {
            AddAdviceLine(advice);
            advice.Append("• Você percorreu ").Append(emptyCells).Append(" de ").Append(cells)
                .Append(" quadras sem carga. Compare cargas agrupadas e planeje o retorno ao Centro; parte desse trajeto é necessária.");
        }
        if (advice.Length == 0)
            advice.Append("• Mantenha a pontualidade. Ao repetir, compare rotas para reduzir custos e emissões sem perder os prazos.");
        return advice.ToString();
    }

    static void AddAdviceLine(StringBuilder text)
    {
        if (text.Length > 0) text.Append('\n');
    }
}
