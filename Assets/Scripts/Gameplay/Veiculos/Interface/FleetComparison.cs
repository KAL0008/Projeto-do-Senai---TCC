using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Consulta da frota; usa os valores reais e não efetua compras ou trocas.
public sealed class FleetComparison : MonoBehaviour
{
    static FleetComparison opened;
    static int closedFrame = -1;
    public static bool BlocksInput => opened != null || closedFrame == Time.frameCount;
    VehicleManager vehicles;
    GameObject window, previousSelection, openButtonRoot;
    Button openButton;
    float previousTimeScale;
    struct CanvasState { public CanvasGroup group; public bool created, interactable, raycasts; }
    readonly List<CanvasState> suspended = new List<CanvasState>();
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { opened = null; closedFrame = -1; }
    void Start()
    {
        vehicles = GetComponent<VehicleManager>();
        if (vehicles.vehicleDetailsPanel != null)
        {
            var view = EditablePanelView.Show("BotaoCompararVeiculos");
            openButtonRoot = view.gameObject;
            openButton = view.Bind("open", Open);
            var icon = openButton.GetComponentInChildren<CenterIcon>(true);
            if (icon != null)
            {
                icon.illustration = null;
                icon.kind = CenterIcon.Kind.Truck;
            }
        }
    }
    public string Describe(VehicleManager.VehicleType type)
    {
        bool bike = type == VehicleManager.VehicleType.Bicycle, electric = type == VehicleManager.VehicleType.ElectricVan;
        float speed = bike ? vehicles.bicycleSpeed : electric ? vehicles.electricVanSpeed : vehicles.vanSpeed;
        float cost = bike ? vehicles.bicycleCost : electric ? vehicles.electricVanCost : vehicles.vanCost;
        float co2 = bike ? vehicles.bicycleCO2 : electric ? vehicles.electricVanCO2 : vehicles.vanCO2;
        var grid = FindAnyObjectByType<GridManager>();
        var maintenance = vehicles.maintenanceManager;
        int wear = bike ? maintenance.bicycleWearPerCell : electric ? maintenance.electricVanWearPerCell : maintenance.vanWearPerCell;
        string energy = bike ? "Sem combustível/bateria" : electric ? "Energia: bateria" : "Energia: combustível";
        string autonomy = bike ? "" : "\nEnergia 100%: ~" + Mathf.FloorToInt(100f / vehicles.fuelManager.GetConsumption(type)) + " trechos";
        return "Carga: " + CargoManager.GetCapacity(type) + " espaços\n" + (bike ? "Somente pedidos pequenos" : "Aceita pedidos volumosos")
            + "\n\nVelocidade: " + (speed / Mathf.Max(.01f, grid.cellSize)).ToString("0.0") + " trechos/s"
            + "\nPercurso: R$ " + cost.ToString("0.00") + "/trecho"
            + "\nCO₂ no modelo: " + co2.ToString("0.#") + " g/trecho"
            + "\nDesgaste: +" + wear + "%/trecho"
            + "\n" + energy + autonomy
            + "\n\n" + (bike ? "Incluída na frota" : "Compra: R$ " + vehicles.GetPurchasePrice(type).ToString("0.00"));
    }
    public void Open()
    {
        if (window != null || GameOptions.BlocksInput || openButton == null || !openButton.gameObject.activeInHierarchy) return;
        var view = EditablePanelView.Show("ComparacaoVeiculos");
        previousTimeScale = Time.timeScale;
        previousSelection = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
        opened = this;
        window = view.gameObject;
        window.transform.SetAsLastSibling();
        var canvas = window.GetComponent<Canvas>();
        foreach (var other in FindObjectsByType<Canvas>(FindObjectsInactive.Include))
        {
            if (!other.isRootCanvas || other == canvas) continue;
            if (other.isActiveAndEnabled && canvas != null && other.sortingOrder >= canvas.sortingOrder)
                canvas.sortingOrder = Mathf.Min(short.MaxValue,other.sortingOrder+1);
            var group = other.GetComponent<CanvasGroup>(); bool created = group == null;
            if (created) group = other.gameObject.AddComponent<CanvasGroup>();
            suspended.Add(new CanvasState { group = group, created = created, interactable = group.interactable, raycasts = group.blocksRaycasts });
            group.interactable = group.blocksRaycasts = false;
        }
        Time.timeScale = 0;
        for (int i = 0; i < 3; i++)
        {
            var type = (VehicleManager.VehicleType)i;
            view.Get<TMP_Text>("name" + i).text = vehicles.GetVehicleName(type);
            var art = view.Get<VehicleArtwork>("art" + i);
            art.SetVehicle(type); art.SetShowroomView(true);
            view.Get<TMP_Text>("description" + i).text = Describe(type);
            view.Get<TMP_Text>("status" + i).text = vehicles.currentVehicle == type ? "EM USO"
                : vehicles.IsVehicleUnlocked(type) ? "DISPONÍVEL" : "AINDA NÃO ADQUIRIDO";
        }
        var close = view.Bind("close", Close);
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(close.gameObject);
    }
    public void Close()
    {
        Restore(); if (window != null) window.SetActive(false); window = null;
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
    void OnDestroy() { Restore(); if (window != null) window.SetActive(false); if (openButtonRoot != null) openButtonRoot.SetActive(false); }
}
