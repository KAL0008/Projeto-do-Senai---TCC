// Valores do trecho selecionado, nas mesmas unidades utilizadas durante a partida.
[System.Serializable]
public struct RouteEstimate
{
    public int cells;
    public int wear;
    public int congestionCells;
    public int trafficCells;
    public float seconds;
    public float trafficDelay;
    public float weatherDelay;
    public float cost;
    public float co2;
}
