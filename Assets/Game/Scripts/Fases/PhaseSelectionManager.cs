using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class PhaseSelectionManager : MonoBehaviour
{
    [Header("Botoes em ordem: fase 1 ate fase 5")]
    public Button[] phaseButtons = new Button[PhaseProgress.TotalPhases];

    private bool loading;

    void OnEnable()
    {
        loading = false;
        RefreshButtons();
    }

    public void RefreshButtons()
    {
        if (phaseButtons == null) return;
        for (int i = 0; i < phaseButtons.Length; i++)
        {
            Button button = phaseButtons[i];
            if (button == null) continue;
            int phase = i + 1;
            bool unlocked = PhaseProgress.IsUnlocked(phase);
            button.interactable = unlocked && !loading;
            TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
            if (label != null)
            {
                label.text = "FASE " + phase;
                if (!unlocked) label.text += "\n<size=50%>BLOQUEADA</size>";
                else if (phase <= PhaseProgress.HighestCompletedPhase)
                    label.text += "\n<size=50%>CONCLUÍDA</size>";
            }
        }
    }

    // Configurar uma chamada no On Click de cada botao, com o numero 1 a 5.
    public void SelectPhase(int phase)
    {
        if (loading || !PhaseProgress.IsUnlocked(phase)) return;
        if (!Application.CanStreamedLevelBeLoaded("Game"))
        {
            Debug.LogError("Adicione a cena Game a lista de cenas da build.");
            return;
        }
        if (!PhaseProgress.SelectPhase(phase)) return;
        loading = true;
        RefreshButtons();
        Time.timeScale = 1f;
        SceneManager.LoadScene("Game");
    }
}