using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

public static class CityStabilityChecks
{
    public static List<string> RunChecks()
    {
        var results=new List<string>();
        void Check(bool value,string message){if(!value)throw new Exception(message);results.Add("PASS "+message);}
        const float step=.05f;
        foreach(int fps in new[]{60,30,15,5})
        {
            var budget=new CitySimulationBudget();double supplied=0;
            for(int frame=0;frame<fps*10;frame++)
            {float dt=1f/fps;supplied+=dt;budget.Add(dt);for(int i=0;i<8&&budget.Consume(step);i++){} }
            Check(Math.Abs(budget.ProcessedSeconds+budget.PendingSeconds-supplied)<.00001,"Tempo conservado em "+fps+" FPS");
            Check(budget.PendingSeconds<step+.00001,"Simulação acompanha o tempo em "+fps+" FPS");
        }
        var lag=new CitySimulationBudget();lag.Add(5);for(int i=0;i<8&&lag.Consume(step);i++){}
        Check(lag.Overloaded&&lag.PendingSeconds>4.5,"Queda severa retém dívida e indica sobrecarga");
        for(int frame=0;frame<20;frame++)for(int i=0;i<8&&lag.Consume(step);i++){}
        Check(Math.Abs(lag.ProcessedSeconds+lag.PendingSeconds-5)<.00001&&lag.PendingSeconds<step,"Atraso é recuperado com orçamento limitado");
        var person=new CityBusPassenger(new Vector2(0,.64f));Vector2 door=new Vector2(.1f,.375f),curb=Vector2.up;
        Check(person.Begin(door,curb),"Passageiro em espera inicia aproximação");
        person.Advance(.1f,.32f,.25f,false,.003f);Vector2 before=person.Position;person.Cancel();
        Check(person.State==CityPassengerState.ReturningToQueue&&person.Position==before&&person.Alpha>.01f,"Cancelamento durante caminhada preserva posição e visibilidade");
        for(int i=0;i<10;i++)person.Advance(step,.32f,.25f,true,.003f);
        Check(person.Position==before&&person.State==CityPassengerState.ReturningToQueue,"Retorno bloqueado aguarda sem desaparecer");
        for(int i=0;i<100;i++)person.Advance(step,.32f,.25f,false,.003f);
        Check(person.State==CityPassengerState.WaitingInQueue&&Vector2.Distance(person.Position,person.Queue)<.001f,"Retorno chega à fila sem teletransporte");
        person.Begin(door,curb);
        for(int i=0;i<100&&person.State!=CityPassengerState.Boarding;i++)person.Advance(step,.32f,.25f,false,.003f);
        Check(person.State==CityPassengerState.Boarding&&Vector2.Distance(person.Position,door)<.001f,"Transição de embarque só começa na porta");
        person.Advance(.15f,.32f,.25f,false,.003f);before=person.Position;person.Cancel();
        Check(person.State==CityPassengerState.ReturningToQueue&&person.Position==before&&person.Alpha>.01f,"Interrupção durante transparência retorna sem perda de passageiro");
        for(int i=0;i<100;i++)person.Advance(step,.32f,.25f,false,.003f);
        Check(person.State==CityPassengerState.WaitingInQueue,"Passageiro cancelado volta a aceitar próximo ônibus");
        person.Begin(door,curb);for(int i=0;i<150&&!person.Ready(.25f);i++)person.Advance(step,.32f,.25f,false,.003f);
        Check(person.Ready(.25f),"Embarque completo atinge transição final");person.Commit(20);person.Cancel();person.Replenish(19);
        Check(person.State==CityPassengerState.OnBoard&&!person.Occupies,"Passageiro embarcado não retorna nem ocupa calçada");
        person.Replenish(21);Check(person.State==CityPassengerState.WaitingInQueue&&person.Alpha==0,"Reposição ocorre apenas depois do embarque concluído");

        var network=TrafficRoadNetwork.Build(11,11,70,(r,c)=>r==1||r==5||r==9||c==1||c==5||c==9?GridCell.CellType.Road:GridCell.CellType.Empty);
        network.TryGetNode(5,5,out var junction);var sim=new TrafficSimulation(new TrafficSettings(),41){SignalsEnabled=false};sim.Rebuild(network,true);
        Vector2 a=junction.Position+new Vector2(-.5f,-.5f)*70,b=junction.Position+new Vector2(.5f,-.5f)*70;
        Check(sim.TryReservePedestrianCrossing(junction.Id,1,Vector2.right,4,a,b),"Cenário de sinal e conversão reserva faixa sul");
        Check(!sim.PedestrianBlocksMovement(junction.Id,Vector2.down,Vector2.right),"Conversão geométrica independente identificada");
        Check(sim.SignalAt(junction.Id,Vector2.down)==TrafficSignalAspect.Green&&sim.MovementAllowed(junction.Id,Vector2.down,Vector2.right),"Travessia não apaga a luz nem impede conversão que não cruza a faixa");
        Check(!sim.MovementAllowed(junction.Id,Vector2.down,Vector2.down),"Trajeto que cruza a faixa continua bloqueado");
        foreach(var incoming in new[]{Vector2.up,Vector2.down,Vector2.right,Vector2.left})foreach(var outgoing in new[]{Vector2.up,Vector2.down,Vector2.right,Vector2.left})
            Check(sim.SignalAt(junction.Id,incoming)==TrafficSignalAspect.Green||!sim.MovementAllowed(junction.Id,incoming,outgoing),"Luz e permissão concordam em "+incoming+" -> "+outgoing);

        var graph=PedestrianNetwork.Build(5,5,70,(r,c)=>r==2&&c==2,(r,c)=>r==3&&c==2||r==2&&c==3,null);
        var obj=new GameObject("NpcRecoveryCheck");obj.SetActive(false);
        try
        {
            var grid=obj.AddComponent<GridManager>();grid.cellSize=70;var life=obj.AddComponent<CityAmbientLife>();
            const BindingFlags hidden=BindingFlags.NonPublic|BindingFlags.Instance;
            var lifeType=typeof(CityAmbientLife);lifeType.GetField("grid",hidden).SetValue(life,grid);lifeType.GetField("random",hidden).SetValue(life,new System.Random(1));
            var graphField=lifeType.GetField("<Network>k__BackingField",hidden);graphField.SetValue(life,graph);
            var type=lifeType.GetNestedType("Walker",BindingFlags.NonPublic);var walker=Activator.CreateInstance(type,true);
            void Set(string name,object value)=>type.GetField(name).SetValue(walker,value);
            object Get(string name)=>type.GetField(name).GetValue(walker);
            Set("Position",graph.Nodes[0].Position);Set("Node",9999);Set("Index",1);Set("Speed",20f);
            var route=(List<int>)Get("Route");route.Add(0);route.Add(9999);
            var move=lifeType.GetMethod("Move",hidden);move.Invoke(life,new[]{walker,(object)step});
            Check((int)Get("Node")>=0&&!(bool)Get("Recovering"),"Waypoint removido encontra aproximação caminhável sem exceção");
            Vector2 feet=(Vector2)Get("Position");Check(feet==graph.Nodes[0].Position,"Recuperação não altera posição instantaneamente");
            graphField.SetValue(life,PedestrianNetwork.Build(1,1,70,(r,c)=>false,(r,c)=>false,null));
            Set("Node",-1);route.Clear();Set("Index",0);move.Invoke(life,new[]{walker,(object)step});
            int attempts=(int)Get("RecoveryAttempts");for(int i=0;i<20;i++)move.Invoke(life,new[]{walker,(object)step});
            Check((bool)Get("Recovering")&&(int)Get("RecoveryAttempts")==attempts,"Rede indisponível espera prazo em vez de pesquisar a cada quadro");
            graphField.SetValue(life,graph);lifeType.GetField("clock",hidden).SetValue(life,(float)Get("RecoveryAt")+1);move.Invoke(life,new[]{walker,(object)step});
            Check(!(bool)Get("Recovering")&&(int)Get("Node")>=0,"Nova tentativa recupera pedestre quando a rede volta");
        }
        finally{UnityEngine.Object.DestroyImmediate(obj);}
        var fixture=new GameObject("PassengerCancellationCheck");fixture.SetActive(false);
        try
        {
            var activities=fixture.AddComponent<CityActivities>();const BindingFlags hidden=BindingFlags.NonPublic|BindingFlags.Instance;
            var type=typeof(CityActivities).GetNestedType("Stop",BindingFlags.NonPublic);var stop=Activator.CreateInstance(type,true);
            var people=(CityBusPassenger[])type.GetField("People").GetValue(stop);
            for(int i=0;i<3;i++)people[i]=new CityBusPassenger(new Vector2(i==0?0:i==1?21:-21,44.8f));
            type.GetField("Passengers").SetValue(stop,new UnityEngine.UI.Image[3]);
            ((System.Collections.IList)typeof(CityActivities).GetField("stops",hidden).GetValue(activities)).Add(stop);
            var footprints=new List<Rect>();activities.CollectFootObstacles(footprints);
            Check(footprints.Count==0,"Passageiros não deixam pegadas permanentes na rede estática");
            Check(!activities.PersonOccupies(people[0].Position,5),"Componente inativo não mantém obstáculo dinâmico");
            type.GetField("Queue").SetValue(stop,new Vector2(0,44.8f));type.GetField("Direction").SetValue(stop,Vector2.right);
            var bus=new TrafficSimulation.Agent(1){Active=true,Position=Vector2.zero,Heading=Vector2.right};
            typeof(TrafficSimulation.Agent).GetProperty("BusDwellRemaining").SetValue(bus,2.4f);
            typeof(TrafficSimulation.Agent).GetProperty("BusStopId").SetValue(bus,0);type.GetField("Bus").SetValue(stop,bus);
            var update=typeof(CityActivities).GetMethod("UpdateStop",hidden);
            void Tick()=>update.Invoke(activities,new object[]{stop,sim,.05f,70f});
            for(int i=0;i<8;i++)Tick();Vector2 initial=people[0].Position;bus.Active=false;Tick();
            Check(people[0].State==CityPassengerState.ReturningToQueue&&people[0].Alpha>.01f,"Sistema de ponto cancela caminhada quando ônibus é desativado");
            Check(Vector2.Distance(people[0].Position,initial)<=70*.32f*.05f+.001f,"Interrupção avança apenas um passo de retorno");
            for(int i=0;i<120;i++)Tick();
            Check(people[0].State==CityPassengerState.WaitingInQueue&&bus.BusPassengers==0&&activities.BoardedPassengers==0,"Fila recuperada sem contar embarque cancelado");
            bus.Active=true;type.GetField("Bus").SetValue(stop,bus);
            for(int i=0;i<200&&people[0].State!=CityPassengerState.Boarding;i++)Tick();
            Check(people[0].State==CityPassengerState.Boarding,"Integração alcança porta do ônibus");Tick();
            typeof(TrafficSimulation.Agent).GetProperty("BusDwellRemaining").SetValue(bus,0f);Tick();
            Check(people[0].State==CityPassengerState.ReturningToQueue&&people[0].Alpha>.01f,"Fim de espera interrompe transição sem apagar passageiro");
            for(int i=0;i<120;i++)Tick();
            Check(people[0].State==CityPassengerState.WaitingInQueue&&bus.BusPassengers==0,"Cancelamento durante transição não perde nem duplica passageiro");
            people[0].Begin(sim.BusDoor(bus),Vector2.down);
            for(int i=0;i<200&&!people[0].Ready(.25f);i++)people[0].Advance(.05f,22.4f,.25f,false,.21f);
            people[0].Commit(1);typeof(CityActivities).GetField("clock",hidden).SetValue(activities,2f);
            people[1]=new CityBusPassenger(people[0].Queue);Tick();
            Check(people[0].State==CityPassengerState.OnBoard,"Reposição não aparece dentro de uma fila ocupada");
            people[1]=new CityBusPassenger(new Vector2(21,44.8f));Tick();
            Check(people[0].State==CityPassengerState.WaitingInQueue,"Reposição retoma quando a posição da fila fica livre");
        }
        finally{UnityEngine.Object.DestroyImmediate(fixture);}
        return results;
    }
}
