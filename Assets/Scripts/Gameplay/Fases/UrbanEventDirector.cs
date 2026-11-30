using System;
using System.Collections.Generic;
using UnityEngine;

public enum UrbanEventKind { None, FlexibleCustomer, PunctualityBonus, RushHour, QuietStreets, PassingRain, UnloadingTruck, EmergencyWorks, OptionalPickup, CarAccident }

public static class UrbanEventRules
{
    public static bool Allowed(UrbanEventKind kind,int phase,bool raining)
    {
        if(phase<2||kind==UrbanEventKind.None)return false;
        if(kind==UrbanEventKind.UnloadingTruck)return phase>=3&&!raining;
        if(kind==UrbanEventKind.EmergencyWorks||kind==UrbanEventKind.CarAccident)return phase>=4&&!raining;
        if(kind==UrbanEventKind.OptionalPickup)return phase>=3;
        if(kind==UrbanEventKind.RushHour)return phase>=3&&!raining;
        if(kind==UrbanEventKind.QuietStreets)return phase>=3;
        if(kind==UrbanEventKind.PassingRain)return phase>=4&&!raining;
        return kind==UrbanEventKind.FlexibleCustomer||kind==UrbanEventKind.PunctualityBonus;
    }
    public static float Chance(int phase)=>phase<2?0:phase==2?.4f:phase==3?.55f:phase==4?.65f:.7f;
    public static float RainAllowance(float seconds,float speedMultiplier)
        =>Mathf.Ceil(Mathf.Max(12,Mathf.Max(0,seconds)*(1/Mathf.Clamp(speedMultiplier,.1f,1)-1)));
}

// One event per cargo. Timers follow gameplay, including stops at traffic lights,
// and stop for menus, planning, recovery and loss of window focus.
[DisallowMultipleComponent,RequireComponent(typeof(DeliveryManager))]
public sealed class UrbanEventDirector : MonoBehaviour
{
    DeliveryManager delivery;
    System.Random random;
    bool scheduled,used;
    float delay,age,remaining;
    int rainRevision=-1;
    UrbanEventKind previous;
    readonly List<UrbanEventKind> candidates=new List<UrbanEventKind>(5);
    public UrbanEventKind ActiveKind {get;private set;}
    public bool HasActiveEvent=>ActiveKind!=UrbanEventKind.None;
    public float Age=>age;
    public float RemainingSeconds=>remaining;
    public string Title {get;private set;}="";
    public string Description {get;private set;}="";
    public string CompactDescription {get;private set;}="";
    public float BonusOffered=>ActiveKind==UrbanEventKind.PunctualityBonus?20:0;
    public RoadsideEvent Roadside {get;private set;}
    public bool CanAdvance=>delivery!=null&&!TrainingSession.Active&&delivery.HasPhaseStarted()
        &&!delivery.IsPhaseCompleted()&&(delivery.HasActiveDelivery()||Roadside!=null&&(Roadside.PickupAccepted||Roadside.HasRoadBlock))&&!delivery.IsPlanningDelivery
        &&delivery.gridManager!=null&&!delivery.gridManager.GameplaySuspended&&!delivery.gridManager.RecoveryActive
        &&Time.timeScale>0&&!GameOptions.BlocksInput
        &&!delivery.gridManager.DrawingRoute
        &&(delivery.gridManager.routeInfoManager==null||!delivery.gridManager.routeInfoManager.IsPlannerOpen||Roadside!=null&&Roadside.HasRoadBlock||delivery.gridManager.LogisticsPlan!=null&&delivery.gridManager.LogisticsPlan.HasDeparted)
        &&(delivery.centerPanel==null||!delivery.centerPanel.activeInHierarchy)
        &&delivery.gridManager.Navigation!=null&&delivery.gridManager.Navigation.CanNavigate;
    void Awake(){delivery=GetComponent<DeliveryManager>();random=new System.Random(Guid.NewGuid().GetHashCode());Roadside=GetComponent<RoadsideEvent>()??gameObject.AddComponent<RoadsideEvent>();}
    void Start(){if(!TrainingSession.Active&&GetComponent<UrbanEventView>()==null)gameObject.AddComponent<UrbanEventView>();}
    public void CargoAccepted()
    {
        ClearEvent();used=false;
        scheduled=!TrainingSession.Active&&delivery.FaseAtual>=2&&random.NextDouble()<UrbanEventRules.Chance(delivery.FaseAtual);
        delay=4+(float)random.NextDouble()*4;
    }
    void Update(){if(CanAdvance)Advance(Time.deltaTime);}
    void Advance(float seconds)
    {
        if(HasActiveEvent)
        {
            age+=seconds;
            if(ActiveKind==UrbanEventKind.RushHour||ActiveKind==UrbanEventKind.QuietStreets||ActiveKind==UrbanEventKind.PassingRain||Roadside.HasRoadBlock||Roadside.PickupOffered)
            {remaining=Mathf.Max(0,remaining-seconds);if(remaining<=0)ClearEvent();}
            return;
        }
        if(!scheduled||used||delivery.IsTimeExpired())return;
#if UNITY_EDITOR
        if (HoldRandomEventsForRecording) return;
#endif
        delay-=seconds;
        if(delay>0||!string.IsNullOrEmpty(delivery.OperationNotice))return;
        candidates.Clear();bool raining=delivery.gridManager.weatherManager!=null&&delivery.gridManager.weatherManager.IsRaining();
        foreach(UrbanEventKind kind in Enum.GetValues(typeof(UrbanEventKind)))if(UrbanEventRules.Allowed(kind,delivery.FaseAtual,raining)&&kind!=previous)candidates.Add(kind);
        if(candidates.Count==0){scheduled=false;return;}
        if(!TryStartEvent(candidates[random.Next(candidates.Count)]))delay=2;
    }
    public bool TryStartEvent(UrbanEventKind kind)
    {
        var grid=delivery!=null?delivery.gridManager:null;
        if(!CanAdvance||used||HasActiveEvent||delivery.IsTimeExpired()||grid==null
            ||!UrbanEventRules.Allowed(kind,delivery.FaseAtual,grid.weatherManager!=null&&grid.weatherManager.IsRaining()))return false;
        if((kind==UrbanEventKind.RushHour||kind==UrbanEventKind.QuietStreets)&&grid.Traffic==null)return false;
        if(kind==UrbanEventKind.PassingRain&&grid.weatherManager==null)return false;
        if(kind>=UrbanEventKind.UnloadingTruck&&!Roadside.TryBegin(kind))return false;
        ActiveKind=kind;previous=kind;used=true;scheduled=false;age=0;remaining=0;
        switch(kind)
        {
            case UrbanEventKind.FlexibleCustomer:
                delivery.ExtendActiveDeadline(12);Title="CLIENTE FLEXÍVEL";
                Description="O cliente ampliou a janela de entrega: +12 s no prazo. Continue a rota com segurança.";
                CompactDescription="+12 s já adicionados ao prazo.";break;
            case UrbanEventKind.PunctualityBonus:
                Title="BÔNUS POR PONTUALIDADE";Description="Ganhe +R$ 20 na próxima entrega desta carga se ela chegar no prazo. Respeite os sinais.";
                CompactDescription="Próxima entrega no prazo: +R$ 20.";break;
            case UrbanEventKind.RushHour:
                remaining=35;grid.Traffic.SetEventDemand(1.4f);delivery.ExtendActiveDeadline(10);Title="HORÁRIO DE PICO";
                Description="Mais veículos entrando na cidade por 35 s. Você recebeu +10 s. Pare em segurança para revisar Rota.";
                CompactDescription="Fluxo maior • +10 s no prazo.";break;
            case UrbanEventKind.QuietStreets:
                remaining=30;grid.Traffic.SetEventDemand(.5f);Title="VIAS MAIS LIVRES";
                Description="Menos veículos entrando na cidade por 30 s. As filas vão diminuir aos poucos; siga os sinais.";
                CompactDescription="Menos entradas de veículos na cidade.";break;
            case UrbanEventKind.PassingRain:
                remaining=25;float extra=UrbanEventRules.RainAllowance(delivery.GetCurrentDeliveryTime(),grid.weatherManager.rainSpeedMultiplier);
                delivery.ExtendActiveDeadline(extra);rainRevision=grid.weatherManager.SetRain(true);Title="CHUVA PASSAGEIRA";
                Description="Chuva por 25 s. Velocidade reduzida; +"+Mathf.CeilToInt(extra)+" s adicionados ao prazo para compensar.";
                CompactDescription="Dirija com cuidado • +"+Mathf.CeilToInt(extra)+" s no prazo.";break;
            case UrbanEventKind.UnloadingTruck:
                remaining=14;delivery.ExtendActiveDeadline(20);Title="CAMINHÃO DESCARREGANDO";
                Description="Um caminhão ocupa sua mão adiante por 14 s. Aguarde com segurança ou revise Rota. +20 s no prazo.";
                CompactDescription="Uma mão ocupada • sentido contrário livre.";break;
            case UrbanEventKind.EmergencyWorks:
                remaining=20;delivery.ExtendActiveDeadline(26);Title="OBRA EMERGENCIAL";
                Description="Trecho adiante em obra por 20 s. Espere a liberação ou pare para planejar um desvio. +26 s no prazo.";
                CompactDescription="Trecho fechado temporariamente. Há desvio.";break;
            case UrbanEventKind.CarAccident:
                remaining=18;delivery.ExtendActiveDeadline(24);Title="ACIDENTE ADIANTE";
                Description="Dois carros ocupam uma mão por 18 s. O outro sentido continua livre. Aguarde ou replaneje. +24 s no prazo.";
                CompactDescription="Uma mão interditada • outro sentido livre.";break;
            case UrbanEventKind.OptionalPickup:
                remaining=14;Title="COLETA NO CAMINHO";
                Description="Coleta opcional na rota: ocupa 1 espaço e paga R$ 25 ao voltar ao Centro. Aceitar dá +10 s; recusar não tem custo.";
                CompactDescription="Aceitar ou recusar • 1 espaço • R$ 25.";break;
        }
        if(kind!=UrbanEventKind.PassingRain)GameAudio.Play(kind==UrbanEventKind.RushHour?GameSound.Warning:GameSound.Select);
        Debug.Log("EVENTO URBANO: "+Title+" | "+Description);
        return true;
    }
#if UNITY_EDITOR
    public bool HoldRandomEventsForRecording { get; set; }

    public bool TryStartRecordingEvent(UrbanEventKind kind)
    {
        if (!CanAdvance || HasActiveEvent) return false;
        bool alreadyUsed = used;
        used = false;
        if (TryStartEvent(kind)) return true;
        used = alreadyUsed;
        return false;
    }
#endif
    public float ResolveDelivery(bool onTime)
    {
        if(ActiveKind!=UrbanEventKind.PunctualityBonus)return 0;
        ClearEvent();return onTime?20:0;
    }
    public void PickupAccepted()
    {
        remaining=0;age=0;Title="COLETA ACEITA";
        Description="Passe pelo pacote sinalizado na rota. Um espaço está reservado. Leve a coleta ao Centro para receber R$ 25. +10 s no prazo.";
        CompactDescription="Passe pela coleta e volte ao Centro.";
    }
    public void PickupCollected()
    {
        age=0;Title="PACOTE RECOLHIDO";Description="O pacote está no veículo. Conclua suas entregas e retorne ao Centro para receber R$ 25.";
        CompactDescription="Pacote a bordo • bônus no Centro.";
    }
    public void EndCargo(){scheduled=false;if(Roadside!=null&&(Roadside.PickupAccepted||Roadside.HasRoadBlock))return;ClearEvent();}
    public void ClearEvent()
    {
        if(Roadside!=null)Roadside.Clear();
        var grid=delivery!=null?delivery.gridManager:null;
        if(grid!=null&&(ActiveKind==UrbanEventKind.RushHour||ActiveKind==UrbanEventKind.QuietStreets))grid.Traffic?.SetEventDemand(1);
        if(ActiveKind==UrbanEventKind.PassingRain&&grid!=null&&grid.weatherManager!=null&&grid.weatherManager.Revision==rainRevision)
            grid.weatherManager.SetRain(false);
        rainRevision=-1;ActiveKind=UrbanEventKind.None;Title=Description=CompactDescription="";remaining=age=0;
    }
    void OnDisable(){scheduled=false;ClearEvent();}
}
