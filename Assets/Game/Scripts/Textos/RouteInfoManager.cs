using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class RouteInfoManager : MonoBehaviour
{
    [Header("Interface")]
    public TMP_Text routeInfoText;
    public Button startRouteButton;
    private GridManager gridManager;
    private string baseText = "";

    void Start()
    {
        gridManager = FindFirstObjectByType<GridManager>();
        if (startRouteButton != null) startRouteButton.onClick.AddListener(StartSelectedRoute);
        ClearRouteInfo();
    }
    void OnDestroy()
    {
        if (startRouteButton != null) startRouteButton.onClick.RemoveListener(StartSelectedRoute);
    }
    public void ShowRouteInfo(int distance, int wearRequired, int congestionCount)
    {
        baseText = "ROTA SELECIONADA\n\nDistância: " + distance + " células\nDesgaste: "
            + wearRequired + "%\nCongestionamentos: " + congestionCount;
        SetText(baseText);
        SetButtonState(true);
    }
    public void ShowFuelRequirement(string label, float required, float reserve)
    {
        baseText += "\n" + label + " na rota: " + required.ToString("0.#") + "%"
            + "\nReserva até o posto: " + reserve.ToString("0.#") + "%";
        SetText(baseText);
    }
    public void ShowInsufficientFuel()
    {
        SetText(baseText + "\n\nAUTONOMIA INSUFICIENTE\nAbasteça ou escolha uma rota menor.");
        SetButtonState(false);
    }
    public void ShowNoRoute() { SetText("ROTA INDISPONÍVEL"); SetButtonState(false); }
    public void ShowInsufficientCondition()
    {
        SetText(baseText + "\n\nDESGASTE ALTO PARA ESTA ROTA");
        SetButtonState(false);
    }
    public void ClearRouteInfo()
    {
        baseText = "ROTA\n\nSelecione um destino";
        SetText(baseText);
        SetButtonState(false);
    }
    void SetText(string text) { if (routeInfoText != null) routeInfoText.text = text; }
    public void SetButtonState(bool state)
    {
        if (startRouteButton != null) startRouteButton.interactable = state;
    }
    void StartSelectedRoute() { if (gridManager != null) gridManager.StartSelectedRoute(); }
}
