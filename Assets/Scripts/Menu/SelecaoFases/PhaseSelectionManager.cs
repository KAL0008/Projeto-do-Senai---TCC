using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class PhaseSelectionManager : MonoBehaviour
{
    [Header("Botoes em ordem: fase 1 ate fase 5")]
    public Button[] phaseButtons = new Button[PhaseProgress.TotalPhases];

    public Button freePlayButton;
    public PhaseSelectionPresentation presentation;
    private bool loading;
    void Start()
    {
        if (presentation != null) return;
        if (phaseButtons == null || phaseButtons.Length == 0 || phaseButtons[0] == null) return;
        var canvas = phaseButtons[0].GetComponentInParent<Canvas>();
        if (canvas != null)
            GameOptions.MakeButton(canvas.transform, "Repetir treinamento", .72f, .05f, .93f, .11f, TrainingSession.Replay);
    }

    void OnEnable()
    {
        loading = false;
        if(freePlayButton!=null){freePlayButton.onClick.RemoveListener(SelectFreePlay);freePlayButton.onClick.AddListener(SelectFreePlay);}
        RefreshButtons();
    }
    public void SelectFreePlay()
    {
        if(loading||SceneLoading.IsBusy||!PhaseProgress.FreePlayUnlocked)return;
        if(!Application.CanStreamedLevelBeLoaded("Game")||!PhaseProgress.SelectFreePlay())return;
        loading = SceneLoading.Load("Game");
        RefreshButtons();
    }

    public void RefreshButtons()
    {
        if (presentation != null) presentation.SetLoading(loading);
        if(freePlayButton!=null)
        {
            freePlayButton.interactable=PhaseProgress.FreePlayUnlocked&&!loading;
            var text=freePlayButton.GetComponentInChildren<TMP_Text>(true);
            if(text!=null && presentation==null)text.text=PhaseProgress.FreePlayUnlocked?"Modo livre • Jogar":"Modo livre • Conclua a fase 5";
        }
        if (phaseButtons == null) return;
        for (int i = 0; i < phaseButtons.Length; i++)
        {
            Button button = phaseButtons[i];
            if (button == null) continue;
            int phase = i + 1;
            bool unlocked = PhaseProgress.IsUnlocked(phase);
            button.interactable = unlocked && !loading;
            TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
            if (label != null && presentation == null)
            {
                label.text = "<color=#B2D925><size=65%>FASE " + phase + "</size></color>\n" + PhaseLearningManager.GetPhaseTitle(phase);
                if (!unlocked) label.text += "\n<size=50%>BLOQUEADA</size>";
                else if (phase <= PhaseProgress.HighestCompletedPhase)
                    label.text += "\n<size=50%>CONCLUÍDA · RECORDE " + PhaseAttemptRecord.BestStars(phase) + "/5</size>";
                if (unlocked && phase == PhaseProgress.LastPlayedPhase)
                    label.text += "\n<size=45%><color=#B2D925>ÚLTIMA JOGADA</color></size>";
            }
        }
        if (presentation != null) presentation.Refresh();
    }

    // Configurar uma chamada no On Click de cada botao, com o numero 1 a 5.
    public void SelectPhase(int phase)
    {
        if (loading || SceneLoading.IsBusy || !PhaseProgress.IsUnlocked(phase)) return;
        if (!Application.CanStreamedLevelBeLoaded("Game"))
        {
            Debug.LogError("Adicione a cena Game a lista de cenas da build.");
            return;
        }
        if (!PhaseProgress.SelectPhase(phase)) return;
        loading = SceneLoading.Load("Game");
        RefreshButtons();
    }
}
