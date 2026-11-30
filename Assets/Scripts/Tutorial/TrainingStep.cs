public enum MascotExpression { Neutral, Happy, Explaining, Thinking, Surprised, Worried, Celebrating, Encouraging }

public sealed class TrainingStep
{
    public string Id { get; }
    public string Title { get; }
    public string Instruction { get; }
    public string ExpectedAction { get; }
    public string Target { get; }
    public MascotExpression Expression { get; }

    TrainingStep(string id, string title, string instruction, string action, string target,
        MascotExpression expression = MascotExpression.Neutral)
    {
        Id = id; Title = title; Instruction = instruction; ExpectedAction = action; Target = target;
        Expression = expression;
    }

    static readonly TrainingStep[] Steps = {
        new TrainingStep("welcome", "Faça duas entregas", "Clique em Começar missão. Vou mostrar como buscar a carga, traçar o caminho, entregar os pedidos e voltar ao Centro.", "mission.started", "action"),
        new TrainingStep("pan", "Mova o mapa", "Segure o botão esquerdo do mouse e arraste o mapa.", "camera.panned", "map", MascotExpression.Explaining),
        new TrainingStep("zoom", "Ajuste o zoom", "Gire a rodinha do mouse para aproximar ou afastar o mapa.", "camera.zoomed", "map", MascotExpression.Explaining),
        new TrainingStep("center", "Abra o Centro", "Clique em Abrir Centro ou pressione E. O tablet vai abrir.", "center.opened", "center", MascotExpression.Explaining),
        new TrainingStep("profile", "Veja seu saldo", "No tablet, abra a aba Perfil. Veja quanto você tem para gastar com o trajeto e os serviços.", "profile.viewed", "profile", MascotExpression.Thinking),
        new TrainingStep("vehicles", "Selecione a bicicleta", "Abra a aba Veículos e selecione Bicicleta. Ela leva dois pedidos pequenos e não gasta combustível.", "vehicle.selected", "vehicle", MascotExpression.Explaining),
        new TrainingStep("cargo", "Selecione a carga", "Abra a aba Pedidos e clique no cartão da carga. Ali você vê o pagamento, o prazo e o espaço ocupado.", "cargo.selected", "cargo", MascotExpression.Thinking),
        new TrainingStep("accept", "Aceite os pedidos", "Clique em Aceitar carga. O prazo começa quando você sai do Centro e continua contando nas paradas.", "cargo.accepted", "accept", MascotExpression.Happy),
        new TrainingStep("sequence", "Mude a ordem das entregas", "Na aba Pedidos, arraste um pedido para mudar sua posição ou use as setas ao lado dele.", "sequence.changed", "sequence", MascotExpression.Thinking),
        new TrainingStep("locate", "Veja a primeira parada no mapa", "Em Pedidos, clique em Localizar na primeira parada. A câmera vai mostrar o endereço.", "destination.located", "locate", MascotExpression.Explaining),
        new TrainingStep("sketch", "Trace a saída do Centro", "Abra Desenhar rota. Segure o botão esquerdo sobre o veículo e arraste até a rua da saída, pela faixa da direita.", "route.stroke.valid", "sketch", MascotExpression.Thinking),
        new TrainingStep("undo", "Desfaça o último trecho", "Na barra de desenho, clique em Desfazer para remover o último trecho.", "route.undone", "undo", MascotExpression.Encouraging),
        new TrainingStep("route", "Monte o percurso completo", "Clique em Gerar rota ou trace o caminho pelas duas paradas e de volta ao Centro. Na barra de desenho, clique em Revisar rota.", "route.reviewed.valid", "review", MascotExpression.Thinking),
        new TrainingStep("traffic", "Mostre o trânsito no mapa", "Abra Rota e ative Trânsito ou pressione T. Use a camada para ver onde há trânsito no percurso.", "traffic.inspected", "traffic", MascotExpression.Worried),
        new TrainingStep("rain", "Veja o efeito da chuva", "Clique em Ativar chuva. Compare o tempo previsto no painel Rota. Na pista molhada, o veículo anda mais devagar.", "weather.raining", "action", MascotExpression.Surprised),
        new TrainingStep("confirm", "Libere a saída", "Em Rota, compare o tempo previsto com o prazo da carga. Clique em Confirmar plano para poder sair.", "plan.confirmed", "confirm", MascotExpression.Thinking),
        new TrainingStep("manual", "Mexa a bicicleta", "Use WASD ou as setas para mover a bicicleta. Solte as teclas para parar.", "driving.manual.moved", "map", MascotExpression.Encouraging),
        new TrainingStep("automatic", "Teste a direção automática", "Com a bicicleta parada, clique em Trocar para automático no cartão da Capi.", "driving.automatic.moved", "mode", MascotExpression.Explaining),
        new TrainingStep("replan", "Replaneje a rota", "A bicicleta parou para você praticar. No painel Rota, clique em Replanejar rota.", "replanning.opened", "replan", MascotExpression.Worried),
        new TrainingStep("reconfirm", "Confirme o novo caminho", "Gere ou desenhe o trecho que falta. Revise e clique em Confirmar plano. O prazo continua contando.", "plan.reconfirmed", "reconfirm", MascotExpression.Encouraging),
        new TrainingStep("delivery", "Entregue os dois pedidos", "Pressione Enter para seguir a rota no automático. No manual, pare no ponto marcado e pressione Espaço em cada entrega.", "cargo.delivered.all", "route", MascotExpression.Happy),
        new TrainingStep("return", "Volte ao Centro", "Siga a linha verde até o Centro. No automático, pressione Enter se a rota estiver parada.", "operation.returned", "route", MascotExpression.Celebrating),
        new TrainingStep("report", "Confira o resultado", "No relatório, compare o tempo e o custo previstos com os valores reais. Feche o relatório para seguir.", "operation.report.closed", "report", MascotExpression.Thinking),
        new TrainingStep("fuel", "Localize o Posto", "Clique no Posto no mapa. É onde a van abastece e a van elétrica recarrega.", "service.fuel.inspected", "fuel", MascotExpression.Explaining),
        new TrainingStep("workshop", "Faça a manutenção", "Clique na Oficina. Pressione Enter para ir no automático ou dirija até lá. Ao parar na Oficina, clique em Manutenção.", "maintenance.completed", "workshop", MascotExpression.Explaining)
    };
    public static int Count => Steps.Length;
    public static TrainingStep At(int index) => Steps[index];
}
