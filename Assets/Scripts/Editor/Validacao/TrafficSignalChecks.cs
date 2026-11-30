using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
public static class TrafficSignalChecks {
public static void RunBatch()
{
    try
    {
        var checks=TrafficSimulationChecks.RunChecks();
        checks.AddRange(RunChecks());checks.AddRange(RunDeliverySpacingChecks());
        System.IO.File.WriteAllLines(System.IO.Path.Combine(System.IO.Path.GetTempPath(),"UrbanLinkTrafficReview.txt"),checks);
        Debug.Log("TRAFFIC_REVIEW_PASS: "+checks.Count);EditorApplication.Exit(0);
    }
    catch(Exception error){Debug.LogException(error);EditorApplication.Exit(1);}
}
public static List<string> RunDeliverySpacingChecks()
{
    var checks=new List<string>();
    void Check(bool ok,string label){if(!ok)throw new Exception(label);checks.Add("PASS "+label);}
    const float cell=70;
    var network=TrafficRoadNetwork.Build(7,7,cell,(r,c)=>r==3||c==3?(r==0||c==0||r==6||c==6?GridCell.CellType.TrafficAccess:GridCell.CellType.Road):GridCell.CellType.Empty);
    var simulation=new TrafficSimulation(new TrafficSettings{intensity=0,maxVehicles=4},91);
    simulation.Rebuild(network,true);
    var path=new TrafficDeliveryPath(new[]{new Vector2(-200,-15.75f),new Vector2(200,-15.75f)},network);
    simulation.BeginDeliveryPath(path);var junction=path.Crossings[0];
    var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
    var owners=(int[])typeof(TrafficSimulation).GetField("owners",flags).GetValue(simulation);
    var car=simulation.Agents[0];car.Active=true;car.State=TrafficDrivingState.Driving;
    car.Position=new Vector2(10,15.75f);car.Heading=Vector2.left;
    car.Crossings.Add(new TrafficSimulation.Crossing{Node=junction.Node,Approach=Vector2.left,Direction=Vector2.left});
    owners[junction.Node]=car.Id;
    float stop=junction.Start-cell*(.115f+.025f);path.Sample(stop,out var pos,out var heading);simulation.SetDeliveryPose(pos,heading,true);
    Check(simulation.AdvanceDelivery(stop,105,.05f,.115f,out _)>0,"Sentido oposto em faixa separada não bloqueia a passagem reta");
    car.Crossings[0]=new TrafficSimulation.Crossing{Node=junction.Node,Approach=Vector2.left,Direction=Vector2.up};
    float conflictStep=simulation.AdvanceDelivery(stop,105,.05f,.115f,out _);
    Check(conflictStep<.001f,"Conversão conflitante continua bloqueando a passagem (avanço="+conflictStep+")");
    car.Active=false;owners[junction.Node]=-1;simulation.SignalsEnabled=true;
    Check(simulation.AdvanceDelivery(stop,105,.05f,.115f,out _)<.001f,"Nova linha de parada continua respeitando vermelho");
    simulation.SignalsEnabled=false;
    var merge=new TrafficDeliveryPath(new[]{new Vector2(-70,-70),new Vector2(-70,-15.75f),new Vector2(200,-15.75f)},network);
    simulation.BeginDeliveryPath(merge);car.Active=true;car.Speed=70;car.Position=new Vector2(-60,15.75f);car.Heading=Vector2.left;
    var conflict=typeof(TrafficSimulation).GetMethod("MergeConflicts",flags);
    Check(!(bool)conflict.Invoke(simulation,new object[]{car}),"Saída do Centro ignora tráfego da faixa oposta não cruzada");
    car.Position=new Vector2(-80,-15.75f);car.Heading=Vector2.right;
    Check((bool)conflict.Invoke(simulation,new object[]{car}),"Saída do Centro ainda cede passagem na faixa de entrada");
    return checks;
}
public static List<string> RunChecks(){var result=new List<string>();Action<bool,string> check=(b,t)=>{if(!b)throw new Exception(t);result.Add("PASS "+t);};
bool clearance=false,amber=false;for(float t=0;t<40;t+=.02f){var v=TrafficSignalCycle.Aspect(t,Vector2.up);var h=TrafficSignalCycle.Aspect(t,Vector2.right);check(!(v==TrafficSignalAspect.Green&&h==TrafficSignalAspect.Green),"Sentidos perpendiculares sem verde simultâneo");if(v==TrafficSignalAspect.Red&&h==TrafficSignalAspect.Red)clearance=true;if(v==TrafficSignalAspect.Amber||h==TrafficSignalAspect.Amber)amber=true;}
check(clearance&&amber,"Amarelo e intervalo de segurança presentes");
var network=TrafficRoadNetwork.Build(7,7,70,(r,c)=>r==3||c==3?(r==0||c==0||r==6||c==6?GridCell.CellType.TrafficAccess:GridCell.CellType.Road):GridCell.CellType.Empty);
foreach(Vector2 heading in new[]{Vector2.right,Vector2.left,Vector2.up,Vector2.down}){
var fines=new TrafficSimulation(new TrafficSettings{intensity=0},4){SignalsEnabled=true};fines.Rebuild(network,true);
if(Mathf.Abs(heading.y)>.5f)for(int i=0;i<180;i++)fines.Step(.05f);
var crossing=network.Nodes[network.Nodes.Count/2];foreach(var node in network.Nodes)if(node.IsIntersection){crossing=node;break;}
Vector2 from=crossing.Position-heading*70*.8f+TrafficRoadNetwork.RightLane(heading,70),to=from+heading*70*.08f;
check(!fines.CanDriveStep(from,to-from),"Automático continua bloqueando vermelho · "+heading);
check(fines.CanDriveStep(from,to-from,true),"Manual pode avançar vermelho · "+heading);
check(fines.RecordManualCrossing(from,from)==0,"Tentativa sem movimento não multa · "+heading);
check(fines.RecordManualCrossing(from,to)==1&&fines.RecordManualCrossing(from,to)==0,"Vermelho cobra uma vez por travessia · "+heading);
fines.RecordManualCrossing(crossing.Position+heading*140,crossing.Position+heading*141);
check(fines.RecordManualCrossing(from,to)==1,"Nova travessia após sair pode gerar nova multa · "+heading);
var lawful=new TrafficSimulation(new TrafficSettings{intensity=0},4){SignalsEnabled=true};lawful.Rebuild(network,true);
if(Mathf.Abs(heading.x)>.5f)for(int i=0;i<180;i++)lawful.Step(.05f);
check(lawful.RecordManualCrossing(from,to)==0,"Verde não multa · "+heading);
var laneNode=network.Nodes[0];foreach(var node in network.Nodes)if(node.Neighbours.Count==2&&!node.IsIntersection){Vector2 a=network.Nodes[node.Neighbours[0]].Position-node.Position;if(Mathf.Abs(Vector2.Dot(a.normalized,heading))>.99f){laneNode=node;break;}}
var wrong=new TrafficSimulation(new TrafficSettings{intensity=0},4);wrong.Rebuild(network,true);int total=0;Vector2 pos=laneNode.Position-heading*70*.4f-TrafficRoadNetwork.RightLane(heading,70);
for(int i=0;i<70;i++){Vector2 next=pos+heading*70*.01f;if(wrong.RecordManualWrongWay(pos,next))total++;pos=next;}
check(total==1,"Contramão cobra só uma vez no trecho · "+heading);
var correct=new TrafficSimulation(new TrafficSettings{intensity=0},4);correct.Rebuild(network,true);total=0;pos=laneNode.Position-heading*70*.4f+TrafficRoadNetwork.RightLane(heading,70);
for(int i=0;i<70;i++){Vector2 next=pos+heading*70*.01f;if(correct.RecordManualWrongWay(pos,next))total++;pos=next;}
check(total==0,"Faixa correta não multa · "+heading);
}
var settings=new TrafficSettings{maxVehicles=16,intensity=1};var sim=new TrafficSimulation(settings,27){SignalsEnabled=true};sim.Rebuild(network,true);int redWait=0;bool ranRed=false;
for(int t=0;t<2400;t++){var old=new Dictionary<int,float>();foreach(var car in sim.Agents)if(car.Active)old[car.Id]=car.Progress;sim.Step(settings.simulationStep);foreach(var car in sim.Agents)if(car.Active&&car.NextCrossing<car.Crossings.Count){var cross=car.Crossings[car.NextCrossing];float line=cross.Start-network.CellSize*.23f;if(sim.SignalAt(cross.Node,cross.Approach)!=TrafficSignalAspect.Green&&Mathf.Abs(car.Progress-line)<1&&car.Speed<1)redWait++;if(old.TryGetValue(car.Id,out var prev)&&prev<line-.8f&&car.Progress>line+.8f&&sim.SignalAt(cross.Node,cross.Approach)==TrafficSignalAspect.Red)ranRed=true;}}
check(redWait>0&&!ranRed,"NPCs aguardam antes da faixa e não avançam no vermelho (paradas="+redWait+", avanço="+ranRed+", saídas="+sim.Exited+")");check(sim.Exited>3,"O fluxo volta a andar após abrir o sinal");
settings.intensity=0;for(int t=0;t<6000;t++)sim.Step(settings.simulationStep);check(sim.ActiveCount==0,"Filas escoam sem remover carros no cruzamento");
var manual=new TrafficSimulation(new TrafficSettings{intensity=0},2){SignalsEnabled=true};manual.Rebuild(network,true);var center=network.Nodes[network.Nodes.Count/2];foreach(var node in network.Nodes)if(node.IsIntersection){center=node;break;}
check(!manual.CanDriveStep(center.Position+Vector2.left*70*.8f,Vector2.right*70*.06f),"Condução manual para no vermelho");check(manual.CanDriveStep(center.Position+Vector2.down*70*.8f,Vector2.up*70*.06f),"Condução manual passa no verde");
var auto=new TrafficSimulation(new TrafficSettings{intensity=0},9){SignalsEnabled=true};auto.Rebuild(network,true);
var path=new TrafficDeliveryPath(new[]{new Vector2(-200,-15.75f),new Vector2(200,-15.75f)},network);auto.BeginDeliveryPath(path);check(auto.EstimateDeliveryQueueDelay(path,140)>0,"Prévia inclui vermelho mesmo sem carros na rua");float progress=0;bool waited=false;
for(int i=0;i<700&&progress<path.Length;i++){progress+=Mathf.Min(path.Length-progress,auto.AdvanceDelivery(progress,140,.05f,.24f,out bool waiting));waited|=waiting;path.Sample(progress,out var position,out var heading);auto.SetDeliveryPose(position,heading,true);auto.Step(.05f);}
check(waited&&progress>=path.Length-.01f,"Rota automática aguarda o semáforo e termina após abrir");
foreach(float step in new[]{.02f,.025f,.05f,.1f}){
var flow=new TrafficSimulation(new TrafficSettings{maxVehicles=12,intensity=.5f},31){SignalsEnabled=true};flow.Rebuild(network,true);for(int i=0;i<Mathf.CeilToInt(100/step);i++)flow.Step(step);
check(flow.Exited>3,"Trânsito mantém aceleração e saídas com intervalo "+step);}
foreach(int seed in new[]{7,42,99}){
var stress=new TrafficSimulation(new TrafficSettings{maxVehicles=24,intensity=1.5f},seed){SignalsEnabled=true};stress.Rebuild(network,true);bool overlap=false;
for(int i=0;i<2400;i++){stress.Step(.05f);foreach(var a in stress.Agents)if(a.Active)foreach(var b in stress.Agents)if(b.Active&&b.Id>a.Id&&Vector2.Distance(a.Position,b.Position)<network.CellSize*.14f)overlap=true;}
check(!overlap&&stress.Exited>3,"Cruzamento sinalizado mantém fluxo sem sobreposição · semente "+seed);}
for(int orientation=0;orientation<4;orientation++){
var busy=new TrafficSimulation(new TrafficSettings{maxVehicles=24,intensity=1.4f},47+orientation){SignalsEnabled=true};busy.Rebuild(network,true);for(int i=0;i<350;i++)busy.Step(.05f);
Vector2 incoming=Quaternion.Euler(0,0,orientation*90)*Vector2.right;Vector2 offset=TrafficRoadNetwork.RightLane(incoming,70),turnCenter=-incoming*140;
var points=new List<Vector2>{-incoming*350+offset,turnCenter+offset};float gate=210-70*.18f;
for(int i=1;i<=32;i++){float angle=Mathf.PI*i/32;points.Add(turnCenter+offset*Mathf.Cos(angle)+incoming*offset.magnitude*Mathf.Sin(angle));}points.Add(-incoming*350-offset);
var turningPath=new TrafficDeliveryPath(points,network);busy.BeginDeliveryPath(turningPath);float distance=0;bool reserved=false;
for(int i=0;i<3000&&distance<turningPath.Length;i++){
if(distance>=gate-.001f&&!reserved)reserved=busy.TryReserveDeliveryTurn(turnCenter,incoming,1.8f);
float move=reserved||distance<gate?busy.AdvanceDelivery(distance,147,.05f,.16f,out _):0;if(!reserved)move=Mathf.Min(move,Mathf.Max(0,gate-distance));distance+=Mathf.Min(move,turningPath.Length-distance);
turningPath.Sample(distance,out var pos,out var heading);busy.SetDeliveryPose(pos,heading,true);busy.Step(.05f);
}
check(distance>=turningPath.Length-.01f,"Manobra de retorno recebe passagem no trânsito sinalizado · orientação "+orientation);busy.EndDeliveryTurn();busy.EndDeliveryPath();}
var parked=new TrafficSimulation(new TrafficSettings{intensity=0},51){SignalsEnabled=true};parked.Rebuild(network,true);
var waitingPosition=center.Position+Vector2.down*70*.8f;check(parked.CanDriveStep(waitingPosition,Vector2.up*70*.06f),"Entrada manual reserva passagem no verde");waitingPosition+=Vector2.up*70*.06f;parked.SetDeliveryPose(waitingPosition,Vector2.up,true);parked.SetDeliveryPose(waitingPosition,Vector2.up,true);check(parked.ReservedIntersections==0,"Parar antes da faixa não bloqueia permanentemente o cruzamento");
var queueSettings=new TrafficSettings{maxVehicles=8,intensity=.6f};var queue=new TrafficSimulation(queueSettings,19){SignalsEnabled=true};queue.Rebuild(network,true);for(int i=0;i<100;i++)queue.Step(.05f);
var leader=System.Linq.Enumerable.First(queue.Agents,a=>a.Active&&a.Crossings.Count>0);foreach(var a in queue.Agents)if(a!=leader)a.Active=false;queueSettings.intensity=0;
var stop=leader.Crossings[0];leader.NextCrossing=0;leader.Progress=stop.Start-70*.23f;leader.PreviousProgress=leader.Progress;leader.SampleIndex=0;while(leader.SampleIndex+1<leader.Samples.Count-1&&leader.Samples[leader.SampleIndex+1].Distance<leader.Progress)leader.SampleIndex++;var reservations=(int[])typeof(TrafficSimulation).GetField("owners",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).GetValue(queue);for(int i=0;i<reservations.Length;i++)reservations[i]=-1;TrafficSimulation.RenderPose(leader,1,out var leaderPos,out var leaderHeading);leader.Position=leader.PreviousPosition=leaderPos;leader.Heading=leaderHeading;leader.Speed=0;leader.RequestTime=100;
var privateFields=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;typeof(TrafficSimulation).GetField("elapsed",privateFields).SetValue(queue,Mathf.Abs(stop.Approach.x)>.5f?9f:1f);
var queuedPath=(TrafficDeliveryPath)typeof(TrafficSimulation.Agent).GetField("FollowingPath",privateFields).GetValue(leader);queue.BeginDeliveryPath(queuedPath);float queuedProgress=leader.Progress-70*.6f;queuedPath.Sample(queuedProgress,out var queuedPosition,out var queuedHeading);queue.SetDeliveryPose(queuedPosition,queuedHeading,true);typeof(TrafficSimulation).GetField("deliveryRequestTime",privateFields).SetValue(queue,0f);float before=leader.Progress;
for(int i=0;i<45;i++){queuedProgress+=queue.AdvanceDelivery(queuedProgress,147,.05f,.16f,out _);queuedPath.Sample(queuedProgress,out queuedPosition,out queuedHeading);queue.SetDeliveryPose(queuedPosition,queuedHeading,true);queue.Step(.05f);}
check(leader.Progress>before+70*.5f,"Entrega atrás da fila não impede o carro da frente de cruzar · "+leader.Progress+" / "+before+" / "+stop.Approach);
var loop=new TrafficDeliveryPath(new[]{new Vector2(-200,-15.75f),new Vector2(140,-15.75f),new Vector2(140,15.75f),new Vector2(-200,15.75f)},network);
check(loop.Crossings.Count==2&&loop.Crossings[0].End<loop.Crossings[1].Start,"Duas visitas ao mesmo cruzamento têm reservas separadas");
var looping=new TrafficSimulation(new TrafficSettings{maxVehicles=12,intensity=.5f},83){SignalsEnabled=true};looping.Rebuild(network,true);for(int i=0;i<120;i++)looping.Step(.05f);looping.BeginDeliveryPath(loop);float done=0;
for(int i=0;i<3000&&done<loop.Length;i++){done+=Mathf.Min(loop.Length-done,looping.AdvanceDelivery(done,147,.05f,.16f,out _));loop.Sample(done,out var p,out var h);looping.SetDeliveryPose(p,h,true);looping.Step(.05f);}
check(done>=loop.Length-.01f,"Rota com ida e volta pelo mesmo cruzamento termina com trânsito");
result.RemoveAll(s=>s=="PASS Sentidos perpendiculares sem verde simultâneo");result.Insert(0,"PASS Ciclo completo sem verdes conflitantes");return result;}
}





