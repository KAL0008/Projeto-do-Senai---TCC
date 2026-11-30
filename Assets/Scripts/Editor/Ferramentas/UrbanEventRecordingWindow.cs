using UnityEditor;
using UnityEngine;

public sealed class UrbanEventRecordingWindow : EditorWindow
{
    static readonly string[] Events =
    {
        "Cliente flexível", "Bônus por pontualidade", "Horário de pico", "Vias mais livres",
        "Chuva passageira", "Caminhão descarregando", "Obra emergencial", "Coleta opcional", "Acidente de carro",
    };

    DeliveryManager delivery;
    UrbanEventDirector director;
    UrbanEventKind pending;
    int selection;
    bool holdRandom = true;
    string status;
    double nextAttempt;

    [MenuItem("UrbanLink/Eventos para gravação")]
    static void Open() => GetWindow<UrbanEventRecordingWindow>("Eventos para gravação");

    void OnEnable() => EditorApplication.update += UpdateQueue;

    void OnDisable()
    {
        EditorApplication.update -= UpdateQueue;
        if (director != null) director.HoldRandomEventsForRecording = false;
    }

    void OnGUI()
    {
        EditorGUILayout.LabelField("Eventos para gravação", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox("Entre em Play Mode, aceite uma carga e confirme a rota. Escolha o evento, clique em Agendar e volte à aba Game. A fase 4 reúne todos os eventos.", MessageType.Info);
        selection = EditorGUILayout.Popup("Evento", selection, Events);
        holdRandom = EditorGUILayout.ToggleLeft("Pausar sorteio enquanto esta janela estiver aberta", holdRandom);
        using (new EditorGUI.DisabledScope(!EditorApplication.isPlaying || director == null))
        {
            if (GUILayout.Button("Agendar evento"))
            {
                pending = (UrbanEventKind)(selection + 1);
                status = "Evento agendado. Volte ao jogo e siga a rota.";
            }
            using (new EditorGUI.DisabledScope(pending == UrbanEventKind.None))
                if (GUILayout.Button("Cancelar agendamento")) { pending = UrbanEventKind.None; status = "Agendamento cancelado."; }
            using (new EditorGUI.DisabledScope(director == null || !director.HasActiveEvent || director.Roadside.PickupAccepted))
                if (GUILayout.Button("Encerrar evento atual")) { director.ClearEvent(); status = "Evento encerrado."; }
        }
        if (director != null && director.HasActiveEvent)
            EditorGUILayout.LabelField("Evento atual", director.Title);
        if (!string.IsNullOrEmpty(status))
            EditorGUILayout.HelpBox(status, MessageType.None);
    }

    void UpdateQueue()
    {
        if (!EditorApplication.isPlaying)
        {
            if (director != null) director.HoldRandomEventsForRecording = false;
            delivery = null;
            director = null;
            pending = UrbanEventKind.None;
            status = null;
            return;
        }
        if (director == null || delivery == null)
        {
            delivery = FindAnyObjectByType<DeliveryManager>();
            director = delivery != null ? delivery.Events : null;
            if (director == null || delivery.gridManager == null) return;
        }
        director.HoldRandomEventsForRecording = holdRandom || pending != UrbanEventKind.None;
        if (EditorApplication.timeSinceStartup < nextAttempt) return;
        nextAttempt = EditorApplication.timeSinceStartup + .25;
        if (pending != UrbanEventKind.None)
        {
            bool raining = delivery.gridManager.weatherManager != null && delivery.gridManager.weatherManager.IsRaining();
            if (TrainingSession.Active) status = "Abra uma fase da campanha. Os eventos exigem uma carga fora do treinamento.";
            else if (!UrbanEventRules.Allowed(pending, delivery.FaseAtual, raining))
                status = "O evento aguarda uma fase ou condição de clima compatível.";
            else if (!director.CanAdvance || director.HasActiveEvent)
                status = "Aguardando uma carga ativa, a aba Game e o fim do evento atual.";
            else if (director.TryStartRecordingEvent(pending))
            {
                status = "Ativado: " + director.Title;
                pending = UrbanEventKind.None;
            }
            else status = "Aguardando um trecho seguro ou espaço disponível para a coleta.";
        }
        Repaint();
    }
}
