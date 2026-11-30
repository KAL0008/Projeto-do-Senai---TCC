using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Object=UnityEngine.Object;

// Real movement and handovers. Manual runs inject keyboard input into the same
// controller used by the player; no teleports or delivery counters are edited.
public static class RoadsidePlaytest
{
    const string SessionKey="UrbanLink.RoadsidePlaytest";
    const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
    static bool PresentationOnly=>Array.IndexOf(Environment.GetCommandLineArgs(),"-urbanlinkRoadsidePresentation")>=0;
    static bool AutomaticOnly=>Array.IndexOf(Environment.GetCommandLineArgs(),"-urbanlinkRoadsideAutomatic")>=0;
    static string Log=>Path.Combine(Path.GetTempPath(),PresentationOnly?"UrbanLinkRoadsidePresentation.txt":AutomaticOnly?"UrbanLinkRoadsideAutomatic.txt":"UrbanLinkRoadsidePlaytest.txt");
    static DeliveryManager DM=>Object.FindAnyObjectByType<DeliveryManager>();
    static readonly UrbanEventKind[] Kinds={UrbanEventKind.UnloadingTruck,UrbanEventKind.EmergencyWorks,UrbanEventKind.OptionalPickup,UrbanEventKind.CarAccident};
    static int scenario,stage,attempt,replans;
    static double next,deadline,nextTrigger,screenshotAt;
    static double nextTrace;
    static bool triggered,screenshot,waited,collected,declineChecked;
    static Vector2 start;
    static Keyboard keyboard;
    static Key[] held=Array.Empty<Key>();
    static InputSettings.BackgroundBehavior background;
    static InputSettings.EditorInputBehaviorInPlayMode inputBehavior;
    static readonly Queue<(Vector2 point,bool stop)> points=new Queue<(Vector2,bool)>();
    static bool Manual=>scenario%2==0;
    static UrbanEventKind Kind=>Kinds[scenario/2];
    [InitializeOnLoadMethod]static void Register(){if(SessionState.GetBool(SessionKey,false)){scenario=SessionState.GetInt(SessionKey+"StartScenario",0);EditorApplication.update+=Tick;}}
    static void Check(bool condition,string text){if(!condition)throw new Exception(text);File.AppendAllText(Log,"PASS "+text+"\n");}
    public static void Run()
    {
        var args=Environment.GetCommandLineArgs();int arg=Array.IndexOf(args,"-urbanlinkRoadsideStartScenario");
        if(arg>=0&&arg+1<args.Length)int.TryParse(args[arg+1],out scenario);
        if(PresentationOnly||AutomaticOnly)scenario=1;
        SessionState.SetInt(SessionKey+"StartScenario",scenario);
        if(PresentationOnly)File.WriteAllText(Log,"Capturas finais dos quatro eventos durante movimento real\n");
        else if(AutomaticOnly)File.WriteAllText(Log,"Regressão final das quatro ocorrências no automático\n");
        else if(scenario==0)File.WriteAllText(Log,"Ocorrências no trajeto — testes de modelo e operações reais manual/automática\n");
        else File.AppendAllText(Log,"RETOMADA cenário "+scenario+"\n");
        SessionState.SetBool(SessionKey+"HasMode",PlayerPrefs.HasKey("UrbanLink.ManualDriving"));SessionState.SetInt(SessionKey+"Mode",PlayerPrefs.GetInt("UrbanLink.ManualDriving",1));
        SessionState.SetBool(SessionKey+"Effects",GamePreferences.ReducedEffects);GamePreferences.ReducedEffects=false;
        EditorSceneManager.playModeStartScene=AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/Game.unity");
        EditorSceneManager.OpenScene("Assets/Scenes/Game.unity");SessionState.SetBool(SessionKey,true);Register();EditorApplication.isPlaying=true;
    }
    static void Tick()
    {
        if(!EditorApplication.isPlaying||Time.realtimeSinceStartup<3||EditorApplication.timeSinceStartup<next)return;
        try
        {
            if(stage==0)
            {
                if(scenario==0&&attempt==0)ModelChecks();if(keyboard==null)SetupKeyboard();
                Time.timeScale=1;SetKeys();points.Clear();triggered=screenshot=waited=collected=false;replans=0;
                typeof(PhaseProgress).GetField("selectedPhase",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,4);
                UnityEngine.Random.InitState(9541+scenario*31+attempt);SceneManager.LoadScene("Game");stage=1;next=EditorApplication.timeSinceStartup+2;return;
            }
            if(stage==1)
            {
                OperationArchive.ReviewFolder=Path.Combine(Path.GetTempPath(),"UrbanLinkAuditOperations");
                DM.GetComponent<PhaseCoach>().enabled=false;DM.StartGame();DM.gridManager.ManualDriver.SetDrivingMode(Manual);
                Check(DM.gridManager.ManualDriver.ManualEnabled==Manual,"Modo "+(Manual?"manual":"automático")+" para "+Kind);
                DM.TakeOrder();bool single=false;
                for(int i=0;i<3;i++){DM.SelectOrderOffer(i);if(DM.CanAcceptOrderOffer()&&DM.cargoManager.PlannedOrderCount==1){single=true;break;}}
                if(!single){Retry("Sem oferta pequena nesta semente");return;}
                DM.TakeOrder();Check(DM.HasActiveDelivery(),"Carga real aceita");
                var grid=DM.gridManager;grid.weatherManager.SetRain(false);
                if(!grid.ApplyDeliveryTour(grid.routeInfoManager.TourPriorities,true,out var error,false)||!grid.LogisticsPlan.ConfirmPlan(out error)){Retry(error);return;}
                DM.Events.EndCargo();start=grid.RecoveryVehiclePosition;
                if(Manual)BuildWaypoints();else grid.StartSelectedRoute();
                Check(Manual||grid.IsMoving(),"Condução iniciada pelo fluxo do jogo");
                stage=2;deadline=EditorApplication.timeSinceStartup+200;nextTrigger=0;return;
            }
            var map=DM.gridManager;
            if(OperationReportView.BlocksInput)
            {SetKeys();var report=Object.FindAnyObjectByType<OperationReportView>();if(report!=null)report.Close();return;}
            if(EditorApplication.timeSinceStartup>=nextTrace)
            {
                nextTrace=EditorApplication.timeSinceStartup+15;
                if(!map.ManualDriver.CanControl)File.AppendAllText(Log,"BLOQUEIO desenho="+map.DrawingRoute+" foco="+map.GameplaySuspended+" transferência="+map.CenterTransferActive+" tempo="+Time.timeScale+" opções="+GameOptions.BlocksInput+" recuperação="+map.RecoveryActive+" faseFinal="+DM.IsPhaseCompleted()+"\n");
                File.AppendAllText(Log,"ESTADO "+Kind+" / "+(Manual?"manual":"automático")+" posição="+map.RecoveryVehiclePosition+" alvo="+(points.Count>0?points.Peek().point.ToString():"fim")+" controle="+map.ManualDriver.CanControl+" espera="+map.IsWaitingForTraffic+" teclas="+string.Join(",",held)+" entregas="+DM.GetCompletedDeliveries()+" evento="+DM.Events.ActiveKind+" restante="+DM.Events.RemainingSeconds+" avança="+DM.Events.CanAdvance+" rotaAberta="+map.routeInfoManager.IsPlannerOpen+"\n");
            }
            if(EditorApplication.timeSinceStartup>deadline)throw new Exception("Tempo excedido em "+Kind+" / "+(Manual?"manual":"automático")+"; posição "+map.RecoveryVehiclePosition+"; alvo "+(points.Count>0?points.Peek().point.ToString():"fim")+"; entregas "+DM.GetCompletedDeliveries()+"; "+DM.OperationNotice);
            if(!triggered&&DM.HasActiveDelivery()&&map.IsMoving()&&Vector2.Distance(map.RecoveryVehiclePosition,start)>map.cellSize*1.5f&&EditorApplication.timeSinceStartup>=nextTrigger)
            {
                nextTrigger=EditorApplication.timeSinceStartup+.5;
                if(DM.Events.TryStartEvent(Kind))
                {
                    triggered=true;Check(map.IsMoving(),"Evento surgiu durante o trajeto: "+Kind);
                    Check(map.IncidentDetoursAvailable(),"Entregas e Centro permanecem acessíveis");
                    if(Kind!=UrbanEventKind.OptionalPickup)CheckRealLane();
                    if(Kind!=UrbanEventKind.OptionalPickup){map.routeInfoManager.SetPlannerOpen(true);Check(DM.Events.CanAdvance,"Ocorrência física mantém a liberação cronometrada durante a consulta de Rota");map.routeInfoManager.SetPlannerOpen(false);}
                    DM.Events.Roadside.Locate();screenshotAt=EditorApplication.timeSinceStartup+.4;
                }
            }
            if(triggered&&!screenshot&&EditorApplication.timeSinceStartup>=screenshotAt)
            {
                CityLandscapeReview.Capture(PresentationOnly?"Eventos-Final-"+Kind:"Trajeto-"+Kind+"-"+(Manual?"Manual":"Automatico"));screenshot=true;
                if(PresentationOnly)
                {
                    DM.Events.ClearEvent();SetKeys();scenario+=2;
                    if(scenario>=8){Finish(0);return;}stage=0;next=EditorApplication.timeSinceStartup+.2;return;
                }
                if(Kind==UrbanEventKind.OptionalPickup)
                {
                    if(!declineChecked)
                    {
                        float balance=DM.moneyManager.GetCurrentMoney();int spaces=DM.cargoManager.UsedSpaces;
                        GameObject.Find("Evento urbano").transform.Find("Recusar").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
                        Check(!DM.Events.HasActiveEvent&&DM.cargoManager.UsedSpaces==spaces&&DM.moneyManager.GetCurrentMoney()==balance,"Recusar coleta não cobra nem altera a carga");
                        declineChecked=true;DM.Events.CargoAccepted();DM.Events.EndCargo();triggered=screenshot=false;return;
                    }
                    GameObject.Find("Evento urbano").transform.Find("Aceitar").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
                    Check(DM.Events.Roadside.PickupAccepted&&DM.cargoManager.PickupSpaces==1,"Aceitar coleta reserva exatamente um espaço");
                }
                map.Navigation.LocateVehicle();
            }
            if(triggered&&DM.Events.Roadside.HasRoadBlock&&map.IsWaitingForTraffic&&Vector2.Distance(map.RecoveryVehiclePosition,DM.Events.Roadside.Position)<map.cellSize*1.3f&&!waited)
            {
                waited=true;Check(true,"Veículo aguardou antes do obstáculo sem atravessá-lo");
                CityLandscapeReview.Capture("Trajeto-"+Kind+"-Espera-"+(Manual?"Manual":"Automatico"));
            }
            if(DM.Events.Roadside.PickupCollected&&!collected)
            {collected=true;Check(DM.cargoManager.PickupSpaces==1,"Pacote recolhido durante o percurso");CityLandscapeReview.Capture("Trajeto-Coleta-Recolhida-"+(Manual?"Manual":"Automatico"));}
            if(!map.IsMoving()&&!map.RecoveryActive&&map.LogisticsPlan.OperationActive&&!map.LogisticsPlan.HasConfirmedPlan&&!GameOptions.BlocksInput)
            {
                if(++replans>3)throw new Exception("Replanejamento repetido sem saída: "+DM.OperationNotice);
                if(!map.ApplyDeliveryTour(map.routeInfoManager.TourPriorities,false,out var reason,false)||!map.LogisticsPlan.ConfirmPlan(out reason))throw new Exception("Replanejamento: "+reason);
                Check(true,"Novo percurso confirmado após a interrupção de trânsito");if(Manual)BuildWaypoints();
            }
            if(Manual)DriveManual();
            else if(!map.IsMoving()&&!map.IsAtDistributionCenter()&&map.LogisticsPlan.HasConfirmedPlan&&!GameOptions.BlocksInput)map.StartSelectedRoute();
            if(DM.GetCompletedDeliveries()>0&&!DM.HasActiveDelivery()&&map.IsAtDistributionCenter()&&!map.IsMoving())
            {
                SetKeys();Check(triggered,"Evento foi exercitado nesta operação");
                Check(DM.GetCompletedDeliveries()==1,"Coleta e incidentes não aumentam a meta de entregas");
                if(Kind==UrbanEventKind.OptionalPickup)
                {
                    Check(collected&&DM.Events.Roadside.LastPickupReward==25,"Bônus de R$ 25 creditado no retorno real ao Centro");
                    float balance=DM.moneyManager.GetCurrentMoney();DM.Events.Roadside.ReturnedToCenter();Check(balance==DM.moneyManager.GetCurrentMoney(),"Retornar novamente não duplica o bônus");
                }
                else Check(waited,"Condução aguardou e retomou após a liberação da via");
                Check(!DM.Events.HasActiveEvent&&DM.cargoManager.PickupSpaces==0&&map.Traffic.Simulation.RoadObstacles.Count==0,"Retorno sem bloqueios ou espaço reservado residual");
                CityLandscapeReview.Capture("Trajeto-"+Kind+"-Centro-"+(Manual?"Manual":"Automatico"));
                File.AppendAllText(Log,"OPERAÇÃO CONCLUÍDA "+Kind+" / "+(Manual?"manual":"automático")+"\n");
                attempt=0;scenario+=AutomaticOnly?2:1;if(scenario>=8){Finish(0);return;}stage=0;next=EditorApplication.timeSinceStartup+.2;
            }
        }
        catch(Exception error){File.AppendAllText(Log,"FAIL "+error+"\n");CityLandscapeReview.Capture("Trajeto-Falha-Diagnostico");Debug.LogException(error);Finish(1);}
    }
    static void Retry(string reason)
    {if(++attempt>5)throw new Exception("Não foi possível preparar o cenário: "+reason);File.AppendAllText(Log,"Nova semente: "+reason+"\n");stage=0;next=EditorApplication.timeSinceStartup+.1;}
    static void CheckRealLane()
    {
        var site=DM.Events.Roadside;float cell=DM.gridManager.cellSize;var sim=DM.gridManager.Traffic.Simulation;
        Vector2 own=site.Position+TrafficRoadNetwork.RightLane(site.Heading,cell);
        Vector2 opposite=site.Position+TrafficRoadNetwork.RightLane(-site.Heading,cell);
        Check(sim.ObstacleBlocksStep(own-site.Heading*cell*.56f,site.Heading*cell*.1f),"Mão afetada bloqueia o avanço do veículo");
        bool blocked=sim.ObstacleBlocksStep(opposite+site.Heading*cell*.56f,-site.Heading*cell*.1f);
        Check(blocked==(Kind==UrbanEventKind.EmergencyWorks),"Sentido contrário "+(blocked?"fechado apenas na obra":"permanece livre"));
    }
    static void BuildWaypoints()
    {
        points.Clear();var grid=DM.gridManager;var path=new List<GridCell>(grid.PlannedRoute);
        var motions=(IList)typeof(GridManager).GetMethod("BuildRouteMotions",Private).Invoke(grid,new object[]{grid.VehicleCell,path,true});
        for(int i=0;i<motions.Count;i++)
        {
            var positions=(List<Vector2>)motions[i].GetType().GetField("Points").GetValue(motions[i]);
            for(int p=0;p<positions.Count;p++)
            {
                bool last=p==positions.Count-1;
                if(!last&&p%3!=0)continue;
                bool serves=(bool)typeof(GridManager).GetMethod("ServesOnPath",Private).Invoke(grid,new object[]{grid.VehicleCell,path,i});
                points.Enqueue((positions[p],last&&serves&&path[i].DeliveryAddressLot!=null&&grid.GetPendingDestinations().Contains(path[i])));
            }
        }
    }
    static void DriveManual()
    {
        var grid=DM.gridManager;if(grid.IsConfirmingDelivery||GameOptions.BlocksInput){SetKeys();return;}
        if((bool)typeof(ManualVehicleController).GetField("releaseRequired",Private).GetValue(grid.ManualDriver)){SetKeys();return;}
        if(points.Count==0){SetKeys();return;}
        float tolerance=grid.cellSize*.085f;
        for(int i=0;i<12&&points.Count>0;i++)
        {
            var target=points.Peek();Vector2 offset=target.point-grid.RecoveryVehiclePosition;
            if(target.stop&&(offset.magnitude<tolerance||grid.CanHandOverDelivery))
            {
                SetKeys();if(grid.CanHandOverDelivery){SetKeys(Key.Space);points.Dequeue();}return;
            }
            if(offset.magnitude<=tolerance){points.Dequeue();continue;}
            if(grid.IsWaitingForTraffic&&held.Length>0){SetKeys();return;}
            Vector2 heading=Mathf.Abs(offset.x)>Mathf.Abs(offset.y)?new Vector2(Mathf.Sign(offset.x),0):new Vector2(0,Mathf.Sign(offset.y));
            if(grid.Traffic!=null&&grid.Traffic.BlockManualCollision(grid.RecoveryVehiclePosition,heading*grid.cellSize*.25f,0,out _,false)){SetKeys();return;}
            var simulation=grid.Traffic!=null?grid.Traffic.Simulation:null;
            if(simulation!=null)foreach(var node in simulation.Network.Nodes)
            {
                if(!node.IsIntersection)continue;var toNode=node.Position-grid.RecoveryVehiclePosition;
                float ahead=Vector2.Dot(toNode,heading),side=Mathf.Abs(toNode.x*heading.y-toNode.y*heading.x);
                if(ahead<grid.cellSize*.80f||ahead>grid.cellSize*1.12f||side>grid.cellSize*.4f)continue;
                if(simulation.SignalAt(node.Id,heading)!=TrafficSignalAspect.Green){SetKeys();return;}
            }
            var keys=new List<Key>(2);
            if(Mathf.Abs(offset.x)>tolerance*.55f)keys.Add(offset.x>0?Key.D:Key.A);
            if(Mathf.Abs(offset.y)>tolerance*.55f)keys.Add(offset.y>0?Key.W:Key.S);
            SetKeys(keys.ToArray());return;
        }
    }
    static void SetupKeyboard()
    {
        background=InputSystem.settings.backgroundBehavior;inputBehavior=InputSystem.settings.editorInputBehaviorInPlayMode;
        InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
        InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        keyboard=InputSystem.AddDevice<Keyboard>();Application.runInBackground=true;
    }
    static void SetKeys(params Key[] keys)
    {
        if(keyboard==null)return;keyboard.MakeCurrent();
        bool same=held.Length==keys.Length;for(int i=0;same&&i<keys.Length;i++)same=held[i]==keys[i];
        if(same)return;held=keys;InputSystem.QueueStateEvent(keyboard,new KeyboardState(keys));
    }
    static void ModelChecks()
    {
        File.AppendAllLines(Log,ManualCrosswalkPriorityChecks.RunChecks());
        var network=TrafficRoadNetwork.Build(3,13,100,(r,c)=>r==1?(c==0||c==12?GridCell.CellType.TrafficAccess:GridCell.CellType.Road):GridCell.CellType.Empty);
        var sim=new TrafficSimulation(new TrafficSettings(),551);sim.Rebuild(network,true);sim.SignalsEnabled=false;
        Vector2 lane=TrafficRoadNetwork.RightLane(Vector2.right,100);var obstacles=new[]{new RoadObstacle(lane,Vector2.right)};sim.SetRoadObstacles(obstacles);
        var path=new TrafficDeliveryPath(new List<Vector2>{lane+Vector2.left*400,lane+Vector2.right*400},network);sim.BeginDeliveryPath(path);
        float progress=0;bool waiting=false;for(int i=0;i<400;i++)progress+=sim.AdvanceDelivery(progress,180,.025f,.18f,out waiting);
        Check(waiting&&progress<350,"Automático freia antes do obstáculo estacionário");
        var other=new TrafficDeliveryPath(new List<Vector2>{-lane+Vector2.right*400,-lane+Vector2.left*400},network);sim.BeginDeliveryPath(other);
        float opposite=0;for(int i=0;i<400;i++)opposite+=sim.AdvanceDelivery(opposite,180,.025f,.18f,out _);
        Check(opposite>800,"Fluxo contrário atravessa a mesma célula sem bloqueio");
        Check(sim.ObstacleBlocksStep(lane+Vector2.left*56,Vector2.right*10),"Manual respeita o limite físico do obstáculo");
        Check(!sim.ObstacleBlocksStep(-lane+Vector2.right*56,Vector2.left*10),"Manual passa no sentido contrário livre");
        sim.SetRoadObstacles(null);Check(!sim.ObstacleBlocksStep(lane+Vector2.left*56,Vector2.right*10),"Remover a ocorrência libera a colisão temporária");
    }
    static void Finish(int code)
    {
        SetKeys();if(keyboard!=null){InputSystem.RemoveDevice(keyboard);keyboard=null;InputSystem.settings.backgroundBehavior=background;InputSystem.settings.editorInputBehaviorInPlayMode=inputBehavior;}
        if(SessionState.GetBool(SessionKey+"HasMode",true))PlayerPrefs.SetInt("UrbanLink.ManualDriving",SessionState.GetInt(SessionKey+"Mode",1));else PlayerPrefs.DeleteKey("UrbanLink.ManualDriving");
        GamePreferences.ReducedEffects=SessionState.GetBool(SessionKey+"Effects",false);PlayerPrefs.Save();Time.timeScale=1;
        SessionState.SetBool(SessionKey,false);EditorApplication.update-=Tick;File.AppendAllText(Log,"RESULTADO "+(code==0?"PASS":"FAIL")+"\n");
        EditorSceneManager.playModeStartScene=AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/MainMenu.unity");EditorApplication.Exit(code);
    }
}
