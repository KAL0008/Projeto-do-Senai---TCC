using UnityEngine;

[DefaultExecutionOrder(500)]
[DisallowMultipleComponent]
public sealed class FirstDayTraining : MonoBehaviour
{
    public GuidedTraining presentation;
    public TrainingProgress Progress { get; private set; }
    public GridManager Grid { get; private set; }
    static FirstDayTraining instance;
    static string StepId => instance != null && instance.Progress != null ? instance.Progress.Current.Id : "";
    static bool Running => instance != null && instance.Progress != null &&
        instance.Progress.CurrentStatus == TrainingProgress.Status.Running;

    public static bool AllowsMapNavigation => Running && StepId != "welcome";
    public static bool AllowsOpeningCenter => Running && instance.Progress.CompletedSteps >= 3;
    public static bool AllowsSelectingCargo => Running && (StepId == "cargo" || StepId == "accept");
    public static bool AllowsAccepting => Running && StepId == "accept";
    public static bool AllowsDriving => Running && instance.passedConfirmation && StepId != "report";
    public static bool AllowsManualInput => AllowsDriving && StepId != "automatic";
    public static bool AllowsAutomaticStart => AllowsDriving && StepId != "manual" && StepId != "replan";
    public static bool AllowsDelivery => Running && StepId == "delivery";
    public static bool AllowsReplanning => Running && instance.passedConfirmation && StepId != "manual";
    public static bool AllowsRouteGeneration => Running && (StepId == "route" || StepId == "confirm" ||
        StepId == "reconfirm" || AllowsReplanning && instance.Grid.LogisticsPlan.MovementLocked);
    public static bool AllowsSketch => AllowsRouteGeneration || Running && (StepId == "sketch" || StepId == "undo");
    public static bool AllowsConfirmation => Running && (StepId == "confirm" || StepId == "reconfirm" ||
        instance.passedConfirmation && StepId != "replan");
    public static bool ShouldPauseAutomatic => Running && StepId == "replan";
    public static bool AllowsCell(GridCell cell) => Running && cell != null &&
        (StepId == "fuel" && cell.IsFuelStation() || StepId == "workshop" && cell.IsWorkshop());
    bool passedConfirmation;

    void Awake()
    {
        instance = this;
        Progress = new TrainingProgress(new TrainingProgress.PreferencesStore());
        Grid = GetComponent<DeliveryManager>().gridManager;
    }

    void Start()
    {
        Progress.StepChanged += OnStepChanged;
        Progress.InstructionRepeated += presentation.ShowInstruction;
        Progress.StatusChanged += OnStatusChanged;
        var oldHelp = GetComponent<GameplayTutorial>();
        if (oldHelp != null)
        {
            oldHelp.enabled = false;
            if (oldHelp.guidancePanel != null) oldHelp.guidancePanel.SetActive(false);
            if (oldHelp.helpButton != null) oldHelp.helpButton.gameObject.SetActive(false);
            if (oldHelp.centerHelpButton != null) oldHelp.centerHelpButton.gameObject.SetActive(false);
        }
        presentation.Initialize(this);
        Progress.Begin();
    }

    public static void Observe(string action)
    {
        if (!Running) return;
        if (action == "vehicle.selected" && StepId == "vehicles" &&
            instance.Grid.vehicleManager.currentVehicle != VehicleManager.VehicleType.Bicycle) return;
        if (action == "cargo.delivered.partial" && StepId == "delivery")
            instance.presentation.CelebrateDelivery();
        instance.Progress.Observe(action);
    }

    void OnStepChanged(TrainingStep step)
    {
        if (step.Id == "manual")
        {
            passedConfirmation = true;
            Grid.ManualDriver?.SetDrivingMode(true);
            Grid.Navigation?.LocateVehicle();
        }
        if (step.Id == "sequence" || step.Id == "sketch")
            Grid.routeInfoManager.SetPlannerOpen(false);
        if (step.Id == "replan")
            Grid.routeInfoManager.SetPlannerOpen(true);
        if (step.Id == "fuel" || step.Id == "workshop")
        {
            Grid.routeInfoManager.SetPlannerOpen(false);
            Grid.Navigation?.ShowCity();
        }
        presentation.ShowInstruction(step);
        if (step.Id != "welcome") GameAudio.Play(GameSound.Select);
    }

    void OnStatusChanged(TrainingProgress.Status status)
    {
        if (status != TrainingProgress.Status.Completed) return;
        TrainingSession.Finish(true);
        presentation.ShowCompletion(Grid.LogisticsPlan.ActiveOperation);
        GameAudio.Play(GameSound.PhaseComplete);
    }

    public void PerformPromptAction()
    {
        if (!Running) return;
        if (StepId == "welcome") Observe("mission.started");
        else if (StepId == "rain" && Grid.weatherManager != null)
        {
            Grid.weatherManager.DemonstrateTrainingRain();
            Grid.routeInfoManager.RefreshOperationReview();
        }
        else if (StepId == "automatic") Grid.ManualDriver?.SetDrivingMode(false);
    }

    public void Skip()
    {
        Progress.Skip();
        TrainingSession.StartPhaseOne();
    }

    public void Replay()
    {
        Progress.Interrupt();
        TrainingSession.Replay();
    }

    void OnDisable()
    {
        Progress?.Interrupt();
        if (instance == this) instance = null;
    }
}
