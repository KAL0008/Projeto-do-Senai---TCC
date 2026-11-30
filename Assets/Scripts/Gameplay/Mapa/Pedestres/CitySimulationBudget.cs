using System;

// Bounded work per rendered frame; debt is retained rather than silently discarded.
public sealed class CitySimulationBudget
{
    public double PendingSeconds {get;private set;}
    public double ProcessedSeconds {get;private set;}
    public double PeakBacklogSeconds {get;private set;}
    public bool Overloaded=>PendingSeconds>2;
    public void Add(float seconds)
    {
        if(float.IsNaN(seconds)||float.IsInfinity(seconds)||seconds<0)throw new ArgumentOutOfRangeException(nameof(seconds));
        PendingSeconds+=seconds;PeakBacklogSeconds=Math.Max(PeakBacklogSeconds,PendingSeconds);
    }
    public bool Consume(float step)
    {
        if(step<=0||float.IsNaN(step)||float.IsInfinity(step))throw new ArgumentOutOfRangeException(nameof(step));
        if(PendingSeconds+1e-8<step)return false;
        PendingSeconds=Math.Max(0,PendingSeconds-step);ProcessedSeconds+=step;return true;
    }
    public void DiscardPending() => PendingSeconds = 0;
    public void Reset(){PendingSeconds=ProcessedSeconds=PeakBacklogSeconds=0;}
}
