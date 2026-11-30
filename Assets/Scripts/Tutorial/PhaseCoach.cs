using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Uma explicação por novidade, no contexto em que ela pode orientar uma decisão.
public sealed class PhaseCoach : MonoBehaviour
{
    const string Prefix = "UrbanLinkFlow.ContextLesson.v1.";
    static PhaseCoach opened;
    static int closedFrame = -1;
    public static bool BlocksInput => opened != null || closedFrame == Time.frameCount;
    public string CurrentLesson { get; private set; }
    DeliveryManager delivery;
    GridManager grid;
    TabletTabsController tabs;
    GameObject window, previousSelection;
    float previousTimeScale, nextAllowed;
    readonly List<CanvasState> suspended = new List<CanvasState>();
    struct CanvasState { public CanvasGroup group; public bool created, interactable, raycasts; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { opened = null; closedFrame = -1; }
    void Start() { delivery = GetComponent<DeliveryManager>(); grid = delivery.gridManager; tabs = FindAnyObjectByType<TabletTabsController>(FindObjectsInactive.Include); }
    public static bool HasRead(string key) => PlayerPrefs.GetInt(Prefix + key, 0) == 1;
    void Update()
    {
        if (TrainingSession.Active || window != null || delivery == null || grid == null
            || GameOptions.BlocksInput || Time.unscaledTime < nextAllowed || Time.timeScale <= 0
            || !delivery.HasPhaseStarted() || delivery.IsPhaseCompleted() || grid.IsMoving()
            || grid.RecoveryActive || Active(delivery.instructionsPanel)) return;

        bool center = Active(delivery.centerPanel);
        var vehicle = grid.vehicleManager;
        bool preview = center && tabs != null && tabs.GetCurrentTab() == 1
            && vehicle.TryGetPreviewVehicle(out var type) && type != VehicleManager.VehicleType.Bicycle;
        string key = null, title = null, body = null;
        if (center && tabs != null && tabs.GetCurrentTab() == 2 && delivery.SelectedOfferIndex >= 0
            && delivery.cargoManager.PlannedOrderCount > 1 && !HasRead("grouped"))
        {
            key = "grouped"; title = "Uma carga, vários destinos";
            body = "Os pedidos compartilham o espaço do veículo. Confira se a carga cabe antes de aceitar.\n\n"
                + "Você escolhe a ordem dos destinos. O prazo começa na primeira saída e continua nas paradas; ele não reinicia a cada pedido.";
        }
        else if (preview && !HasRead("energy"))
        {
            key = "energy"; title = "Planeje também a energia";
            body = "A van usa combustível; a van elétrica usa carga de bateria. A bicicleta dispensa os dois.\n\n"
                + "Confira a autonomia para entregar e alcançar um serviço. Reabasteça ou recarregue no Centro ou no Posto; o serviço tem custo.";
        }
        else if (!center && grid.SelectedDestination != null && delivery.FaseAtual >= 2 && !HasRead("traffic"))
        {
            key = "traffic"; title = "O caminho mais curto pode demorar mais";
            body = "Compare Menor distância e Evitar trânsito na prévia. Os carros em circulação podem deixar trechos lentos.\n\n"
                + "Escolha pelo tempo e custo previstos. A prévia mostra a diferença estimada; as opções podem dar o mesmo caminho. Na meta desta fase, contam trechos com trânsito moderado a crítico (2–4), incluindo os retornos.";
        }
        else if (!center && grid.SelectedDestination != null && grid.blockedAmount > 0 && !HasRead("blocks"))
        {
            key = "blocks"; title = "Há ruas bloqueadas nesta fase";
            body = "As barreiras fecham trechos do mapa. O planejamento já procura um caminho pelas ruas acessíveis.\n\n"
                + "O desvio pode aumentar distância, custo e desgaste. Confira a prévia antes de confirmar a saída.";
        }
        else if (!center && vehicle.currentVehicle == VehicleManager.VehicleType.ElectricVan
            && delivery.FaseAtual >= 4 && !HasRead("emissions"))
        {
            key = "emissions"; title = "Sustentabilidade é uma decisão de operação";
            body = "Neste modelo, a elétrica emite menos CO₂ por trecho que a van a combustível. Ainda há custo, energia e manutenção.\n\n"
                + "A média usa todo o CO₂ da fase dividido pelas entregas. Retornos e serviços contam; um desvio mais rápido pode emitir mais. Compare a prévia. Os valores são didáticos.";
        }
        else if (!center && grid.maintenanceManager.GetCurrentCondition() <= 70 && !HasRead("maintenance"))
        {
            key = "maintenance"; title = "Planeje a manutenção";
            body = "O desgaste vai de 0% (novo) a 100% (parado). Ele aumenta a cada trecho, inclusive na volta sem carga. A Oficina reduz o desgaste mediante pagamento.\n\n"
                + "Evite esperar o veículo parar. Uma rota recusada por falta de reserva oferece assistência; confira o orçamento antes de confirmar.";
        }
        if (key != null) Show(key, title, body);
    }
    static bool Active(GameObject value) => value != null && value.activeInHierarchy;
    void Show(string key, string title, string body)
    {
        CurrentLesson = key; opened = this;
        previousTimeScale = Time.timeScale;
        previousSelection = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
        var view = EditablePanelView.Show("DicaContextual");
        window = view.gameObject;
        var canvas = window.GetComponent<Canvas>();
        foreach (var other in FindObjectsByType<Canvas>(FindObjectsInactive.Include))
        {
            if (!other.isRootCanvas || other == canvas) continue;
            var group = other.GetComponent<CanvasGroup>(); bool created = group == null;
            if (created) group = other.gameObject.AddComponent<CanvasGroup>();
            suspended.Add(new CanvasState { group = group, created = created, interactable = group.interactable, raycasts = group.blocksRaycasts });
            group.interactable = group.blocksRaycasts = false;
        }
        Time.timeScale = 0;
        view.Get<TMP_Text>("title").text = title;
        view.Get<TMP_Text>("body").text = body;
        var button = view.Bind("close", Acknowledge);
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(button.gameObject);
    }
    public void Acknowledge()
    {
        if (window == null) return;
        PlayerPrefs.SetInt(Prefix + CurrentLesson, 1); PlayerPrefs.Save();
        Restore(); window.SetActive(false); window = null; CurrentLesson = null;
        nextAllowed = Time.unscaledTime + 8f;
    }
    void Restore()
    {
        if (opened != this) return;
        foreach (var saved in suspended)
        {
            if (saved.group == null) continue;
            saved.group.interactable = saved.interactable; saved.group.blocksRaycasts = saved.raycasts;
            if (saved.created) Destroy(saved.group);
        }
        suspended.Clear(); Time.timeScale = previousTimeScale; opened = null; closedFrame = Time.frameCount;
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(previousSelection != null && previousSelection.activeInHierarchy ? previousSelection : null);
    }
    void OnDestroy() { Restore(); if (window != null) window.SetActive(false); }
}
