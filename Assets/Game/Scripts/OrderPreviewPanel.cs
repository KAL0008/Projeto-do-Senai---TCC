using UnityEngine;
using UnityEngine.UI;

// Coloque em um objeto ativo fora dos paineis do Centro.
public class OrderPreviewPanel : MonoBehaviour
{
    [Header("Managers")]
    public CenterPanelManager centerPanelManager;
    public DeliveryManager deliveryManager;

    [Header("Interface")]
    public GameObject previewPanel;
    public Button viewOrdersButton;
    public Button acceptCargoButton;
    public Button backButton;

    private bool ready;

    void Awake()
    {
        if (previewPanel != null) previewPanel.SetActive(false);
    }

    void Start()
    {
        if (centerPanelManager == null || deliveryManager == null
            || previewPanel == null || viewOrdersButton == null
            || acceptCargoButton == null || backButton == null
            || centerPanelManager.centerPanel == null)
        {
            Debug.LogError("Configure todas as referencias do OrderPreviewPanel.", this);
            enabled = false;
            return;
        }

        if (previewPanel == centerPanelManager.centerPanel
            || viewOrdersButton == acceptCargoButton
            || viewOrdersButton == backButton || acceptCargoButton == backButton)
        {
            Debug.LogError("Use um painel de previa separado e tres botoes diferentes.", this);
            enabled = false;
            return;
        }

        // DeliveryManager controla se a carga pode ser aceita.
        deliveryManager.takeOrderButton = acceptCargoButton;
        viewOrdersButton.onClick.AddListener(OpenPanel);
        acceptCargoButton.onClick.AddListener(AcceptCargo);
        backButton.onClick.AddListener(ClosePanel);
        ready = true;
        RefreshButtons();
    }

    void LateUpdate()
    {
        if (!ready) return;
        if (!CanViewOrders()) ClosePanel();
        RefreshButtons();
    }

    bool CanViewOrders()
    {
        return ready && centerPanelManager.centerPanel.activeInHierarchy
            && centerPanelManager.CanOpenCenter() && deliveryManager.CanTakeOrder();
    }

    void RefreshButtons()
    {
        viewOrdersButton.interactable = CanViewOrders() && !previewPanel.activeSelf;
        acceptCargoButton.interactable = CanViewOrders()
            && previewPanel.activeInHierarchy && deliveryManager.CanAcceptOrderOffer();
    }

    public void OpenPanel()
    {
        if (!CanViewOrders()) return;
        previewPanel.SetActive(true);
        previewPanel.transform.SetAsLastSibling();
        RefreshButtons();
    }

    public void ClosePanel()
    {
        // Fechar nao altera os pedidos, os veiculos nem o prazo da oferta.
        if (previewPanel != null && previewPanel.activeSelf)
            previewPanel.SetActive(false);
    }

    public void AcceptCargo()
    {
        if (!CanViewOrders() || !previewPanel.activeInHierarchy
            || !deliveryManager.CanAcceptOrderOffer()) return;

        centerPanelManager.TakeOrder();
        if (deliveryManager.HasActiveDelivery()) ClosePanel();
        RefreshButtons();
    }

    void OnDisable()
    {
        ClosePanel();
    }

    void OnDestroy()
    {
        if (!ready) return;
        viewOrdersButton.onClick.RemoveListener(OpenPanel);
        acceptCargoButton.onClick.RemoveListener(AcceptCargo);
        backButton.onClick.RemoveListener(ClosePanel);
    }
}
