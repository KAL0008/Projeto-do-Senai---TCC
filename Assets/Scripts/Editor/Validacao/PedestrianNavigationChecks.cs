using System;using System.Collections.Generic;using UnityEngine;
public static class PedestrianNavigationChecks
{
 public static List<string> RunChecks()
 {
  var results=new List<string>();void Check(bool value,string message){if(!value)throw new Exception(message);results.Add("PASS "+message);}
  const int rows=11,columns=11;const float cell=70;
  bool Road(int r,int c)=>r>=0&&c>=0&&r<rows&&c<columns&&(r==1||r==5||r==9||c==1||c==5||c==9);
  bool Land(int r,int c)=>r>=0&&c>=0&&r<rows&&c<columns&&!Road(r,c);
  var traffic=TrafficRoadNetwork.Build(rows,columns,cell,(r,c)=>Road(r,c)?(r==0||c==0||r==rows-1||c==columns-1?GridCell.CellType.TrafficAccess:GridCell.CellType.Road):GridCell.CellType.Empty);
  var graph=PedestrianNetwork.Build(rows,columns,cell,Land,Road,traffic);var path=new List<int>();
  Check(graph.Nodes.Count>0&&graph.CrossingCount>0,"Rede conectada possui calçadas e travessias");
  bool horizontal=false,vertical=false;foreach(var e in graph.Edges)if(e.Intersection<0&&!e.Blocked){Vector2 d=graph.Nodes[e.A].Position-graph.Nodes[e.B].Position;horizontal|=Mathf.Abs(d.x)>cell*.3f;vertical|=Mathf.Abs(d.y)>cell*.3f;Check(graph.WalkableSegment(graph.Nodes[e.A].Position,graph.Nodes[e.B].Position),"Trajeto seguro dentro da largura útil "+e.A+"-"+e.B);}
  Check(horizontal&&vertical,"Calçadas horizontais e verticais");
  traffic.TryGetNode(5,5,out var junction);
  foreach (var approach in new[]{Vector2.up,Vector2.right,Vector2.down,Vector2.left})
  {
      Vector2 right=new Vector2(approach.y,-approach.x);
      Vector2 post=PedestrianNetwork.SignalFoot(junction.Position,approach,cell);
      Vector2 corner=junction.Position+(right-approach)*cell*.5f;
      float lateral=Vector2.Dot(post-junction.Position,right)/cell;
      Check(lateral-.030f>PedestrianNetwork.AsphaltEdge&&lateral<PedestrianNetwork.SidewalkCenter&&graph.SafePoint(corner),
          "Semáforo recuado da fachada e nó da calçada livre em "+approach);
  }
  Check(PedestrianNetwork.SidewalkWidth/2>PedestrianNetwork.FootRadius+PedestrianNetwork.SafetyMargin+.045f,"Faixa considera raio dos pés e margem de segurança");
  int a=graph.Nearest(new Vector2(-3,-3.5f)*cell),b=graph.Nearest(new Vector2(-.5f,-1)*cell);
  Check(graph.FindPath(a,b,path,false),"Curva de 90 graus contorna o quarteirão sem entrar no lote");
  bool turn=false;for(int i=2;i<path.Count;i++){Vector2 d1=(graph.Nodes[path[i-1]].Position-graph.Nodes[path[i-2]].Position).normalized,d2=(graph.Nodes[path[i]].Position-graph.Nodes[path[i-1]].Position).normalized;turn|=Mathf.Abs(Vector2.Dot(d1,d2))<.5f;}Check(turn,"Rota inclui esquina válida");
  var obstacle=new Rect(new Vector2(-3.05f,-3.55f)*cell,Vector2.one*cell*.10f);
  var alternate=PedestrianNetwork.Build(rows,columns,cell,Land,Road,traffic,new[]{obstacle});
  int start=alternate.Nearest(new Vector2(-3.5f,-3.5f)*cell),end=alternate.Nearest(new Vector2(-2.5f,-3.5f)*cell);
  Check(alternate.FindPath(start,end,path),"Obstáculo no passeio produz rota alternativa alcançável");
  foreach(int id in path)Check(alternate.SafePoint(alternate.Nodes[id].Position),"Rota alternativa não invade obstáculo "+id);
  Check(!graph.FindPath(-1,b,path)&&!graph.FindPath(a,graph.Nodes.Count,path),"Destinos inexistentes rejeitados sem exceção");
  var disconnected=PedestrianNetwork.Build(7,7,cell,(r,c)=>r==2&&(c==1||c==5),(r,c)=>r==1&&(c==1||c==5),null);
  Check(!disconnected.FindPath(0,disconnected.Nodes.Count-1,path),"Destino existente em componente desconectado é rejeitado");
  Check(graph.Nearest(new Vector2(-2,-2)*cell,cell*.2f)<0,"Interior de construção não é aceito como spawn");
  var isolated=PedestrianNetwork.Build(3,3,cell,(r,c)=>r==1&&c==1,(r,c)=>r==0&&c==1,null);Check(isolated.Nearest(new Vector2(10000,10000),cell)<0,"Spawn fora do mapa não é aceito");
  PedestrianNetwork.Edge crossing=null;foreach(var e in graph.Edges)if(e.Intersection>=0){crossing=e;break;}
  Check(crossing!=null,"Faixa conecta exatamente dois cantos caminháveis");
  var sim=new TrafficSimulation(new TrafficSettings{maxVehicles=8},9041){SignalsEnabled=true};sim.Rebuild(traffic,true);
  Vector2 direction=(graph.Nodes[crossing.B].Position-graph.Nodes[crossing.A].Position).normalized;
  bool granted=false;for(int i=0;i<70;i++){granted=sim.TryReservePedestrianCrossing(crossing.Intersection,crossing.Crossing,direction,4);if(granted)break;sim.Step(.05f);}
  Check(granted,"Pedido de travessia recebe intervalo seguro");
  Check(!sim.MovementAllowed(crossing.Intersection,Vector2.up,Vector2.up)&&!sim.MovementAllowed(crossing.Intersection,Vector2.right,Vector2.right),"Reserva sem geometria fecha todas as entradas por segurança");
  sim.Rebuild(traffic,false);Check(sim.PedestrianHoldsTraffic(crossing.Intersection),"Revisão da malha preserva travessia em andamento");
  for(int i=0;i<180;i++)sim.Step(.05f);Check(!sim.PedestrianHoldsTraffic(crossing.Intersection),"Reserva expira após a conclusão, sem prender o trânsito");
  var edge=graph.Link(a,graph.Nodes[a].Edges[0].Other(a));edge.Blocked=true;
  Check(graph.FindPath(a,b,path),"Conexão bloqueada pode ser evitada");
  for(int i=1;i<path.Count;i++)Check(!graph.Link(path[i-1],path[i]).Blocked,"Rota não utiliza conexão bloqueada");
  foreach(var band in graph.Bands){Check(graph.Walkable(band.a)&&graph.Walkable(band.b),"Extremos de calçada válidos inclusive nas bordas");}
  return results;
 }
}
