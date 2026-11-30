using UnityEngine;

// Session-only operation; campaign records and unlocks are never written here.
public sealed class FreePlayRun
{
    readonly DeliveryManager delivery;
    int waveStart,late,cells,congested;
    float emissions,revenue,costStart;
    public int ChallengesCompleted {get;private set;}
    public int ChallengeIndex {get;private set;}
    public int Progress=>delivery.GetCompletedDeliveries()-waveStart;
    public int NextTarget=>waveStart+3;
    public static int BestDeliveries=>PlayerPrefs.GetInt("UrbanLinkFlow.FreePlay.BestDeliveries",0);
    static readonly string[] Titles={"Entregas no prazo","Operação econômica","Baixas emissões","Planejamento no trânsito"};
    static readonly string[] Goals={"Conclua pelo menos 2 dos próximos 3 pedidos no prazo.","Gaste até 75% da receita dos próximos 3 pedidos.","Mantenha até 70 g de CO₂ por pedido nos próximos 3 pedidos.","Use vias congestionadas em até 35% do percurso dos próximos 3 pedidos."};
    static readonly float[] Intensity={.65f,.8f,.65f,1.05f};
    string pendingNotice="";
    public string LastResult {get;private set;}="";
    public string Title=>Titles[ChallengeIndex];
    public string Goal=>Goals[ChallengeIndex];
    public string Summary=>"<color=#B2D925><b>MODO LIVRE • "+Title+"</b></color>\n"+Goal+"\nProgresso: "+Progress+"/3 • Desafios cumpridos: "+ChallengesCompleted+"\nRecorde livre: "+BestDeliveries+" entregas";
    public FreePlayRun(DeliveryManager manager){delivery=manager;BeginChallenge();}
    void BeginChallenge()
    {
        waveStart=delivery.GetCompletedDeliveries();late=cells=congested=0;emissions=revenue=0;
        costStart=delivery.costManager!=null?delivery.costManager.GetTotalCost():0;
        if(delivery.gridManager!=null&&delivery.gridManager.Traffic!=null)
            delivery.gridManager.Traffic.SetIntensity(Intensity[ChallengeIndex]);
    }
    public void RecordMovement(float co2,bool traffic){cells++;if(traffic)congested++;emissions+=Mathf.Max(0,co2);}
    public void UpdateNotice()
    {
        if(pendingNotice.Length==0||!string.IsNullOrEmpty(delivery.OperationNotice)||delivery.gridManager==null||delivery.gridManager.IsMoving())return;
        delivery.ShowOperationNotice(pendingNotice);pendingNotice="";
    }
    public void RecordDelivery(bool wasLate)
    {
        if(wasLate)late++;
        if(delivery.moneyManager!=null)revenue+=delivery.moneyManager.LastDeliveryPayment;
        int completed=delivery.GetCompletedDeliveries();
        if(completed>BestDeliveries){PlayerPrefs.SetInt("UrbanLinkFlow.FreePlay.BestDeliveries",completed);PlayerPrefs.Save();}
        if(Progress<3)return;
        float cost=delivery.costManager!=null?delivery.costManager.GetTotalCost()-costStart:0;
        bool met=ChallengeIndex==0?late<=1:ChallengeIndex==1?revenue>0&&cost<=revenue*.75f
            :ChallengeIndex==2?emissions/3<=70:cells>0&&100f*congested/cells<=35;
        if(met)ChallengesCompleted++;
        string result=met?"Desafio cumprido":"Desafio encerrado; tente melhorar no próximo";
        ChallengeIndex=(ChallengeIndex+1)%4;BeginChallenge();
        LastResult=result;pendingNotice=result+". Próximo: "+Title+".";
    }
}
