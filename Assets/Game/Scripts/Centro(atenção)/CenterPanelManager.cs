using UnityEngine;
using UnityEngine.UI;

public class CenterPanelManager : MonoBehaviour
{
    [Header("Managers")]
    public GridManager gridManager;
    public DeliveryManager deliveryManager;

    [Header("Interface")]
    public GameObject centerPanel;
    public Button openCenterButton;

    private bool wasAvailable;
    private int previousPhase;

    void Awake()
    {
        SetPanelVisible(false);

        if (openCenterButton != null)
        {
            openCenterButton.gameObject.SetActive(false);
        }
    }

    void Update()
    {
        bool available = CanOpenCenter();

        int phase = deliveryManager != null
            ? deliveryManager.FaseAtual
            : 0;

        if (!available)
        {
            SetPanelVisible(false);
        }
        else if (!wasAvailable || phase != previousPhase)
        {
            SetPanelVisible(true);
        }

        wasAvailable = available;
        previousPhase = phase;

        RefreshOpenButton();
    }

    public bool CanOpenCenter()
    {
        return gridManager != null
            && deliveryManager != null
            && deliveryManager.HasPhaseStarted()
            && !deliveryManager.IsPhaseCompleted()
            && gridManager.IsAtDistributionCenter();
    }

    public void OpenPanel()
    {
        if (!CanOpenCenter())
        {
            return;
        }

        wasAvailable = true;
        previousPhase = deliveryManager.FaseAtual;

        SetPanelVisible(true);
        RefreshOpenButton();
    }

    public void ClosePanel()
    {
        // Evita reabertura automatica ate a proxima chegada ao Centro.
        wasAvailable = CanOpenCenter();

        previousPhase = deliveryManager != null
            ? deliveryManager.FaseAtual
            : 0;

        SetPanelVisible(false);
        RefreshOpenButton();
    }

    public void TakeOrder()
    {
        if (!CanOpenCenter()
            || centerPanel == null
            || !centerPanel.activeInHierarchy
            || !deliveryManager.CanTakeOrder())
        {
            return;
        }

        deliveryManager.TakeOrder();

        if (deliveryManager.HasActiveDelivery())
        {
            ClosePanel();
        }
    }

    void SetPanelVisible(bool visible)
    {
        if (centerPanel == null)
        {
            return;
        }

        if (centerPanel.activeSelf != visible)
        {
            centerPanel.SetActive(visible);
        }

        if (visible)
        {
            centerPanel.transform.SetAsLastSibling();
        }
    }

    void RefreshOpenButton()
    {
        if (openCenterButton == null)
        {
            return;
        }

        bool visible = CanOpenCenter()
            && centerPanel != null
            && !centerPanel.activeSelf;

        openCenterButton.gameObject.SetActive(visible);
        openCenterButton.interactable = visible;
    }
}