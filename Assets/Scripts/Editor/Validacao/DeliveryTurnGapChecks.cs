using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class DeliveryTurnGapChecks
{
    public static List<string> RunChecks()
    {
        var lines=new List<string>();const float cell=70,dt=.025f;
        for(int site=0;site<3;site++)for(int profile=0;profile<2;profile++)for(int orientation=0;orientation<4;orientation++)for(int seed=1;seed<=8;seed++)
        {
            float halfLength=profile==0?.115f:.21f;
            float target=site==0?0:site==1?70:-70;
            Vector2 Rotate(Vector2 p)=>Quaternion.Euler(0,0,orientation*90)*p;
            var network=TrafficRoadNetwork.Build(11,11,cell,(r,c)=>r==5||c==5?r==0||r==10||c==0||c==10?GridCell.CellType.TrafficAccess:GridCell.CellType.Road:GridCell.CellType.Empty);
            var sim=new TrafficSimulation(new TrafficSettings{maxVehicles=16,intensity=1.2f},seed);sim.Rebuild(network,true);
            sim.SetDeliveryPose(Rotate(new Vector2(-245,-15.75f)),Rotate(Vector2.right),true,halfLength);
            for(int tick=0;tick<250;tick++)sim.Step(dt);
            var points=new List<Vector2>{Rotate(new Vector2(-245,-15.75f)),Rotate(new Vector2(target,-15.75f))};
            for(int i=1;i<=32;i++){float a=Mathf.PI*i/32;points.Add(Rotate(new Vector2(target+15.75f*Mathf.Sin(a),-15.75f*Mathf.Cos(a))));}
            points.Add(Rotate(new Vector2(-245,15.75f)));
            var path=new TrafficDeliveryPath(points,network);sim.BeginDeliveryPath(path);
            float progress=0,wait=0,maxWait=0,turnWait=0,maxTurnWait=0;bool reserved=false,overlap=false;string collisionDetail="";
            float turnStart=245+target,turnEnd=turnStart+Mathf.PI*15.75f;
            var center=Rotate(new Vector2(target,0));
            float stop=turnStart-sim.DeliveryTurnClearance(center,halfLength);
            for(int tick=0;tick<6000&&progress<path.Length;tick++)
            {
                path.Sample(progress,out var position,out var heading);sim.SetDeliveryPose(position,heading,true,halfLength);
                bool hold=progress>=stop-.01f&&!reserved;
                if(hold){reserved=sim.TryReserveDeliveryTurn(center,Rotate(Vector2.right),1.8f);hold=!reserved;}
                if(!hold)
                {
                    float step=sim.AdvanceDelivery(progress,147,dt,halfLength,out _);
                    if(!reserved)step=Mathf.Min(step,Mathf.Max(0,stop-progress));
                    progress+=Mathf.Min(step,path.Length-progress);
                    if(progress>=turnEnd&&reserved)sim.EndDeliveryTurn();
                    if(step>.01f)wait=0;else wait+=dt;
                }
                else wait+=dt;
                turnWait=hold?turnWait+dt:0;maxTurnWait=Mathf.Max(maxTurnWait,turnWait);
                maxWait=Mathf.Max(maxWait,wait);
                path.Sample(progress,out position,out heading);sim.SetDeliveryPose(position,heading,true,halfLength);
                sim.Step(dt);
                foreach(var car in sim.Agents)if(car.Active&&Overlaps(position,heading,car,cell,halfLength))
                {if(!overlap)collisionDetail="; primeiro contato: progresso="+progress+", jogador="+position+", direção="+heading+", carro="+car.Id+", modelo="+car.Model+", posição="+car.Position+", direção="+car.Heading;overlap=true;}
            }
            string context="local "+site+", perfil "+profile+", orientação "+orientation+", semente "+seed+", espera de manobra="+maxTurnWait.ToString("0.0")+" s, maior fila="+maxWait.ToString("0.0")+" s, progresso="+progress.ToString("0.0")+"/"+path.Length.ToString("0.0");
            if(progress<path.Length-.01f)
            {
                context+="; reservado="+reserved;
                foreach(var crossing in path.Crossings)context+="\ntravessia "+crossing.Node+" início="+crossing.Start+" fim="+crossing.End+" entrada="+crossing.Approach+" saída="+crossing.Direction;
                foreach(var name in new[]{"deliveryRequestNode","deliveryRequestTime","deliveryCrossingIndex","deliveryTurning","deliveryTurnRequested"})context+="\n"+name+"="+typeof(TrafficSimulation).GetField(name,System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).GetValue(sim);
                var owners=(int[])typeof(TrafficSimulation).GetField("owners",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).GetValue(sim);
                foreach(var node in network.Nodes)if(owners[node.Id]>=0)context+="\nreserva "+node.Position+" = "+owners[node.Id];
                foreach(var car in sim.Agents)if(car.Active)context+="\ncarro "+car.Id+" "+car.Position+" direção="+car.Heading+" velocidade="+car.Speed+" pedido="+car.RequestTime+" cruzamento="+(car.NextCrossing<car.Crossings.Count?car.Crossings[car.NextCrossing].Node:-1);
                throw new Exception("Retorno automático não recebe passagem: "+context);
            }
            if(overlap)throw new Exception("Retorno automático cruza veículo: "+context+collisionDetail);
            sim.EndDeliveryPath();sim.SetDeliveryPose(Vector2.zero,Vector2.zero,false);sim.Demand=0;
            for(int tick=0;tick<4000;tick++)sim.Step(dt);
            if(sim.ActiveCount!=0||sim.ReservedIntersections!=0)throw new Exception("Manobra deixa fila ou reserva residual: "+context);
            lines.Add("PASS Retorno automático com passagem segura: "+context);
        }
        return lines;
    }
    static bool Overlaps(Vector2 position,Vector2 heading,TrafficSimulation.Agent car,float cell,float halfLength)
    {
        Vector2 right=new Vector2(heading.y,-heading.x),otherRight=new Vector2(car.Heading.y,-car.Heading.x),delta=car.Position-position;
        var size=TrafficFleetCatalog.Size(car.Model);
        foreach(var axis in new[]{heading,right,car.Heading,otherRight})
        {
            // Match the runtime collision body; decorative shadows and mirrors
            // can extend beyond this footprint without a chassis collision.
            float own=cell*(halfLength*Mathf.Abs(Vector2.Dot(heading,axis))+(halfLength<.15f?.05f:.10f)*Mathf.Abs(Vector2.Dot(right,axis)));
            float other=cell*(size.y*.5f*Mathf.Abs(Vector2.Dot(car.Heading,axis))+size.x*.5f*Mathf.Abs(Vector2.Dot(otherRight,axis)));
            if(Mathf.Abs(Vector2.Dot(delta,axis))>=own+other)return false;
        }
        return true;
    }
    public static void Run()
    {
        string log=Path.Combine(Path.GetTempPath(),"UrbanLinkDeliveryTurnGap.txt");
        try{File.WriteAllLines(log,RunChecks());File.AppendAllText(log,"RESULTADO PASS\n");EditorApplication.Exit(0);}
        catch(Exception error){File.WriteAllText(log,"FAIL "+error+"\n");Debug.LogException(error);EditorApplication.Exit(1);}
    }
}
