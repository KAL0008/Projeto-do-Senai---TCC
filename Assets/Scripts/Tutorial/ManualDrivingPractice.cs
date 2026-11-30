using UnityEngine;

// Non-blocking practice layered over the first manual delivery. It uses the
// existing assistant and receipt UI; no duplicate panels or campaign saves.
[DisallowMultipleComponent]
public sealed class ManualDrivingPractice : MonoBehaviour
{
    const string CompletedKey="UrbanLink.ManualPractice.Completed.v1";
    GridManager grid;
    int initialDeliveries,stage=-1;
    bool started,delivered,moved,finished,lastPlanning;
    public bool ProtectionActive => started&&!finished&&grid!=null&&grid.ManualDriver!=null&&grid.ManualDriver.ManualEnabled;
    public string Instruction {get;private set;}="";
    public int Stage=>stage;
    public static bool Completed => TrainingSession.Seen || PlayerPrefs.GetInt(CompletedKey, 0) == 1;
    void Awake(){grid=GetComponent<GridManager>();}
    void Update()
    {
        if(grid==null||!grid.HasMap||TrainingSession.Active||grid.FaseAtual!=1||Completed||finished)return;
        var dm=grid.deliveryManager;
        if(dm==null||!dm.HasPhaseStarted()||dm.IsPhaseCompleted()||grid.ManualDriver==null||!grid.ManualDriver.ManualEnabled)return;
        if(!started){started=true;initialDeliveries=dm.GetCompletedDeliveries();}
        if(!grid.ManualDriver.CanControl||Time.timeScale<=0)return;
        moved|=grid.IsMoving();delivered|=dm.GetCompletedDeliveries()>initialDeliveries;
        int next=!dm.HasActiveDelivery()&&!delivered?0:delivered?5:grid.CanHandOverDelivery?4:grid.IsAtDeliveryStreet?3:moved?2:1;
        if(delivered&&grid.IsAtDistributionCenter())next=6;
        bool planning=grid.LogisticsPlan!=null&&grid.LogisticsPlan.MovementLocked;
        if(next==stage&&planning==lastPlanning)return;
        lastPlanning=planning;
        stage=next;
        if(planning){Instruction="Abra Rota, desenhe ou gere o percurso e clique em Confirmar plano para poder sair.";dm.ShowOperationNotice(Instruction);return;}
        switch(stage)
        {
            case 0:Instruction="Pressione E para abrir o Centro. Na aba Pedidos, escolha uma carga e clique em Aceitar carga. O treino não aplica multas nem dano por colisão.";break;
            case 1:Instruction="Dirija com WASD ou setas e solte para parar. O indicador mostra a direção e a distância do pedido.";break;
            case 2:Instruction="Siga até o pedido. Respeite o sinal e circule pela direita. Se precisar explorar, arraste o mapa.";break;
            case 3:Instruction="Pare dentro do destaque, na faixa do endereço. A área muda de cor quando estiver bem posicionado.";break;
            case 4:Instruction="Posição correta! Clique em Confirmar entrega ou pressione Espaço.";break;
            case 5:Instruction="Entrega concluída. Siga a linha verde e pare no acesso do Centro para terminar o treino.";break;
            default:Instruction="Treino manual concluído! A partir de agora, sinal vermelho, contramão e colisões geram penalidades.";finished=true;PlayerPrefs.SetInt(CompletedKey,1);PlayerPrefs.Save();break;
        }
        dm.ShowOperationNotice(Instruction);
    }
}
