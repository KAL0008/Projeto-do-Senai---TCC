using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Controla a navegação entre as quatro abas do tablet.
/// Coloque este componente no objeto raiz do painel do Centro de Distribuição.
/// </summary>
public class TabletTabsController : MonoBehaviour
{
    private const int ProfileTab = 0;
    private const int VehiclesTab = 1;
    private const int OrdersTab = 2;
    private const int DeliveriesTab = 3;

    [Header("Páginas na ordem: Perfil, Veículos, Pedidos, Entregas")]
    [SerializeField] private GameObject[] pages = new GameObject[4];

    [Header("Botões na mesma ordem das páginas")]
    [SerializeField] private Button[] tabButtons = new Button[4];

    [Header("Elementos visuais opcionais")]
    [SerializeField] private GameObject[] selectedIndicators = new GameObject[4];
    [SerializeField] private TMP_Text[] tabLabels = new TMP_Text[4];

    [Header("Cores da navegação")]
    [SerializeField] private Color activeButtonColor = UrbanLinkPalette.Lime;
    [SerializeField] private Color inactiveButtonColor = UrbanLinkPalette.Purple;
    [SerializeField] private Color selectedTabLabelColor = UrbanLinkPalette.Purple;
    [SerializeField] private Color unselectedTabLabelColor = UrbanLinkPalette.WithAlpha(UrbanLinkPalette.SoftWhite, 190 / 255f);

    private int currentTab = -1;
    private bool isConfigured;

    private void Awake()
    {
        if (!ValidateConfiguration())
        {
            enabled = false;
            return;
        }

        tabButtons[0].onClick.AddListener(SelectProfile);
        tabButtons[1].onClick.AddListener(SelectVehicles);
        tabButtons[2].onClick.AddListener(SelectOrders);
        tabButtons[3].onClick.AddListener(SelectDeliveries);

        isConfigured = true;
    }

    private void OnEnable()
    {
        ConfigureNavigationBackground();
        if (isConfigured)
        {
            var center = FindAnyObjectByType<CenterPanelManager>();
            bool needsCargo = center != null && center.deliveryManager != null
                && !center.deliveryManager.HasActiveDelivery()
                && (center.gridManager == null || center.gridManager.LogisticsPlan == null || !center.gridManager.LogisticsPlan.OperationActive);
            SelectTab(!TrainingSession.Active && needsCargo ? OrdersTab : ProfileTab);
        }
    }

    private void ConfigureNavigationBackground()
    {
        if (tabButtons == null || tabButtons.Length == 0 || tabButtons[0] == null)
            return;
        Transform navigation = tabButtons[0].transform.parent;
        if (navigation == null) return;
        foreach (Button button in tabButtons)
            if (button == null || button.transform.parent != navigation) return;

        // O fundo transparente da barra ocupa o tablet inteiro.
        // Só os botões devem receber cliques; o fundo não pode encobrir os pedidos.
        Image background = navigation.GetComponent<Image>();
        if (background != null) background.raycastTarget = false;
    }

    private void OnDestroy()
    {
        if (!isConfigured)
        {
            return;
        }

        tabButtons[0].onClick.RemoveListener(SelectProfile);
        tabButtons[1].onClick.RemoveListener(SelectVehicles);
        tabButtons[2].onClick.RemoveListener(SelectOrders);
        tabButtons[3].onClick.RemoveListener(SelectDeliveries);
    }

    public void SelectProfile()
    {
        SelectTab(ProfileTab);
        if (isActiveAndEnabled && currentTab == ProfileTab) TrainingSession.Signal("profile.viewed");
    }

    public void SelectVehicles()
    {
        SelectTab(VehiclesTab);
    }

    public void SelectOrders()
    {
        SelectTab(OrdersTab);
    }

    public void SelectDeliveries()
    {
        SelectTab(DeliveriesTab);
    }

    public void SelectTab(int tabIndex)
    {
        if (!isConfigured || tabIndex < 0 || tabIndex >= pages.Length)
        {
            return;
        }

        currentTab = tabIndex;

        for (int i = 0; i < pages.Length; i++)
        {
            Graphic buttonBackground = tabButtons[i].targetGraphic;
            if (buttonBackground != null)
            {
                buttonBackground.color = i == currentTab
                    ? activeButtonColor
                    : inactiveButtonColor;
            }

            if (pages[i] != null && pages[i].activeSelf != (i == currentTab))
            {
                pages[i].SetActive(i == currentTab);
            }

            if (selectedIndicators != null && i < selectedIndicators.Length
                && selectedIndicators[i] != null)
            {
                selectedIndicators[i].SetActive(i == currentTab);
            }

            if (tabLabels != null && i < tabLabels.Length && tabLabels[i] != null)
            {
                tabLabels[i].color = i == currentTab
                    ? selectedTabLabelColor
                    : unselectedTabLabelColor;
                var style = tabButtons[i].GetComponent<UrbanButtonStyle>();
                if (style != null) style.SetLabelColor(tabLabels[i].color);
            }
        }
        if (!TrainingSession.Active)
        {
            foreach (var button in GetComponentsInChildren<Button>(true))
            {
                var label = button.GetComponentInChildren<TMP_Text>(true);
                if (label == null || label.text.Trim() != "Voltar ao mapa") continue;
                if (button.targetGraphic != null) button.targetGraphic.color = UrbanLinkPalette.Purple;
                label.color = UrbanLinkPalette.SoftWhite;
                button.GetComponent<UrbanButtonStyle>()?.SetLabelColor(label.color);
                foreach (var icon in button.GetComponentsInChildren<UnityEngine.UI.Image>(true))
                    if (icon != button.targetGraphic && icon.sprite != null) icon.color = UrbanLinkPalette.SoftWhite;
            }
        }
    }

    public int GetCurrentTab()
    {
        return currentTab;
    }

    public Button GetTabButton(int index) => index >= 0 && index < tabButtons.Length ? tabButtons[index] : null;
    public GameObject GetPage(int index) => index >= 0 && index < pages.Length ? pages[index] : null;

    private bool ValidateConfiguration()
    {
        if (pages == null || pages.Length != 4
            || tabButtons == null || tabButtons.Length != 4)
        {
            Debug.LogError(
                "TabletTabsController precisa de exatamente quatro páginas e quatro botões, na ordem Perfil, Veículos, Pedidos e Entregas.",
                this);
            return false;
        }

        for (int i = 0; i < 4; i++)
        {
            if (pages[i] == null || tabButtons[i] == null)
            {
                Debug.LogError(
                    "Preencha todas as páginas e todos os botões do TabletTabsController. Índice vazio: " + i,
                    this);
                return false;
            }
        }

        return true;
    }
}
