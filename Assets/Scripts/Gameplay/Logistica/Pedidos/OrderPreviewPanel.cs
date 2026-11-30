using UnityEngine;
using UnityEngine.UI;

public class OrderPreviewPanel : MonoBehaviour
{
    [Header("Referências")]
    public CenterPanelManager centerPanelManager;
    public DeliveryManager deliveryManager;
    public GameObject previewPanel;
    public Button acceptCargoButton;

    private bool isConfigured;

    private void Start()
    {
        if (!HasValidReferences())
        {
            Debug.LogError(
                "Configure as referências do OrderPreviewPanel no Inspector.",
                this);

            enabled = false;
            return;
        }

        deliveryManager.takeOrderButton = acceptCargoButton;

        if (!HasPersistentAcceptHandler())
            acceptCargoButton.onClick.AddListener(AcceptCargo);

        isConfigured = true;
        RefreshButtons(CanViewOrders());
    }

    private void LateUpdate()
    {
        if (!isConfigured)
            return;

        bool canViewOrders = CanViewOrders();

        RefreshButtons(canViewOrders);
    }

    private bool HasValidReferences()
    {
        bool hasMissingReference =
            centerPanelManager == null
            || deliveryManager == null
            || previewPanel == null
            || acceptCargoButton == null
            || centerPanelManager.centerPanel == null;

        if (hasMissingReference)
            return false;

        return previewPanel != centerPanelManager.centerPanel;
    }

    private bool CanViewOrders()
    {
        return isConfigured
            && centerPanelManager.centerPanel.activeInHierarchy
            && centerPanelManager.CanOpenCenter()
            && deliveryManager.CanTakeOrder();
    }

    private void RefreshButtons(bool canViewOrders)
    {
        acceptCargoButton.interactable =
            canViewOrders
            && previewPanel.activeInHierarchy
            && deliveryManager.CanAcceptOrderOffer();
    }

    public void ClosePanel()
    {
        if (previewPanel == null || !previewPanel.activeSelf)
            return;

        previewPanel.SetActive(false);

        if (isConfigured)
            RefreshButtons(CanViewOrders());
    }

    public void AcceptCargo()
    {
        if (!CanViewOrders()
            || !previewPanel.activeInHierarchy
            || !deliveryManager.CanAcceptOrderOffer())
        {
            return;
        }

        centerPanelManager.TakeOrder();

        if (deliveryManager.HasActiveDelivery())
            ClosePanel();

        RefreshButtons(CanViewOrders());
    }

    private void OnDisable()
    {
        ClosePanel();
    }

    private void OnDestroy()
    {
        if (!isConfigured)
            return;

        acceptCargoButton.onClick.RemoveListener(AcceptCargo);
    }

    private bool HasPersistentAcceptHandler()
    {
        for (int i = 0; i < acceptCargoButton.onClick.GetPersistentEventCount(); i++)
            if (acceptCargoButton.onClick.GetPersistentTarget(i) == this
                && acceptCargoButton.onClick.GetPersistentMethodName(i) == nameof(AcceptCargo))
                return true;
        return false;
    }
}
