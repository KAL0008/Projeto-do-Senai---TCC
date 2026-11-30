using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent, RequireComponent(typeof(Button))]
public sealed class ButtonSound : MonoBehaviour
{
    Button button;
    void Awake() { button = GetComponent<Button>(); button.onClick.AddListener(Clicked); }
    void Clicked() { if (button != null && button.IsInteractable()) GameAudio.Play(GameSound.Click); }
    void OnDestroy() { if (button != null) button.onClick.RemoveListener(Clicked); }
}
