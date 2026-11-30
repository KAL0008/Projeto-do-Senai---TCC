using System;
using System.Collections.Generic;
using UnityEditor;

public static class TrainingProgressChecks
{
    sealed class MemoryStore : TrainingProgress.IStore
    {
        public string json = "";
        public string Read() => json;
        public void Write(string value) => json = value;
    }
    public static void Validate() { foreach (var line in RunChecks()) UnityEngine.Debug.Log(line); }
    public static List<string> RunChecks()
    {
        var lines = new List<string>();
        void Check(bool value, string label) { if (!value) throw new Exception(label); lines.Add("PASS " + label); }
        var store = new MemoryStore(); var progress = new TrainingProgress(store);
        Check(progress.CurrentStatus == TrainingProgress.Status.NotStarted, "Primeira visita sem progresso falso");
        int changes = 0, repeats = 0;
        progress.StepChanged += _ => changes++;
        progress.InstructionRepeated += _ => repeats++;
        progress.Begin();
        Check(!progress.Observe("click") && progress.CompletedSteps == 0, "Clique genérico não avança");
        Check(!progress.Observe("plan.confirmed"), "Evento de etapa futura não avança");
        progress.Repeat(); Check(repeats == 1 && progress.CompletedSteps == 0, "Repetir não conclui ação");
        Check(progress.Observe("mission.started"), "Condição esperada avança");
        Check(!progress.Observe("mission.started"), "Evento duplicado não avança duas vezes");
        var reopened = new TrainingProgress(store);
        Check(reopened.CurrentStatus == TrainingProgress.Status.Interrupted, "Reabertura reconhece sessão interrompida");
        reopened.Begin(); Check(reopened.CompletedSteps == 0, "Reinício não restaura mundo incompleto");
        reopened.Skip(); Check(reopened.CurrentStatus == TrainingProgress.Status.Skipped && !reopened.EverCompleted, "Pular não marca conclusão");
        Check(!reopened.Observe("mission.started"), "Sessão encerrada ignora eventos");
        reopened.Begin(); var ids = new HashSet<string>(); var actions = new HashSet<string>();
        for (int i = 0; i < TrainingStep.Count; i++)
        {
            var step = TrainingStep.At(i);
            Check(ids.Add(step.Id) && actions.Add(step.ExpectedAction), "Identidade e condição únicas: " + step.Id);
            Check(reopened.Observe(step.ExpectedAction), "Ação aceita: " + step.Id);
        }
        Check(reopened.Fraction == 1 && reopened.EverCompleted && reopened.CurrentStatus == TrainingProgress.Status.Completed, "Conclusão exige todas as ações");
        reopened = new TrainingProgress(store);
        Check(reopened.EverCompleted && reopened.CurrentStatus == TrainingProgress.Status.Completed, "Conclusão persistida");
        reopened.Begin(); reopened.Interrupt(); Check(reopened.EverCompleted, "Repetição preserva conclusão anterior");
        store.json = "{invalid"; Check(new TrainingProgress(store).CompletedSteps == 0, "Registro inválido tem recuperação segura");
        store.json = "{\"version\":999}"; Check(new TrainingProgress(store).CurrentStatus == TrainingProgress.Status.NotStarted, "Versão desconhecida não inventa progresso");
        Check(changes == 2, "Eventos emitidos somente nas transições reais");
        return lines;
    }
}
