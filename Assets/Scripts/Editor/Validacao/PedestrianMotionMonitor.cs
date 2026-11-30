using System.Collections;using System.Reflection;using UnityEditor;using UnityEngine;using UnityEngine.UI;
public sealed class PedestrianMotionMonitor : EditorWindow
{
    CityAmbientLife life;Vector2 scroll;double refreshAt;
    static readonly FieldInfo Walkers=typeof(CityAmbientLife).GetField("walkers",BindingFlags.NonPublic|BindingFlags.Instance);
    static void Open()=>GetWindow<PedestrianMotionMonitor>("Pedestres");
    void OnEnable(){EditorApplication.update+=Refresh;}
    void OnDisable(){EditorApplication.update-=Refresh;}
    void Refresh(){if(EditorApplication.timeSinceStartup>=refreshAt){refreshAt=EditorApplication.timeSinceStartup+.2;Repaint();}}
    void OnGUI()
    {
        if(!EditorApplication.isPlaying){EditorGUILayout.HelpBox("Inicie o jogo para observar os pedestres. Este monitor não altera a simulação.",MessageType.Info);return;}
        if(life==null)life=UnityEngine.Object.FindAnyObjectByType<CityAmbientLife>();if(life==null)return;
        EditorGUILayout.LabelField("Tempo lógico",life.SimulatedSeconds.ToString("F2")+" s");
        scroll=EditorGUILayout.BeginScrollView(scroll);
        foreach(var person in (IList)Walkers.GetValue(life))
        {
            var type=person.GetType();var visual=(CityPedestrianMotion)type.GetField("Visual").GetValue(person);var image=(Image)type.GetField("Image").GetValue(person);
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField(image!=null?image.name:"Pedestre",visual.Walking?"Walk":"Idle / Wait");
            EditorGUILayout.LabelField("Waypoint",type.GetField("Node").GetValue(person).ToString());
            EditorGUILayout.LabelField("Velocidade / transições",visual.Speed.ToString("F3")+" células/s / "+visual.Transitions);
            EditorGUILayout.LabelField("Lógica / direção",visual.Current+" / "+visual.Direction);
            if(image!=null){EditorGUILayout.LabelField("Desenho / ordem",image.rectTransform.anchoredPosition+" / "+image.transform.GetSiblingIndex());EditorGUILayout.LabelField("Quadro",image.sprite!=null?image.sprite.name:"—");}
            EditorGUILayout.EndVertical();
        }
        EditorGUILayout.EndScrollView();
    }
}
