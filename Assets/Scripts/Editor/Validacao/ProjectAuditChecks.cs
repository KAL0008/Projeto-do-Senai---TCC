using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class ProjectAuditChecks
{
    public static void Run()
    {
        string log=Path.Combine(Path.GetTempPath(),"UrbanLinkProjectAudit.txt");File.WriteAllText(log,"Varredura de regressão, referências e cenas\n");int failures=0;
        void Suite(string name,Func<List<string>> checks)
        {
            try{var results=checks();File.AppendAllText(log,"SUÍTE "+name+"\n");File.AppendAllLines(log,results);}
            catch(Exception error){failures++;File.AppendAllText(log,"FAIL "+name+"\n"+error+"\n");Debug.LogException(error);}
        }
        Suite("Trânsito, colisões e persistência",TrafficSimulationChecks.RunChecks);
        Suite("Sinais",TrafficSignalChecks.RunChecks);Suite("Distância de parada",TrafficSignalChecks.RunDeliverySpacingChecks);
        Suite("Ônibus",TrafficBusStopChecks.RunChecks);Suite("Navegação dos pedestres",PedestrianNavigationChecks.RunChecks);
        Suite("Apresentação dos pedestres",PedestrianPresentationChecks.RunChecks);Suite("Passagem de pedestres",PedestrianPassingChecks.RunChecks);
        Suite("Comportamento de NPCs",NpcIntelligenceChecks.RunChecks);Suite("Estabilidade e variações de FPS",CityStabilityChecks.RunChecks);
        Suite("Progresso e treinamento",TrainingProgressChecks.RunChecks);
        Suite("Prioridade entre direção manual e pedestres",ManualCrosswalkPriorityChecks.RunChecks);
        Suite("Passagem para retornos automáticos",DeliveryTurnGapChecks.RunChecks);
        foreach(var item in EditorBuildSettings.scenes)
        {
            if(!item.enabled)continue;
            try
            {
                var scene=EditorSceneManager.OpenScene(item.path);int missing=0;
                foreach(var root in scene.GetRootGameObjects())foreach(var t in root.GetComponentsInChildren<Transform>(true))missing+=GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject);
                if(missing>0)throw new Exception(missing+" scripts ausentes em "+item.path);
                CheckGuids(item.path);File.AppendAllText(log,"PASS Cena e referências: "+item.path+"\n");
            }
            catch(Exception error){failures++;File.AppendAllText(log,"FAIL "+item.path+"\n"+error+"\n");}
        }
        foreach(var guid in AssetDatabase.FindAssets("t:Prefab",new[]{"Assets/Prefabs"}))
        {
            string path=AssetDatabase.GUIDToAssetPath(guid);GameObject root=null;
            try
            {
                root=PrefabUtility.LoadPrefabContents(path);
                foreach(var t in root.GetComponentsInChildren<Transform>(true))if(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject)>0)throw new Exception("Script ausente em "+path);
                CheckGuids(path);File.AppendAllText(log,"PASS Prefab e referências: "+path+"\n");
            }
            catch(Exception error){failures++;File.AppendAllText(log,"FAIL "+path+"\n"+error+"\n");}
            finally{if(root!=null)PrefabUtility.UnloadPrefabContents(root);}
        }
        File.AppendAllText(log,"RESULTADO "+(failures==0?"PASS":"FAIL "+failures)+"\n");
        EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity");EditorApplication.Exit(failures==0?0:1);
    }
    static void CheckGuids(string path)
    {
        foreach(Match match in Regex.Matches(File.ReadAllText(path),@"guid: ([0-9a-f]{32})"))
        {
            string guid=match.Groups[1].Value;
            if(guid.StartsWith("0000000000000000"))continue;
            if(string.IsNullOrEmpty(AssetDatabase.GUIDToAssetPath(guid)))throw new Exception("Referência sem asset: "+guid+" em "+path);
        }
    }
}
