using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using System.Collections.Generic;

internal static class PhaseOperationProbe
{
    static float deadline;
    static int lastCount;
    static bool campaign;
    static int expectedPhase;
    static bool manual;
    static Keyboard keyboard;
    static readonly Queue<Vector2> waypoints = new Queue<Vector2>();
    static Key[] heldKeys = System.Array.Empty<Key>();
    static int returns;
    static bool drivingLoad;
    static double checkpointDeadline;
    static InputSettings.BackgroundBehavior previousBackgroundBehavior;
    static InputSettings.EditorInputBehaviorInPlayMode previousEditorInputBehavior;
    const string CampaignKey = "UrbanLink.Validation.Campaign";

    public static void RunCampaign()
    {
        if (EditorApplication.isPlaying)
        {
            SessionState.SetBool(CampaignKey, true);
            RegisterCampaign();
            return;
        }
        EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(
            "Assets/Scenes/MainMenu.unity");
        if (EditorSceneManager.playModeStartScene == null)
        {
            Debug.LogError("PLAYTEST: cena MainMenu não encontrada.");
            if (Application.isBatchMode) EditorApplication.Exit(1);
            return;
        }
        SessionState.SetBool(CampaignKey, true);
        RegisterCampaign();
        EditorApplication.isPlaying = true;
    }

    [InitializeOnLoadMethod]
    static void RegisterCampaign()
    {
        if (!SessionState.GetBool(CampaignKey, false)) return;
        EditorApplication.update -= OpenCampaign;
        EditorApplication.update += OpenCampaign;
    }

    static void OpenCampaign()
    {
        if (!EditorApplication.isPlaying) return;
        EditorApplication.update -= OpenCampaign;
        SessionState.EraseBool(CampaignKey);
        campaign = true;
        expectedPhase = 1;
        var args = System.Environment.GetCommandLineArgs();
        manual = System.Array.IndexOf(args, "-urbanlinkManual") >= 0;
        if (manual) Random.InitState(41017);
        int startArg = System.Array.IndexOf(args, "-urbanlinkStartPhase");
        if (startArg >= 0 && startArg + 1 < args.Length)
            int.TryParse(args[startArg + 1], out expectedPhase);
        if (!PhaseProgress.SelectPhase(expectedPhase))
        {
            Debug.LogError($"PLAYTEST: fase inicial {expectedPhase} indisponível.");
            Stop();
            return;
        }
        SceneManager.LoadScene("Game");
        EditorApplication.update += StartCampaignPhase;
    }

    static void StartCampaignPhase()
    {
        var game = Object.FindAnyObjectByType<DeliveryManager>();
        if (game == null || game.FaseAtual != expectedPhase) return;
        EditorApplication.update -= StartCampaignPhase;
        Start();
    }

    static void Start()
    {
        var game = Object.FindAnyObjectByType<DeliveryManager>();
        if (!EditorApplication.isPlaying || game == null) return;
        game.StartGame();
        game.gridManager.ManualDriver.SetDrivingMode(manual);
        if (manual)
        {
            previousBackgroundBehavior = InputSystem.settings.backgroundBehavior;
            previousEditorInputBehavior = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            keyboard = InputSystem.AddDevice<Keyboard>();
            Application.runInBackground = true;
        }
        returns = 0;
        drivingLoad = false;
        waypoints.Clear();
        deadline = Time.realtimeSinceStartup + 900;
        lastCount = -1;
        EditorApplication.update -= Tick;
        EditorApplication.update += Tick;
    }

    static void Tick()
    {
        var game = Object.FindAnyObjectByType<DeliveryManager>();
        if (!EditorApplication.isPlaying || game == null) { Stop(); return; }
        var grid = game.gridManager;
        var plan = grid.LogisticsPlan;
        if (game.GetCompletedDeliveries() != lastCount)
        {
            lastCount = game.GetCompletedDeliveries();
            Debug.Log($"PLAYTEST Fase {game.FaseAtual}: {lastCount}/{game.GetDeliveriesToFinish()} entregas.");
        }
        if (Time.realtimeSinceStartup >= deadline) { Debug.LogWarning("PLAYTEST: tempo de observação esgotado."); Stop(); return; }
        if (OperationReportView.BlocksInput)
        {
            if (plan.reportView != null && plan.reportView.gameObject.activeInHierarchy) plan.reportView.Close();
            return;
        }
        if (manual && drivingLoad && grid.IsAtDistributionCenter() && !plan.OperationActive)
        {
            Debug.Log($"PLAYTEST manual: retorno {++returns} ao Centro após {lastCount} entregas.");
            drivingLoad = false;
            waypoints.Clear();
            SetKeys();
        }
        if (game.IsPhaseCompleted())
        {
            bool atCenter = grid.IsAtDistributionCenter();
            Debug.Log($"PLAYTEST fim da fase {game.FaseAtual}: centro={atCenter}, estrelas={game.Learning.GetCurrentStars()}.");
            if (campaign && atCenter && !manual && expectedPhase < PhaseProgress.TotalPhases)
            {
                expectedPhase++;
                game.AdvanceToNextPhase();
                if (game.FaseAtual != expectedPhase)
                {
                    Debug.LogError($"PLAYTEST: transição para fase {expectedPhase} falhou.");
                    Stop();
                    return;
                }
                Start();
                return;
            }
            if (campaign && atCenter)
            {
                campaign = false;
                Stop();
                if (Application.isBatchMode) EditorApplication.Exit(0);
                return;
            }
            Stop();
            return;
        }
        var recovery = game.GetComponent<VehicleRecoveryManager>();
        if (recovery != null && recovery.IsBlocking)
        {
            if (recovery.State == VehicleRecoveryManager.RecoveryState.AwaitingConfirmation) recovery.ConfirmRecovery();
            else if (recovery.State == VehicleRecoveryManager.RecoveryState.Completed) recovery.CloseResult();
            return;
        }
        if (manual && plan.HasConfirmedPlan)
        {
            DriveManual(game, grid);
            return;
        }
        if (grid.IsMoving()) return;
        if (!plan.OperationActive)
        {
            if (!game.CanTakeOrder()) return;
            game.TakeOrder();
            if (!game.HasActiveDelivery())
            {
                for (int i = 0; i < 3 && !game.CanAcceptOrderOffer(); i++) game.SelectOrderOffer(i);
                if (game.CanAcceptOrderOffer()) game.TakeOrder();
            }
            return;
        }
        if (!plan.HasConfirmedPlan)
        {
            if (!grid.ApplyDeliveryTour(grid.routeInfoManager.TourPriorities, true, out var reason, false) ||
                !plan.ConfirmPlan(out reason))
            {
                if (recovery != null && recovery.TryOpenRouteAssistance())
                {
                    Debug.Log("PLAYTEST: assistência solicitada após bloqueio do plano.");
                    return;
                }
                Debug.LogWarning("PLAYTEST: " + reason);
                Stop();
            }
            else if (manual)
            {
                QueueManualRoute(grid);
                drivingLoad = true;
            }
            return;
        }
        grid.StartSelectedRoute();
        if (grid.IsMoving() || game.IsPhaseCompleted()) return;
        if (grid.CanRequestRouteAssistance && recovery != null && recovery.TryOpenRouteAssistance())
        {
            Debug.Log("PLAYTEST: assistência solicitada após bloqueio de saída.");
            return;
        }
        Debug.LogWarning($"PLAYTEST: saída bloqueada na fase {game.FaseAtual}. {game.OperationNotice}");
        Stop();
    }

    static void Stop()
    {
        EditorApplication.update -= Tick;
        if (keyboard != null)
        {
            InputSystem.RemoveDevice(keyboard);
            InputSystem.settings.backgroundBehavior = previousBackgroundBehavior;
            InputSystem.settings.editorInputBehaviorInPlayMode = previousEditorInputBehavior;
            keyboard = null;
            heldKeys = System.Array.Empty<Key>();
        }
        if (campaign && Application.isBatchMode) EditorApplication.Exit(1);
        campaign = false;
    }

    static Vector2 Position(GridCell cell) => ((RectTransform)cell.transform).anchoredPosition;

    static void QueueManualRoute(GridManager grid)
    {
        waypoints.Clear();
        if (grid.VehicleCell.ServiceEntrance != null)
            waypoints.Enqueue(grid.VehicleCell.ServiceRoadGate);
        foreach (var cell in grid.PlannedRoute)
        {
            if (cell.ServiceEntrance != null)
            {
                waypoints.Enqueue(cell.ServiceRoadGate);
                waypoints.Enqueue(cell.ServiceParkingPosition);
                continue;
            }
            Vector2 position = Position(cell);
            if (cell.DeliveryAddressLot != null)
                position += (Position(cell.DeliveryAddressLot) - position).normalized * grid.cellSize * .21f;
            waypoints.Enqueue(position);
        }
        checkpointDeadline = EditorApplication.timeSinceStartup + 45;
        Debug.Log("PLAYTEST manual: percurso " + string.Join(" → ", waypoints));
    }

    static void DriveManual(DeliveryManager game, GridManager grid)
    {
        if (grid.IsConfirmingDelivery)
        {
            SetKeys();
            return;
        }
        if (EditorApplication.timeSinceStartup > checkpointDeadline)
        {
            string target = waypoints.Count == 0 ? "fim" : waypoints.Peek().ToString();
            Debug.LogWarning($"PLAYTEST manual: sem progresso em {grid.RecoveryVehiclePosition}, alvo {target}, célula {grid.VehicleCell?.row}/{grid.VehicleCell?.column} ({grid.VehicleCell?.baseCellType}), controle {grid.ManualDriver.CanControl}, trânsito {grid.IsWaitingForTraffic}, teclas {string.Join(",", heldKeys)}, teclado atual {Keyboard.current == keyboard}, habilitado {keyboard.enabled}, entregas {lastCount}. {game.OperationNotice}");
            Stop();
            return;
        }
        if (waypoints.Count == 0) { SetKeys(); return; }
        Vector2 offset = waypoints.Peek() - grid.RecoveryVehiclePosition;
        float tolerance = grid.cellSize * .095f;
        GridCell next = grid.LogisticsPlan.NextConfirmedDelivery;
        bool stoppingAtDelivery = next != null && Vector2.Distance(waypoints.Peek(), Position(next)) <= grid.cellSize * .25f;
        if (offset.magnitude <= tolerance || stoppingAtDelivery && grid.CanHandOverDelivery)
        {
            SetKeys();
            if (stoppingAtDelivery)
            {
                if (!grid.CanHandOverDelivery) return;
                SetKeys(Key.Space);
            }
            waypoints.Dequeue();
            checkpointDeadline = EditorApplication.timeSinceStartup + 45;
            return;
        }
        if (grid.IsWaitingForTraffic || !grid.IsMoving() && heldKeys.Length > 0 && Time.frameCount % 12 == 0)
        {
            SetKeys();
            return;
        }
        var keys = new List<Key>(2);
        if (Mathf.Abs(offset.x) > tolerance * .65f) keys.Add(offset.x > 0 ? Key.D : Key.A);
        if (Mathf.Abs(offset.y) > tolerance * .65f) keys.Add(offset.y > 0 ? Key.W : Key.S);
        SetKeys(keys.ToArray());
    }

    static void SetKeys(params Key[] keys)
    {
        keyboard.MakeCurrent();
        if (System.Linq.Enumerable.SequenceEqual(heldKeys, keys)) return;
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
        heldKeys = keys;
    }
}
