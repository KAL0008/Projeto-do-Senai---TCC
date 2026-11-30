using UnityEngine;
// Compatibility shim: opening the Center is immediate; no garage-door or vehicle-transfer animation runs.
[DisallowMultipleComponent]
public sealed class CenterArrivalSequence : MonoBehaviour
{
    public bool IsBusy=>false;
    public bool OwnsParking=>false;
    public bool IsInside=>false;
    public float DoorOpen=>0f;
    public void Configure(GridManager owner,CenterPanelManager manager) { }
    public bool TryEnter()=>false;
    public void Exit() { }
}
