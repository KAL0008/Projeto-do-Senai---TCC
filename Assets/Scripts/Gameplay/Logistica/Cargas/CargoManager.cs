using System.Collections.Generic;
using System.Text;
using UnityEngine;
using TMPro;

public class CargoManager : MonoBehaviour
{
    public VehicleManager vehicleManager;
    public TMP_Text cargoText;
    private readonly List<int> plannedSpaces = new List<int>();
    private readonly Dictionary<GridCell, int> cargo = new Dictionary<GridCell, int>();
    private VehicleManager.VehicleType lastVehicle;
    public int PickupSpaces {get;private set;}
    public bool TryReservePickup()
    {
        if(vehicleManager==null||PickupSpaces>0||UsedSpaces>=GetCapacity(vehicleManager.currentVehicle))return false;
        PickupSpaces=1;RefreshInterface();return true;
    }
    public void ReleasePickup(){PickupSpaces=0;RefreshInterface();}

    void Awake()
    {
        if (vehicleManager == null) vehicleManager = FindAnyObjectByType<VehicleManager>();
    }

    void Update()
    {
        if (vehicleManager != null && lastVehicle != vehicleManager.currentVehicle)
            RefreshInterface();
    }

    void Start() { RefreshInterface(); }

    public static int GetCapacity(VehicleManager.VehicleType vehicle)
    {
        return vehicle == VehicleManager.VehicleType.Bicycle ? 2 : 5;
    }

    public int UsedSpaces
    {
        get
        {
            int total = PickupSpaces;
            foreach (int spaces in cargo.Values) total += spaces;
            return total;
        }
    }

    public bool CanUseVehicle(VehicleManager.VehicleType vehicle)
    {
        if (UsedSpaces > GetCapacity(vehicle)) return false;
        if (vehicle == VehicleManager.VehicleType.Bicycle)
            foreach (int spaces in cargo.Values)
                if (spaces == 3) return false;
        return true;
    }

    public int PlanOrders(int requestedOrders, int phase, VehicleManager.VehicleType vehicle)
    {
        plannedSpaces.Clear();
        if (vehicleManager == null || cargo.Count > 0) return 0;
        int remaining = GetCapacity(vehicle);
        float bulkyChance = Mathf.Clamp(phase, 1, 5) * 0.1f;
        for (int i = 0; i < Mathf.Clamp(requestedOrders, 0, 5) && remaining > 0; i++)
        {
            bool bulky = vehicle != VehicleManager.VehicleType.Bicycle
                && remaining >= 3 && Random.value < bulkyChance;
            int spaces = bulky ? 3 : 1;
            plannedSpaces.Add(spaces);
            remaining -= spaces;
        }
        return plannedSpaces.Count;
    }

    public int[] GetPlannedOrdersSnapshot()
    {
        return plannedSpaces.ToArray();
    }

    public bool SetPlannedOrders(int[] spaces)
    {
        plannedSpaces.Clear();
        if (spaces == null || spaces.Length == 0 || spaces.Length > 5)
            return false;

        foreach (int itemSpaces in spaces)
        {
            if (itemSpaces != 1 && itemSpaces != 3)
            {
                plannedSpaces.Clear();
                return false;
            }
            plannedSpaces.Add(itemSpaces);
        }
        return true;
    }

    public void ClearPlannedOrders()
    {
        plannedSpaces.Clear();
    }

    public int PlannedOrderCount => plannedSpaces.Count;
    public int PlannedSmallCount => plannedSpaces.FindAll(spaces => spaces == 1).Count;
    public int PlannedBulkyCount => plannedSpaces.FindAll(spaces => spaces == 3).Count;
    public int PlannedSpaceCount
    {
        get
        {
            int total = 0;
            foreach (int spaces in plannedSpaces) total += spaces;
            return total;
        }
    }

    public bool CanCarryPlannedOrders(VehicleManager.VehicleType vehicle)
    {
        return plannedSpaces.Count > 0 && PlannedSpaceCount <= GetCapacity(vehicle)
            && (vehicle != VehicleManager.VehicleType.Bicycle || PlannedBulkyCount == 0);
    }

    public void AssignDestinations(List<GridCell> destinations)
    {
        cargo.Clear();
        for (int i = 0; i < destinations.Count && i < plannedSpaces.Count; i++)
            cargo.Add(destinations[i], plannedSpaces[i]);
        plannedSpaces.Clear();
        RefreshInterface();
    }

    public void Deliver(GridCell destination)
    {
        if (destination != null) cargo.Remove(destination);
        RefreshInterface();
    }

    public int GetSpaces(GridCell destination)
        => destination != null && cargo.TryGetValue(destination, out int spaces) ? spaces : 0;

    public void ClearCargo()
    {
        PickupSpaces=0;
        cargo.Clear();
        plannedSpaces.Clear();
        RefreshInterface();
    }

    public string GetSummary()
    {
        int small = 0;
        int bulky = 0;
        foreach (int spaces in cargo.Values)
        {
            if (spaces == 3) bulky++;
            else small++;
        }
        int capacity = vehicleManager != null ? GetCapacity(vehicleManager.currentVehicle) : 0;
        var text = new StringBuilder("Carga: ");
        text.Append(UsedSpaces).Append('/').Append(capacity).Append(" espaços");
        if(PickupSpaces>0)text.Append("\nColeta extra: 1 espaço reservado até o Centro");
        if (cargo.Count > 0)
            text.Append("\nPequenos: ").Append(small).Append(" | Volumosos: ").Append(bulky);
        return text.ToString();
    }

    void RefreshInterface()
    {
        if (vehicleManager != null) lastVehicle = vehicleManager.currentVehicle;
        if (cargoText != null) cargoText.text = GetSummary();
    }
}
