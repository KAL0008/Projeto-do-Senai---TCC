using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class RouteInfoManager : MonoBehaviour
{
    [Header("Interface")]
    public TMP_Text routeInfoText;
    public Button startRouteButton;

    private GridManager gridManager;

    void Start()
    {
        gridManager =
            FindFirstObjectByType<GridManager>();

        if (startRouteButton != null)
        {
            startRouteButton.onClick.AddListener(
                StartSelectedRoute
            );

            startRouteButton.interactable = false;
        }

        ClearRouteInfo();
    }

    public void ShowRouteInfo(
        int distance,
        int energyRequired,
        int congestionCount
    )
    {
        if (routeInfoText != null)
        {
            routeInfoText.text =
                "ROTA SELECIONADA\n\n" +
                "Distância: " +
                distance +
                " células\n" +
                "Energia: " +
                energyRequired +
                "%\n" +
                "Congestionamentos: " +
                congestionCount;
        }

        SetButtonState(true);
    }

    public void ShowNoRoute()
    {
        if (routeInfoText != null)
        {
            routeInfoText.text =
                "ROTA INDISPONÍVEL";
        }

        SetButtonState(false);
    }

    public void ShowInsufficientEnergy()
    {
        if (routeInfoText != null)
        {
            routeInfoText.text +=
                "\n\nENERGIA INSUFICIENTE";
        }

        SetButtonState(false);
    }

    public void ClearRouteInfo()
    {
        if (routeInfoText != null)
        {
            routeInfoText.text =
                "ROTA\n\n" +
                "Selecione um destino";
        }

        SetButtonState(false);
    }

    public void SetButtonState(
        bool state
    )
    {
        if (startRouteButton != null)
        {
            startRouteButton.interactable =
                state;
        }
    }

    void StartSelectedRoute()
    {
        if (gridManager != null)
        {
            gridManager.StartSelectedRoute();
        }
    }
}