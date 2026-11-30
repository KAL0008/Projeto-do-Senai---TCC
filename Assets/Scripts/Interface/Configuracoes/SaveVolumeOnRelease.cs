using UnityEngine;
using UnityEngine.EventSystems;

public sealed class SaveVolumeOnRelease : MonoBehaviour, IPointerUpHandler, IDeselectHandler
{
    public void OnPointerUp(PointerEventData data) { GamePreferences.Save(); GameAudio.Play(GameSound.Select); }
    public void OnDeselect(BaseEventData data) { GamePreferences.Save(); }
    void OnDisable() { GamePreferences.Save(); }
}
