using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

public static class PedestrianPassingChecks
{
    public static List<string> RunChecks()
    {
        var results=new List<string>();
        const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
        var type=typeof(CityAmbientLife);var walker=type.GetNestedType("Walker",BindingFlags.NonPublic);
        void Set(object o,string name,object value)=>o.GetType().GetField(name,flags).SetValue(o,value);
        T Get<T>(object o,string name)=>(T)o.GetType().GetField(name,flags).GetValue(o);
        void Check(bool condition,string text){if(!condition)throw new Exception(text);results.Add("PASS "+text);}
        foreach(bool reverseOrder in new[]{false,true})foreach(bool vertical in new[]{false,true})
        {
            var owner=new GameObject("PassingCheck");owner.SetActive(false);
            try
            {
                var grid=owner.AddComponent<GridManager>();grid.cellSize=70;
                var life=owner.AddComponent<CityAmbientLife>();Set(life,"grid",grid);
                var graph=new PedestrianNetwork();typeof(PedestrianNetwork).GetProperty("CellSize").SetValue(graph,70f);
                Vector2 a=Vector2.zero,b=(vertical?Vector2.up:Vector2.right)*70;
                graph.Bands.Add((a,b));
                var edge=new PedestrianNetwork.Edge{A=0,B=1,Length=70};
                var na=new PedestrianNetwork.Node{Id=0,Position=a,Component=0};var nb=new PedestrianNetwork.Node{Id=1,Position=b,Component=0};na.Edges.Add(edge);nb.Edges.Add(edge);graph.Nodes.Add(na);graph.Nodes.Add(nb);graph.Edges.Add(edge);
                type.GetProperty("Network").SetValue(life,graph);
                var people=Get<IList>(life,"walkers");
                object Add(int id,bool opposite)
                {
                    object w=Activator.CreateInstance(walker,true);Set(w,"Id",id);Set(w,"Position",Vector2.Lerp(a,b,opposite?.8f:.2f));Set(w,"Heading",opposite?(a-b).normalized:(b-a).normalized);Set(w,"Speed",16.1f);Set(w,"Node",opposite?1:0);
                    var route=Get<List<int>>(w,"Route");route.Add(opposite?1:0);route.Add(opposite?0:1);return w;
                }
                var first=Add(0,false);var second=Add(1,true);people.Add(reverseOrder?second:first);people.Add(reverseOrder?first:second);
                var move=type.GetMethod("Move",flags);bool passed=false;
                for(int tick=0;tick<160&&!passed;tick++)
                {
                    Set(life,"clock",tick*.05f);
                    foreach(object w in people)move.Invoke(life,new object[]{w,.05f});
                    Vector2 p=Get<Vector2>(first,"Position"),q=Get<Vector2>(second,"Position");
                    Check(graph.Walkable(p)&&graph.Walkable(q),"Pés permanecem na calçada");
                    Check(Vector2.Distance(p,q)>=70*.0749f,"Desvio preserva separação física");
                    passed=Vector2.Dot(p-q,(b-a).normalized)>70*.15f;
                }
                Check(passed,"Encontro resolvido em até 8 s: vertical="+vertical+", ordem invertida="+reverseOrder);
            }
            finally{UnityEngine.Object.DestroyImmediate(owner);}
        }
        return results;
    }
}
