using System;
using UnityEngine;

/// <summary>
/// Aplica prazos progressivos com uma margem mínima para percorrer os destinos.
/// Pedidos, eventos e tamanho do mapa continuam nos respectivos gestores.
/// </summary>
[DefaultExecutionOrder(-200)]
public class PhaseDeliveryDifficultyManager : MonoBehaviour
{
    [Serializable]
    public class PhaseTiming
    {
        [Min(1)] public int minimumSeconds;
        [Min(1)] public int maximumSeconds;
        [Min(0f)] public float extraSecondsPerAdditionalOrder;

        public PhaseTiming(int minimum, int maximum, float extra)
        {
            minimumSeconds = minimum;
            maximumSeconds = maximum;
            extraSecondsPerAdditionalOrder = extra;
        }
    }

    public DeliveryManager deliveryManager;

    [Tooltip("Índice 0 = fase 1; índice 4 = fase 5.")]
    public PhaseTiming[] phaseTimings =
    {
        new PhaseTiming(20, 28, 8f),
        new PhaseTiming(18, 26, 7f),
        new PhaseTiming(16, 24, 6f),
        new PhaseTiming(14, 22, 5f),
        new PhaseTiming(12, 20, 4f)
    };

    private int appliedPhase = -1;

    // A distância e o clima nunca tornam o prazo menor que uma rota executável.
    // A folga diminui gradualmente; não há reinício nas paradas da mesma carga.
    public static float AdjustDeadline(float offeredSeconds, float tourSeconds, int stops, int phase)
    {
        int index = Mathf.Clamp(phase, 1, DeliveryManager.TotalPhases) - 1;
        float margin = 1.8f - .15f * index;
        // Nas fases finais, ainda há tempo para ler e escolher a próxima parada.
        float thinkingTime = (index < 2 ? 6f - index : 7f - index) * Mathf.Max(1, stops);
        return Mathf.Ceil(Mathf.Max(offeredSeconds, tourSeconds * margin + thinkingTime));
    }

    void Awake()
    {
        if (deliveryManager == null)
            deliveryManager = FindAnyObjectByType<DeliveryManager>();
    }

    void Update()
    {
        if (deliveryManager == null)
            return;

        int currentPhase = deliveryManager.FaseAtual;
        if (currentPhase != appliedPhase)
            ApplyDifficulty(currentPhase);
    }

    void ApplyDifficulty(int phaseNumber)
    {
        if (phaseTimings == null || phaseTimings.Length < DeliveryManager.TotalPhases)
        {
            Debug.LogError("Configure cinco valores em Phase Timings.", this);
            return;
        }

        int index = Mathf.Clamp(phaseNumber - 1, 0, DeliveryManager.TotalPhases - 1);
        PhaseTiming timing = phaseTimings[index];
        if (timing == null)
        {
            Debug.LogError("O tempo da fase " + phaseNumber + " não foi configurado.", this);
            return;
        }

        int minimum = Mathf.Max(1, timing.minimumSeconds);
        deliveryManager.minimumDeliveryTime = minimum;
        deliveryManager.maximumDeliveryTime = Mathf.Max(minimum, timing.maximumSeconds);
        deliveryManager.extraSecondsPerOrder = Mathf.Max(0f, timing.extraSecondsPerAdditionalOrder);
        appliedPhase = phaseNumber;

        Debug.Log(
            "Dificuldade da fase " + phaseNumber
            + " | Prazo: " + deliveryManager.minimumDeliveryTime
            + "–" + deliveryManager.maximumDeliveryTime + "s"
            + " | Tempo extra por pedido adicional: "
            + deliveryManager.extraSecondsPerOrder + "s",
            this
        );
    }
}
