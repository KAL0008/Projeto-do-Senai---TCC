using UnityEngine;

public class CenterPanelManager : MonoBehaviour
{
    [Header("Managers")]
    public GridManager gridManager;
    public DeliveryManager deliveryManager;

    [Header("Interface")]
    public GameObject centerPanel;
    CanvasGroup panelFade;
    CenterArrivalSequence arrival;
    public CenterArrivalSequence Arrival=>arrival;
    void Start()
    {
        if(gridManager==null)gridManager=FindAnyObjectByType<GridManager>();
        if(gridManager!=null){arrival=gridManager.GetComponent<CenterArrivalSequence>()??gridManager.gameObject.AddComponent<CenterArrivalSequence>();arrival.Configure(gridManager,this);}
    }

    void Awake()
    {
        if (centerPanel != null)
        {
            panelFade = centerPanel.GetComponent<CanvasGroup>();
            if (panelFade == null) panelFade = centerPanel.AddComponent<CanvasGroup>();
        }
        ClosePanel();
    }

    void Update()
    {
        if (centerPanel!=null&&centerPanel.activeSelf&&!CanOpenCenter()) ClosePanel();
        if (panelFade != null && centerPanel.activeSelf)
            panelFade.alpha = GamePreferences.ReducedEffects ? 1f :
                Mathf.MoveTowards(panelFade.alpha, 1f, Time.unscaledDeltaTime * 7f);
    }

    public bool CanOpenCenter()
    {
        return gridManager != null && deliveryManager != null
            && deliveryManager.HasPhaseStarted()
            && !deliveryManager.IsPhaseCompleted()
            && !gridManager.IsMoving()
            && gridManager.IsAtDistributionCenter();
    }

    public void OpenPanel()
    {
        if (TrainingSession.Active && !FirstDayTraining.AllowsOpeningCenter) return;
        if (!CanOpenCenter() || centerPanel == null) return;
        if(arrival!=null&&!arrival.IsInside&&arrival.TryEnter())return;
        ShowTabletAfterEntry();
    }
    public void ShowTabletAfterEntry()
    {
        if(centerPanel==null)return;
        if (gridManager != null && gridManager.IsAtDistributionCenter())
            gridManager.vehicleManager?.SetAtDistributionCenter(true);
        if (!centerPanel.activeSelf && panelFade != null)
            panelFade.alpha = GamePreferences.ReducedEffects ? 1f : .55f;
        centerPanel.SetActive(true);
        centerPanel.transform.SetAsLastSibling();
        TrainingSession.Signal("center.opened");
    }

    public void ClosePanel()
    {
        if (centerPanel != null && centerPanel.activeSelf)
        {
            centerPanel.SetActive(false);
            arrival?.Exit();
        }
    }

    public void TakeOrder()
    {
        if (!CanOpenCenter() || centerPanel == null || !centerPanel.activeInHierarchy
            || !deliveryManager.CanTakeOrder()) return;
        deliveryManager.TakeOrder();
        if (deliveryManager.HasActiveDelivery()) ClosePanel();
    }
}
