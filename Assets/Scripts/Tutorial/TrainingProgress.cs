using System;
using UnityEngine;

// Progress only: this class never moves vehicles, changes cargo or grants resources.
public sealed class TrainingProgress
{
    public enum Status { NotStarted, Running, Interrupted, Skipped, Completed }
    [Serializable] public sealed class Save
    {
        public int version = 2;
        public Status status;
        public string stepId = "welcome";
        public int completedSteps;
        public bool everCompleted;
    }
    public interface IStore { string Read(); void Write(string json); }
    public sealed class PreferencesStore : IStore
    {
        const string Key = "UrbanLinkFlow.FirstDay.v2";
        public string Read() => PlayerPrefs.GetString(Key, "");
        public void Write(string json) { PlayerPrefs.SetString(Key, json); PlayerPrefs.Save(); }
    }
    readonly IStore store;
    Save state;
    public event Action<TrainingStep> StepChanged;
    public event Action<TrainingStep> InstructionRepeated;
    public event Action<Status> StatusChanged;
    public Status CurrentStatus => state.status;
    public bool EverCompleted => state.everCompleted;
    public int CompletedSteps => state.completedSteps;
    public float Fraction => (float)state.completedSteps / TrainingStep.Count;
    public TrainingStep Current => TrainingStep.At(Mathf.Min(state.completedSteps, TrainingStep.Count - 1));
    public TrainingProgress(IStore store)
    {
        this.store = store ?? throw new ArgumentNullException(nameof(store));
        try { state = JsonUtility.FromJson<Save>(store.Read()); }
        catch (ArgumentException) { state = null; }
        if (!Valid(state)) state = new Save();
        // Scene state is not serialized. Reopening always offers a fresh mission.
        if (state.status == Status.Running) { state.status = Status.Interrupted; Persist(); }
    }
    static bool Valid(Save value)
    {
        if (value == null || value.version != 2 || !Enum.IsDefined(typeof(Status), value.status)
            || value.completedSteps < 0 || value.completedSteps > TrainingStep.Count) return false;
        if (value.status == Status.Completed)
            return value.completedSteps == TrainingStep.Count && value.everCompleted && value.stepId == "finished";
        return value.completedSteps < TrainingStep.Count
            && value.stepId == TrainingStep.At(value.completedSteps).Id;
    }
    public void Begin()
    {
        bool completed = state.everCompleted;
        state = new Save { status = Status.Running, everCompleted = completed };
        Persist(); StatusChanged?.Invoke(state.status); StepChanged?.Invoke(Current);
    }
    // Call from a verified game action, never from a generic click/Next button.
    public bool Observe(string action)
    {
        if (state.status != Status.Running || action != Current.ExpectedAction) return false;
        state.completedSteps++;
        if (state.completedSteps == TrainingStep.Count)
        {
            state.status = Status.Completed; state.everCompleted = true; state.stepId = "finished";
            Persist(); StatusChanged?.Invoke(state.status); return true;
        }
        state.stepId = Current.Id;
        Persist(); StepChanged?.Invoke(Current); return true;
    }
    public void Repeat() { if (state.status == Status.Running) InstructionRepeated?.Invoke(Current); }
    public void Skip() => End(Status.Skipped);
    public void Interrupt() => End(Status.Interrupted);
    void End(Status status)
    {
        if (state.status != Status.Running) return;
        state.status = status; Persist(); StatusChanged?.Invoke(status);
    }
    void Persist() => store.Write(JsonUtility.ToJson(state));
}
