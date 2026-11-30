using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Isolated event scenarios; they do not complete campaign phases or write unlocks.
public static class UrbanEventChecks
{
    const string Key="UrbanLink.EventChecks";
    const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
    static bool VisualOnly=>Array.IndexOf(Environment.GetCommandLineArgs(),"-urbanlinkEventsVisualOnly")>=0;
    static string Log=>Path.Combine(Path.GetTempPath(),VisualOnly?"UrbanLinkEventPresentationChecks.txt":"UrbanLinkEventChecks.txt");
    static List<Action> steps;static int index;static double next;
    static Func<bool> waiting;static double waitDeadline;
    static readonly HashSet<UrbanEventKind> captured=new HashSet<UrbanEventKind>();
    static DeliveryManager DM=>UnityEngine.Object.FindAnyObjectByType<DeliveryManager>();
    static void Check(bool value,string message){if(!value)throw new Exception(message);File.AppendAllText(Log,"PASS "+message+"\n");}
    [InitializeOnLoadMethod]static void Register(){if(SessionState.GetBool(Key,false))EditorApplication.update+=Tick;}
    public static void Run()
    {
        File.WriteAllText(Log,"Eventos urbanos — regras, efeitos e apresentação em Play Mode\n");
        SessionState.SetBool(Key+"HasMode",PlayerPrefs.HasKey("UrbanLink.ManualDriving"));
        SessionState.SetInt(Key+"Mode",PlayerPrefs.GetInt("UrbanLink.ManualDriving",1));
        SessionState.SetBool(Key+"Effects",GamePreferences.ReducedEffects);GamePreferences.ReducedEffects=false;
        EditorSceneManager.playModeStartScene=AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/Game.unity");
        EditorSceneManager.OpenScene("Assets/Scenes/Game.unity");SessionState.SetBool(Key,true);Register();EditorApplication.isPlaying=true;
    }
    static void Add(Action step,double delay=.35){steps.Add(()=>{step();next=EditorApplication.timeSinceStartup+delay;});}
    static void BuildSteps()
    {
        steps=new List<Action>();
        Add(()=>
        {
            for(int phase=1;phase<=5;phase++)for(int k=1;k<=5;k++)
            {
                var kind=(UrbanEventKind)k;
                bool expected=phase>=2&&(k<=2||phase>=3&&k<=4||phase>=4&&k==5);
                Check(UrbanEventRules.Allowed(kind,phase,false)==expected,"Fase "+phase+": elegibilidade "+kind);
            }
            Check(!UrbanEventRules.Allowed(UrbanEventKind.RushHour,5,true)&&!UrbanEventRules.Allowed(UrbanEventKind.PassingRain,5,true),"Chuva não acumula outro evento adverso");
            Check(UrbanEventRules.RainAllowance(60,.75f)>=20,"Prazo da chuva compensa a redução real de velocidade");
            Check(UrbanEventRules.Chance(1)==0,"Fase inicial não recebe eventos novos");
            CheckTrafficDemand();
        });
        for(int p=1;p<=5;p++)for(int m=0;m<2;m++)
        {
            if(VisualOnly&&(p<2||p>4||m==0))continue;
            int phase=p;bool manual=m==0;
            Add(()=>{Time.timeScale=1;typeof(PhaseProgress).GetField("selectedPhase",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,phase);UnityEngine.Random.InitState(73110+phase);SceneManager.LoadScene("Game");},2);
            Add(()=>Prepare(manual),.5);
            Add(()=>CheckEffects(phase,manual));
            foreach(UrbanEventKind kind in Enum.GetValues(typeof(UrbanEventKind)))
            {
                var target=kind;if(target==UrbanEventKind.None||target>=UrbanEventKind.UnloadingTruck)continue;
                if(!UrbanEventRules.Allowed(target,phase,false)||manual)continue;
                Add(()=>
                {
                    if(captured.Contains(target))return;
                    DM.gridManager.weatherManager.SetRain(false);DM.Events.CargoAccepted();
                    Check(DM.Events.TryStartEvent(target),"Prévia real do evento "+target);
                },.5);
                Add(()=>
                {
                    if(captured.Contains(target))return;
                    captured.Add(target);CityLandscapeReview.Capture("Evento-"+target);
                    var card=GameObject.Find("Evento urbano");
                    Check(card!=null&&card.GetComponent<GameplaySurface>().raycastTarget&&card.GetComponent<CanvasGroup>().blocksRaycasts,"Cartão impede clicar em destinos escondidos atrás dele");
                    Check(Array.IndexOf(DM.gridManager.Navigation.interfaceAreas,card.GetComponent<RectTransform>())>=0,"Câmera considera a área do cartão ao enquadrar o jogador");
                    if(target==UrbanEventKind.PunctualityBonus)CityLandscapeReview.Capture("Evento-Bonus-1024",1024,768);
                    Advance(8);
                },.3);
                Add(()=>
                {
                    if(DM.Events.ActiveKind==target)CityLandscapeReview.Capture("Evento-"+target+"-Compacto");
                    DM.Events.EndCargo();
                });
            }
            Add(CheckSuspension,.2);
            if(phase==5&&!manual)Add(CheckNaturalSchedule);
        }
        if(VisualOnly)return;
        Add(()=>{Time.timeScale=1;typeof(PhaseProgress).GetField("selectedPhase",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,2);UnityEngine.Random.InitState(73112);SceneManager.LoadScene("Game");},2);
        Add(()=>Prepare(false),.5);
        Add(()=>
        {
            DM.Events.CargoAccepted();Check(DM.Events.TryStartEvent(UrbanEventKind.PunctualityBonus),"Bônus antes de uma operação automática real");
            DM.gridManager.StartSelectedRoute();Check(DM.gridManager.IsMoving(),"Veículo inicia a operação com evento ativo");
            waiting=CompleteRoundTrip;waitDeadline=EditorApplication.timeSinceStartup+180;
        });
    }
    static void Prepare(bool manual)
    {
        OperationArchive.ReviewFolder=Path.Combine(Path.GetTempPath(),"UrbanLinkAuditOperations");
        var coach=DM.GetComponent<PhaseCoach>();if(coach!=null)coach.enabled=false;
        DM.StartGame();DM.gridManager.ManualDriver.SetDrivingMode(manual);
        Check(DM.gridManager.ManualDriver.ManualEnabled==manual,"Modo de direção aplicado: "+(manual?"manual":"automático"));
        DM.TakeOrder();
        for(int i=0;i<3&&!DM.CanAcceptOrderOffer();i++)DM.SelectOrderOffer(i);
        if(DM.CanAcceptOrderOffer())DM.TakeOrder();
        Check(DM.HasActiveDelivery(),"Carga aceita na fase "+DM.FaseAtual);
        var grid=DM.gridManager;
        Check(grid.ApplyDeliveryTour(grid.routeInfoManager.TourPriorities,true,out var reason,false),"Percurso calculado: "+reason);
        Check(grid.LogisticsPlan.ConfirmPlan(out reason),"Plano confirmado: "+reason);
        grid.routeInfoManager.SetPlannerOpen(false);DM.BeginDeliveryRoute();
        Check(!DM.IsPlanningDelivery,"Relógio da carga iniciado pelo fluxo de rota");
        DM.Events.EndCargo();grid.weatherManager.SetRain(false);
    }
    static void Advance(float seconds)=>typeof(UrbanEventDirector).GetMethod("Advance",Private).Invoke(DM.Events,new object[]{seconds});
    static void CheckEffects(int phase,bool manual)
    {
        var events=DM.Events;var grid=DM.gridManager;var weather=grid.weatherManager;
        Check(events!=null,"Diretor de eventos integrado à cena");
        Check(events.CanAdvance,"Eventos disponíveis fora de menus e planejamento");
        foreach(UrbanEventKind kind in Enum.GetValues(typeof(UrbanEventKind)))
        {
            if(kind==UrbanEventKind.None||kind>=UrbanEventKind.UnloadingTruck)continue;
            events.CargoAccepted();weather.SetRain(false);
            float deadline=DM.GetCurrentDeliveryTime();bool eligible=UrbanEventRules.Allowed(kind,phase,false);
            Check(events.TryStartEvent(kind)==eligible,"Fase "+phase+" / "+(manual?"manual":"automático")+": "+kind);
            if(!eligible)continue;
            Check(!events.TryStartEvent(kind),"Um único evento por carga, sem duplicação");
            if(kind==UrbanEventKind.FlexibleCustomer)Check(Mathf.Abs(DM.GetCurrentDeliveryTime()-deadline-12)<.01f,"Cliente adiciona exatamente 12 segundos");
            if(kind==UrbanEventKind.PunctualityBonus)
            {
                float bonus=events.ResolveDelivery(true);Check(bonus==20&&events.ResolveDelivery(true)==0,"Bônus pontual é consumido uma única vez");
                var go=new GameObject("Pagamento isolado de validação");var money=go.AddComponent<MoneyManager>();
                float before=money.GetCurrentMoney();money.CompleteDelivery(5,bonus);
                Check(Mathf.Abs(money.GetCurrentMoney()-before-95)<.01f&&money.LastDeliveryPayment==100&&money.GetDeliveryPayment()==80,"Bônus creditado sem alterar o pagamento-base");
                UnityEngine.Object.DestroyImmediate(go);
                events.CargoAccepted();Check(events.TryStartEvent(kind),"Novo cenário independente de bônus");
                Check(events.ResolveDelivery(false)==0,"Entrega atrasada não recebe bônus");
            }
            if(kind==UrbanEventKind.RushHour||kind==UrbanEventKind.QuietStreets)
            {
                Check(Mathf.Abs(grid.Traffic.EventDemandMultiplier-(kind==UrbanEventKind.RushHour?1.4f:.5f))<.01f,"Entrada de veículos usa o multiplicador do evento");
                Advance(36);Check(!events.HasActiveEvent&&grid.Traffic.EventDemandMultiplier==1,"Evento de trânsito expira e restaura o fluxo-base");
                Check(!events.TryStartEvent(kind),"Expiração não sorteia um segundo evento na mesma carga");
            }
            if(kind==UrbanEventKind.PassingRain)
            {
                Check(weather.IsRaining()&&weather.GetSpeedMultiplier()<1&&DM.GetCurrentDeliveryTime()>deadline,"Chuva altera o clima, a velocidade e o prazo");
                Advance(26);Check(!weather.IsRaining()&&!events.HasActiveEvent,"Chuva passageira termina e restaura o clima");
                events.CargoAccepted();Check(events.TryStartEvent(kind),"Segundo cenário de controle do clima");
                int revision=weather.SetRain(true);events.ClearEvent();
                Check(weather.IsRaining()&&weather.Revision==revision,"Encerrar evento não sobrescreve um clima mais recente");weather.SetRain(false);
            }
            events.EndCargo();Check(!events.HasActiveEvent&&grid.Traffic.EventDemandMultiplier==1,"Fim da carga limpa todos os efeitos temporários");
        }
    }
    static void CheckSuspension()
    {
        var events=DM.Events;var grid=DM.gridManager;if(DM.FaseAtual<2)return;
        events.CargoAccepted();Check(events.TryStartEvent(UrbanEventKind.FlexibleCustomer),"Evento para conferir suspensão");
        float age=events.Age;Time.timeScale=0;events.SendMessage("Update");
        Check(!events.CanAdvance&&events.Age==age,"Pausa congela o relógio do evento");Time.timeScale=1;
        grid.routeInfoManager.SetPlannerOpen(true);events.SendMessage("Update");
        Check(!events.CanAdvance&&events.Age==age,"Planejamento congela o evento");grid.routeInfoManager.SetPlannerOpen(false);
        grid.SendMessage("OnApplicationFocus",false);events.SendMessage("Update");
        Check(!events.CanAdvance&&events.Age==age,"Troca de janela não acelera os eventos");grid.SendMessage("OnApplicationFocus",true);
        events.EndCargo();
    }
    static bool CompleteRoundTrip()
    {
        var grid=DM.gridManager;
        if(!checkedRouteClock&&grid.LogisticsPlan.HasDeparted)
        {
            grid.routeInfoManager.SetPlannerOpen(true);
            Check(DM.Events.CanAdvance,"Consultar Rota após a saída não congela o evento durante a condução");
            grid.routeInfoManager.SetPlannerOpen(false);checkedRouteClock=true;
        }
        if(DM.HistoryEntries.Count>0)
            CheckOnce(DM.HistoryEntries[0].payment==DM.moneyManager.GetDeliveryPayment()+20&&!DM.HistoryEntries[0].late,"Pagamento e histórico reais incluem o bônus da primeira entrega");
        if(!grid.IsAtDistributionCenter()&&!grid.IsMoving()&&grid.LogisticsPlan.HasConfirmedPlan&&!GameOptions.BlocksInput)grid.StartSelectedRoute();
        if(DM.GetCompletedDeliveries()==0||DM.HasActiveDelivery()||!grid.IsAtDistributionCenter()||grid.IsMoving())return false;
        for(int i=1;i<DM.HistoryEntries.Count;i++)Check(DM.HistoryEntries[i].payment==DM.moneyManager.GetDeliveryPayment(),"Outras entregas da carga não repetem o bônus");
        Check(!DM.Events.HasActiveEvent&&grid.Traffic.EventDemandMultiplier==1,"Retorno real ao Centro sem efeitos residuais");
        Check(!DM.IsPhaseCompleted(),"Teste de operação não conclui nem desbloqueia a campanha");
        CityLandscapeReview.Capture("Evento-Operacao-Concluida-Centro");return true;
    }
    static void CheckNaturalSchedule()
    {
        typeof(DeliveryManager).GetMethod("HideDeliveryNotice",Private).Invoke(DM,null);
        var events=DM.Events;var field=typeof(UrbanEventDirector).GetField("random",Private);
        var original=field.GetValue(events);field.SetValue(events,new System.Random(20261119));int count=0;
        for(int i=0;i<40;i++)
        {
            DM.gridManager.weatherManager.SetRain(false);events.CargoAccepted();Advance(9);
            if(events.HasActiveEvent)count++;events.EndCargo();
        }
        field.SetValue(events,original);
        Check(count>0&&count<40,"Sorteio natural gera eventos e também cargas tranquilas ("+count+"/40)");
    }
    static bool checkedPayment,checkedRouteClock;
    static void CheckOnce(bool condition,string message){if(checkedPayment)return;Check(condition,message);checkedPayment=true;}
    static void CheckTrafficDemand()
    {
        var network=TrafficRoadNetwork.Build(7,7,70,(r,c)=>r==3||c==3?(r==0||c==0||r==6||c==6?GridCell.CellType.TrafficAccess:GridCell.CellType.Road):GridCell.CellType.Empty);
        var low=new TrafficSimulation(new TrafficSettings{maxVehicles=64},718);low.Rebuild(network,true);low.Demand=.5f;
        var high=new TrafficSimulation(new TrafficSettings{maxVehicles=64},718);high.Rebuild(network,true);high.Demand=1.4f;
        for(int i=0;i<1200;i++){low.Step(.05f);high.Step(.05f);}
        Check(high.Spawned>low.Spawned,"Demanda alta gera mais viagens reais do que vias livres ("+high.Spawned+" / "+low.Spawned+")");
    }
    static void Tick()
    {
        if(!EditorApplication.isPlaying||Time.realtimeSinceStartup<3||EditorApplication.timeSinceStartup<next)return;
        try
        {
            if(waiting!=null){if(waiting()){waiting=null;}else if(EditorApplication.timeSinceStartup>waitDeadline)throw new Exception("Operação com evento não retornou ao Centro no tempo limite.");else return;}
            if(steps==null)BuildSteps();if(index>=steps.Count){Finish(0);return;}steps[index++]();
        }
        catch(Exception error){File.AppendAllText(Log,"FAIL "+error+"\n");Debug.LogException(error);Finish(1);}
    }
    static void Finish(int code)
    {
        GamePreferences.ReducedEffects=SessionState.GetBool(Key+"Effects",false);
        if(SessionState.GetBool(Key+"HasMode",true))PlayerPrefs.SetInt("UrbanLink.ManualDriving",SessionState.GetInt(Key+"Mode",1));else PlayerPrefs.DeleteKey("UrbanLink.ManualDriving");
        PlayerPrefs.Save();Time.timeScale=1;SessionState.SetBool(Key,false);EditorApplication.update-=Tick;
        File.AppendAllText(Log,"RESULTADO "+(code==0?"PASS":"FAIL")+"\n");
        EditorSceneManager.playModeStartScene=AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/MainMenu.unity");EditorApplication.Exit(code);
    }
}
