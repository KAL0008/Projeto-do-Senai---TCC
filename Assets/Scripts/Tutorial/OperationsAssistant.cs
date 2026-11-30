using TMPro;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// All visuals and controls are authored in the scene; this component supplies dialogue.
public sealed class OperationsAssistant : MonoBehaviour
{
    const string Preference = "UrbanLinkFlow.Assistant.AutomaticTips";
    public GridManager grid;
    public GameObject card;
    public TMP_Text dialogue, preferenceLabel;
    public Button helpButton, closeButton, tipsButton;
    [Min(10)] public float idleDelay = 30f;
    float idle, cooldown;
    string previousContext, dismissedContext;
    Vector2 lastPosition;
    bool initialized;
    bool automaticTips = true;
    public bool CanOfferHelp => Available;
    void Start()
    {
        var rootCanvas=helpButton.GetComponentInParent<Canvas>().rootCanvas;
        helpButton.transform.SetParent(rootCanvas.transform,false);
        var buttonRect=(RectTransform)helpButton.transform;
        buttonRect.anchorMin=buttonRect.anchorMax=buttonRect.pivot=Vector2.one;
        buttonRect.sizeDelta=new Vector2(64,64);buttonRect.anchoredPosition=new Vector2(-24,-104);
        automaticTips = PlayerPrefs.GetInt(Preference, 1) != 0;
        helpButton.onClick.AddListener(RequestHelp);
        closeButton.onClick.AddListener(Dismiss);
        tipsButton.onClick.AddListener(ToggleTips);
        card.SetActive(false);
        UpdatePreference();
    }
    void OnDestroy()
    {
        if (helpButton != null) helpButton.onClick.RemoveListener(RequestHelp);
        if (closeButton != null) closeButton.onClick.RemoveListener(Dismiss);
        if (tipsButton != null) tipsButton.onClick.RemoveListener(ToggleTips);
    }
    bool Available => !TrainingSession.Active && grid != null && grid.HasMap && grid.deliveryManager != null
        && grid.deliveryManager.HasPhaseStarted() && !grid.deliveryManager.IsPhaseCompleted()
        && Time.timeScale > 0 && !GameOptions.BlocksInput && !grid.RecoveryActive
        && !Active(grid.deliveryManager.centerPanel) && !Active(grid.deliveryManager.instructionsPanel)
        && !Active(grid.deliveryManager.phaseResultPanel) && !Active(grid.deliveryManager.deliveryResultPanel)
        && (grid.ManualDriver == null || grid.ManualDriver.CanControl);
    static bool Active(GameObject value) => value != null && value.activeInHierarchy;
    void Update()
    {
        bool available = Available;
        helpButton.gameObject.SetActive(available && !card.activeSelf);
        if (!available) { card.SetActive(false); idle = 0; initialized = false; return; }
        string context = Context();
        Vector2 position = grid.RecoveryVehiclePosition;
        bool changed = !initialized || context != previousContext || Vector2.Distance(position, lastPosition) > .01f;
        initialized = true; previousContext = context; lastPosition = position;
        if (changed || grid.IsMoving())
        {
            idle = 0;
            if (card.activeSelf) card.SetActive(false);
        }
        else if (PlanningInput()) idle = 0;
        else idle += Time.deltaTime;
        cooldown = Mathf.Max(0, cooldown - Time.deltaTime);
        if (automaticTips && !card.activeSelf && !grid.IsMoving() && idle >= idleDelay && cooldown <= 0 && context != dismissedContext)
        {
            dialogue.text = Advice(context);
            card.SetActive(true);
            cooldown = 90;
            idle = 0;
        }
    }
    static bool PlanningInput()
    {
#if ENABLE_INPUT_SYSTEM
        var mouse = Mouse.current;
        return mouse != null && (mouse.leftButton.isPressed || mouse.rightButton.isPressed || mouse.scroll.ReadValue().sqrMagnitude > .01f);
#else
        return Input.GetMouseButton(0) || Input.GetMouseButton(1) || Mathf.Abs(Input.mouseScrollDelta.y) > .01f;
#endif
    }
    public void RequestHelp()
    {
        if (!Available) return;
        dialogue.text = Advice(Context());
        card.SetActive(true); idle = 0; cooldown = 90;
    }
    public void Dismiss()
    {
        dismissedContext = Context(); card.SetActive(false); idle = 0; cooldown = 90;
    }
    public void ToggleTips()
    {
        automaticTips = !automaticTips;
        PlayerPrefs.SetInt(Preference, automaticTips ? 1 : 0); PlayerPrefs.Save();
        UpdatePreference();
    }
    void UpdatePreference() { preferenceLabel.text = automaticTips ? "Dicas automáticas: ligadas" : "Dicas automáticas: desligadas"; }
    string Context()
    {
        var practice=grid.GetComponent<ManualDrivingPractice>();
        if(practice!=null&&practice.ProtectionActive)return "practice";
        if (grid.IsVehicleDisabled) return "disabled";
        if (grid.CanHandOverDelivery) return "deliver";
        if (grid.maintenanceManager != null && grid.maintenanceManager.GetCurrentCondition() <= 25) return "wear";
        var vm = grid.vehicleManager;
        if (vm != null && grid.fuelManager != null && grid.fuelManager.ConsumesFuel(vm.currentVehicle)
            && grid.fuelManager.GetPercentage(vm.currentVehicle) <= 20) return "fuel";
        var plan = grid.LogisticsPlan;
        if (plan != null && plan.MovementLocked)
            return grid.PlannedRoute != null && grid.PlannedRoute.Count > 0 ? "confirm" : "plan";
        if (!grid.deliveryManager.HasActiveDelivery()) return grid.IsAtDistributionCenter() ? "cargo" : "return";
        return grid.ManualDriver != null && grid.ManualDriver.ManualEnabled ? "drive" : "route";
    }
    string Advice(string context)
    {
        switch (context)
        {
            case "practice": return grid.GetComponent<ManualDrivingPractice>().Instruction;
            case "disabled": return "O veículo não pode seguir. Abra a assistência, confira o preço do reboque e confirme para pedir ajuda.";
            case "deliver": return "Pare no ponto marcado e pressione Espaço ou clique em Entregar para concluir o pedido.";
            case "wear": return "O desgaste está alto. Selecione a Oficina no mapa. Ao chegar e parar, clique em Manutenção.";
            case "fuel": return "A reserva está baixa. Selecione o Posto no mapa e pare no acesso para abastecer ou recarregar.";
            case "cargo": return "Pressione E para abrir o Centro. Na aba Pedidos, escolha uma carga compatível e clique em Aceitar carga.";
            case "return": return "Siga a linha verde de volta ao Centro para buscar outra carga. Use Ver cidade se precisar localizar o Centro.";
            case "plan": return "Abra Rota. Gere um percurso ou use Desenhar rota. Inclua as entregas e a volta ao Centro.";
            case "confirm": return "Em Rota, compare o tempo previsto com o prazo. Clique em Confirmar plano para liberar a saída.";
            case "drive": return "Siga a linha verde com WASD ou as setas. Solte as teclas no ponto marcado e pressione Espaço para entregar.";
            default: return "Pressione Enter para iniciar ou retomar a rota automática.";
        }
    }
}


