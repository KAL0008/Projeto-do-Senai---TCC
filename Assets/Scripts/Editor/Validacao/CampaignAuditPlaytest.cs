using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

// Full campaign runs plus the four manual deliveries of phase one.
// Saved progress and records are restored on success or failure.
public static class CampaignAuditPlaytest
{
    const string SessionKey="UrbanLink.CampaignAudit";
    const BindingFlags Private=BindingFlags.Static|BindingFlags.NonPublic;
    static bool ManualOnly=>Array.IndexOf(Environment.GetCommandLineArgs(),"-urbanlinkCampaignManualOnly")>=0;
    static string Log=>Path.Combine(Path.GetTempPath(),ManualOnly?"UrbanLinkManualFinal.txt":"UrbanLinkCampaignAudit.txt");
    static string Backup=>Path.Combine(Path.GetTempPath(),"UrbanLinkCampaignAuditPrefs.json");
    [Serializable]sealed class Pref{public string key,value;public bool exists,isInt;}
    [Serializable]sealed class Prefs{public List<Pref> items=new List<Pref>();}
    static int run,stage,returns,priorCount,serviceTrip;
    static double next,deadline,trace;
    static bool loadActive,servicedBeforeCargo;
    static DeliveryManager DM=>Object.FindAnyObjectByType<DeliveryManager>();
    static bool Manual=>run==0;
    static int Phase=>run<2?1:run;
    static void CallDriver(string method,params object[] args)=>typeof(RoadsidePlaytest).GetMethod(method,Private).Invoke(null,args);
    static void Check(bool value,string text){if(!value)throw new Exception(text);File.AppendAllText(Log,"PASS "+text+"\n");}
    [InitializeOnLoadMethod]static void Register(){if(SessionState.GetBool(SessionKey,false)){run=SessionState.GetInt(SessionKey+"StartRun",0);EditorApplication.update+=Tick;}}
    public static void Run()
    {
        var args=Environment.GetCommandLineArgs();int start=Array.IndexOf(args,"-urbanlinkCampaignStartRun");
        if(Array.IndexOf(args,"-urbanlinkRestoreAuditPrefs")>=0)RestorePrefs();
        if(start>=0&&start+1<args.Length)int.TryParse(args[start+1],out run);
        SessionState.SetInt(SessionKey+"StartRun",run);
        SavePrefs();if(run==0)File.WriteAllText(Log,"Campanha ponta a ponta — manual Fase 1 e automático Fases 1 a 5\n");else File.AppendAllText(Log,"RETOMADA fase "+Phase+"\n");
        EditorSceneManager.playModeStartScene=AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/Game.unity");
        EditorSceneManager.OpenScene("Assets/Scenes/Game.unity");SessionState.SetBool(SessionKey,true);Register();EditorApplication.isPlaying=true;
    }
    static void SavePrefs()
    {
        var saved=new Prefs();
        void Save(string key,bool integer)=>saved.items.Add(new Pref{key=key,exists=PlayerPrefs.HasKey(key),isInt=integer,value=integer?PlayerPrefs.GetInt(key).ToString():PlayerPrefs.GetString(key,"")});
        foreach(var key in new[]{"UrbanLinkFlow.UnlockedPhase","UrbanLinkFlow.CompletedPhase","UrbanLinkFlow.LastPlayedPhase","UrbanLink.ManualDriving","UrbanLink.ManualPractice.Completed.v1"})Save(key,true);
        Save("UrbanLinkFlow.Progress.v1",false);Save("UrbanLinkFlow.Progress.v1.Backup",false);
        for(int i=1;i<=5;i++){Save("UrbanLinkFlow.BestStars.Phase"+i,true);Save("UrbanLinkFlow.BestAttempt.Phase"+i,false);Save("UrbanLinkFlow.BestAttempt.Phase"+i+".Backup",false);}
        File.WriteAllText(Backup,JsonUtility.ToJson(saved,true));
        PlayerPrefs.SetInt("UrbanLinkFlow.UnlockedPhase",5);PlayerPrefs.Save();
    }
    static void Tick()
    {
        if(!EditorApplication.isPlaying||Time.realtimeSinceStartup<3||EditorApplication.timeSinceStartup<next)return;
        try
        {
            if(stage==0)
            {
                if(run==0)CallDriver("SetupKeyboard");
                CallDriver("SetKeys",new object[]{Array.Empty<Key>()});Time.timeScale=1;returns=0;loadActive=false;serviceTrip=0;servicedBeforeCargo=false;
                typeof(PhaseProgress).GetField("selectedPhase",Private).SetValue(null,Phase);
                UnityEngine.Random.InitState(33031+run);SceneManager.LoadScene("Game");stage=1;next=EditorApplication.timeSinceStartup+2;return;
            }
            if(stage==1)
            {
                OperationArchive.ReviewFolder=Path.Combine(Path.GetTempPath(),"UrbanLinkAuditOperations");
                DM.GetComponent<PhaseCoach>().enabled=false;DM.StartGame();DM.gridManager.ManualDriver.SetDrivingMode(Manual);
                Check(DM.FaseAtual==Phase&&DM.gridManager.ManualDriver.ManualEnabled==Manual,"Fase "+Phase+" / "+(Manual?"manual":"automático")+" carregada");
                deadline=EditorApplication.timeSinceStartup+900;stage=2;
            }
            var grid=DM.gridManager;
            if(EditorApplication.timeSinceStartup>deadline)throw new Exception("Tempo excedido na fase "+Phase+" / "+(Manual?"manual":"automático")+" em "+grid.RecoveryVehiclePosition+"; "+DM.OperationNotice);
            if(EditorApplication.timeSinceStartup>trace){trace=EditorApplication.timeSinceStartup+30;File.AppendAllText(Log,"ESTADO Fase "+Phase+" / "+(Manual?"manual":"automático")+" entregas="+DM.GetCompletedDeliveries()+" retornos="+returns+" posição="+grid.RecoveryVehiclePosition+"\n");}
            if(OperationReportView.BlocksInput)
            {var report=Object.FindAnyObjectByType<OperationReportView>();if(report!=null)report.Close();next=EditorApplication.timeSinceStartup+.1;return;}
            if(loadActive&&!DM.HasActiveDelivery()&&grid.IsAtDistributionCenter()&&!grid.IsMoving())
            {
                CallDriver("SetKeys",new object[]{Array.Empty<Key>()});returns++;loadActive=false;
                Check(DM.GetCompletedDeliveries()>priorCount,"Fase "+Phase+": retorno "+returns+" ao Centro após "+DM.GetCompletedDeliveries()+" entregas reais");
                if(Phase<=2)Check(grid.maintenanceManager.GetCurrentCondition()==100,"Etapa introdutória não acumula desgaste oculto");
                if(DM.IsPhaseCompleted())
                {
                    Check(DM.GetCompletedDeliveries()==DM.GetDeliveriesToFinish(),"Meta completa da fase "+Phase);
                    if(Phase==1&&Manual)Check(returns==4,"Quatro entregas manuais e quatro retornos na Fase 1");
                    File.AppendAllText(Log,"FASE CONCLUÍDA "+Phase+" / "+(Manual?"manual":"automático")+" estrelas="+DM.Learning.GetCurrentStars()+"\n");
                    CityLandscapeReview.Capture("Auditoria-Fase-"+Phase+"-"+(Manual?"Manual":"Automatico")+"-Concluida");
                    if(++run>=6||ManualOnly){Finish(0);return;}stage=0;next=EditorApplication.timeSinceStartup+.3;return;
                }
                next=EditorApplication.timeSinceStartup+.2;return;
            }
            if(serviceTrip>0)
            {
                if(grid.IsMoving())return;
                if(serviceTrip==1&&grid.IsAtWorkshop())
                {
                    Check(grid.maintenanceManager.CanPerformMaintenanceNow(),"Atendimento disponível na Oficina");
                    grid.maintenanceManager.PerformMaintenance();Check(grid.maintenanceManager.GetCurrentCondition()==100,"Manutenção contratada restaura o veículo");
                    grid.SelectCell(grid.DistributionCenter);grid.routeInfoManager.SetPlannerOpen(false);grid.StartSelectedRoute();serviceTrip=2;return;
                }
                if(serviceTrip==2&&grid.IsAtDistributionCenter()){serviceTrip=0;servicedBeforeCargo=true;Check(true,"Retorno ao Centro após visita real à Oficina");return;}
                grid.SelectCell(serviceTrip==1?grid.TrainingService(true):grid.DistributionCenter);grid.routeInfoManager.SetPlannerOpen(false);grid.StartSelectedRoute();return;
            }
            if(!loadActive)
            {
                if(!DM.CanTakeOrder())return;
                if(Phase>=3&&!servicedBeforeCargo&&grid.maintenanceManager.GetCurrentCondition()<75)
                {
                    grid.SelectCell(grid.TrainingService(true));grid.routeInfoManager.SetPlannerOpen(false);grid.StartSelectedRoute();
                    Check(grid.IsMoving(),"Viagem à Oficina iniciada antes de faltar reserva");serviceTrip=1;return;
                }
                DM.TakeOrder();int best=-1,bestCount=0;
                for(int i=0;i<3;i++){DM.SelectOrderOffer(i);int count=DM.cargoManager.PlannedOrderCount;if(DM.CanAcceptOrderOffer()&&(!Manual||count==1)&&count>bestCount){best=i;bestCount=count;}}
                if(best<0)throw new Exception("Sem carga compatível na fase "+Phase);DM.SelectOrderOffer(best);
                DM.TakeOrder();servicedBeforeCargo=false;Check(DM.HasActiveDelivery(),"Carga aceita para operação "+(returns+1));
                if(!grid.ApplyDeliveryTour(grid.routeInfoManager.TourPriorities,false,out var error,false)||!grid.LogisticsPlan.ConfirmPlan(out error))throw new Exception("Falha no planejamento: "+error);
                priorCount=DM.GetCompletedDeliveries();loadActive=true;
                if(Manual)CallDriver("BuildWaypoints");else grid.StartSelectedRoute();
                return;
            }
            if(DM.Events!=null&&DM.Events.Roadside.PickupOffered)DM.Events.Roadside.DeclinePickup();
            if(!grid.IsMoving()&&!grid.RecoveryActive&&grid.LogisticsPlan.OperationActive&&!grid.LogisticsPlan.HasConfirmedPlan&&!GameOptions.BlocksInput)
            {
                if(!grid.ApplyDeliveryTour(grid.routeInfoManager.TourPriorities,false,out var reason,false)||!grid.LogisticsPlan.ConfirmPlan(out reason))throw new Exception("Replanejamento: "+reason);
                Check(true,"Percurso revisado após interrupção real do trânsito");if(Manual)CallDriver("BuildWaypoints");
            }
            if(Manual)
            {
                if(!WaitForSignal())CallDriver("DriveManual");
            }
            else if(!grid.IsMoving()&&grid.LogisticsPlan.HasConfirmedPlan&&!GameOptions.BlocksInput)grid.StartSelectedRoute();
        }
        catch(Exception error){File.AppendAllText(Log,"FAIL "+error+"\n");Debug.LogException(error);Finish(1);}
    }
    static bool WaitForSignal()
    {
        var queue=typeof(RoadsidePlaytest).GetField("points",Private).GetValue(null) as Queue<(Vector2 point,bool stop)>;
        if(queue==null||queue.Count==0)return false;
        var grid=DM.gridManager;var delta=queue.Peek().point-grid.RecoveryVehiclePosition;
        Vector2 heading=Mathf.Abs(delta.x)>Mathf.Abs(delta.y)?new Vector2(Mathf.Sign(delta.x),0):new Vector2(0,Mathf.Sign(delta.y));
        var sim=grid.Traffic.Simulation;if(sim==null)return false;
        foreach(var node in sim.Network.Nodes)
        {
            if(!node.IsIntersection)continue;var offset=node.Position-grid.RecoveryVehiclePosition;
            float ahead=Vector2.Dot(offset,heading),side=Mathf.Abs(offset.x*heading.y-offset.y*heading.x);
            if(ahead<grid.cellSize*.80f||ahead>grid.cellSize*1.12f||side>grid.cellSize*.4f)continue;
            if(sim.SignalAt(node.Id,heading)!=TrafficSignalAspect.Green){CallDriver("SetKeys",new object[]{Array.Empty<Key>()});return true;}
        }
        return false;
    }
    static void Finish(int code)
    {
        CallDriver("SetKeys",new object[]{Array.Empty<Key>()});
        var driver=typeof(RoadsidePlaytest);var k=driver.GetField("keyboard",Private).GetValue(null) as Keyboard;
        if(k!=null){InputSystem.RemoveDevice(k);driver.GetField("keyboard",Private).SetValue(null,null);
            InputSystem.settings.backgroundBehavior=(InputSettings.BackgroundBehavior)driver.GetField("background",Private).GetValue(null);
            InputSystem.settings.editorInputBehaviorInPlayMode=(InputSettings.EditorInputBehaviorInPlayMode)driver.GetField("inputBehavior",Private).GetValue(null);}
        RestorePrefs();
        PlayerPrefs.Save();SessionState.SetBool(SessionKey,false);EditorApplication.update-=Tick;File.AppendAllText(Log,"RESULTADO "+(code==0?"PASS":"FAIL")+"\n");
        EditorSceneManager.playModeStartScene=AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/MainMenu.unity");EditorApplication.Exit(code);
    }
    static void RestorePrefs()
    {
        if(File.Exists(Backup))foreach(var p in JsonUtility.FromJson<Prefs>(File.ReadAllText(Backup)).items)
        {if(!p.exists)PlayerPrefs.DeleteKey(p.key);else if(p.isInt)PlayerPrefs.SetInt(p.key,int.Parse(p.value));else PlayerPrefs.SetString(p.key,p.value);}
        PlayerPrefs.Save();
    }
}
