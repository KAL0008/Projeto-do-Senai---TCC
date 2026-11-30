using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

internal static class ManualInputPlaytest
{
    static Keyboard keyboard;
    static GridManager grid;
    static Vector2 origin;
    static double deadline;

    static void Start()
    {
        grid = Object.FindAnyObjectByType<GridManager>();
        if (!EditorApplication.isPlaying || grid == null || !grid.ManualDriver.ManualEnabled ||
            !grid.ManualDriver.CanControl || grid.LogisticsPlan == null || !grid.LogisticsPlan.HasConfirmedPlan)
        {
            Debug.LogWarning("Abra a fase, ative o manual e confirme a rota antes do teste.");
            return;
        }
        Stop();
        origin = grid.RecoveryVehiclePosition;
        keyboard = InputSystem.AddDevice<Keyboard>();
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.S));
        deadline = EditorApplication.timeSinceStartup + 1;
        EditorApplication.update += Update;
    }

    static void Update()
    {
        if (EditorApplication.isPlaying && EditorApplication.timeSinceStartup < deadline) return;
        if (grid != null)
            Debug.Log($"Teste manual: deslocamento de {Vector2.Distance(origin, grid.RecoveryVehiclePosition):F2} unidades.");
        Stop();
    }

    static void Stop()
    {
        EditorApplication.update -= Update;
        if (keyboard == null) return;
        InputSystem.RemoveDevice(keyboard);
        keyboard = null;
    }
}
