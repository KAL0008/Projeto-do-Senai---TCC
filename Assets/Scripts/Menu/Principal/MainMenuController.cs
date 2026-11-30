using TMPro;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class MainMenuController : MonoBehaviour
{
    [Header("Menu ilustrado")]
    public CanvasGroup menuGroup;
    public GameObject dialogPanel;
    public TMP_Text dialogTitle, dialogBody, continueHint, versionText;
    public Button playButton, continueButton, dialogBackButton;
    GameObject previousSelection;

    public bool HasContinue => TrainingSession.Seen || PhaseProgress.HighestCompletedPhase > 0;

    void Start()
    {
        if (dialogPanel != null) dialogPanel.SetActive(false);
        foreach (var button in GetComponentsInChildren<Button>(true)) UIFocusRing.Attach(button);
        RefreshProgress();
        if (EventSystem.current != null && playButton != null)
            EventSystem.current.SetSelectedGameObject(playButton.gameObject);
    }
    void RefreshProgress()
    {
        if (continueButton != null) continueButton.interactable = HasContinue;
        if (continueHint != null) continueHint.text = HasContinue
            ? "Fase " + PhaseProgress.LastPlayedPhase + " · reinicia a tentativa"
            : "Disponível após o treinamento";
        if (versionText != null) versionText.text = "PROTÓTIPO EM DESENVOLVIMENTO   /   " + Application.version;
        if (menuGroup != null)
        {
            var buttons = menuGroup.GetComponentsInChildren<Button>().Where(b => b.interactable).ToArray();
            for (int i = 0; i < buttons.Length; i++)
            {
                var nav = buttons[i].navigation;
                nav.mode = Navigation.Mode.Explicit;
                nav.selectOnUp = buttons[(i + buttons.Length - 1) % buttons.Length];
                nav.selectOnDown = buttons[(i + 1) % buttons.Length];
                buttons[i].navigation = nav;
            }
        }
    }
    void Update()
    {
        if (dialogPanel == null || !dialogPanel.activeSelf || GameOptions.BlocksInput) return;
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) OnBackButton();
#else
        if (Input.GetKeyDown(KeyCode.Escape)) OnBackButton();
#endif
    }
    bool CanAct => !UrbanLinkIntro.IsPlaying && !SceneLoading.IsBusy && !GameOptions.BlocksInput && (dialogPanel == null || !dialogPanel.activeSelf);
    public void OnPlayButton()
    {
        if (!CanAct) return;
        if (!TrainingSession.Seen) TrainingSession.Replay(); else SceneLoading.Load("SelecionarFases");
    }
    public void OnContinueButton()
    {
        if (!CanAct || !HasContinue) return;
        if (PhaseProgress.SelectPhase(PhaseProgress.LastPlayedPhase)) SceneLoading.Load("Game");
    }
    public void OnTrainingButton() { if (CanAct) TrainingSession.Replay(); }
    public void OnSettingsButton() { if (CanAct) GameOptions.Open(); }
    public void OnCreditsButton()
    {
        if (!CanAct) return;
        ShowDialog("QUEM CONECTOU ESTA CIDADE",
            "<b>UrbanLink Flow</b>\nUm jogo de gestão de logística urbana.\n\n"
            + "<b>Equipe de Desenvolvimento do Projeto</b>\nYasmim Araujo Da Silva Azevedo (LÍDER)\r\nTarsila Alcoforado Leobons\r\nKauã Agostinho Lacerda\r\nFelipe Williams Soares Da Silveira\r\nGabriela Souza Domingos Marcolino\n\n"
            + "<b>Trilha sonora · CC BY 4.0</b>\nLobby Time — Kevin MacLeod\nBacked Vibes (clean) — Kevin MacLeod\nincompetech.com · creativecommons.org/licenses/by/4.0/\n\n"
            + "Desenvolvido na Unity.");
    }
    public void ShowWebExitHelp()
    {
        if (!CanAct) return;
        GamePreferences.Save();
        ShowDialog("ATÉ A PRÓXIMA ROTA!", "Para sair da versão Web, feche a aba do navegador.\n\n"
            + "Fases concluídas, recordes e configurações ficam salvos neste navegador.\n"
            + "A tentativa em andamento recomeça do início da fase.");
    }
    void ShowDialog(string title, string body)
    {
        if (dialogPanel == null) return;
        previousSelection = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
        dialogTitle.text = title; dialogBody.text = body;
        if (menuGroup != null) menuGroup.interactable = menuGroup.blocksRaycasts = false;
        dialogPanel.SetActive(true);
        if (EventSystem.current != null && dialogBackButton != null)
            EventSystem.current.SetSelectedGameObject(dialogBackButton.gameObject);
    }
    public void OnBackButton()
    {
        if (dialogPanel != null) dialogPanel.SetActive(false);
        if (menuGroup != null) menuGroup.interactable = menuGroup.blocksRaycasts = !SceneLoading.IsBusy;
        if (EventSystem.current != null && previousSelection != null)
            EventSystem.current.SetSelectedGameObject(previousSelection);
        RefreshProgress();
    }
    public void OnExitButton()
    {
        if (!CanAct) return;
#if UNITY_WEBGL && !UNITY_EDITOR
        ShowWebExitHelp();
#elif UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        GamePreferences.Save();
        Application.Quit();
#endif
    }
}
