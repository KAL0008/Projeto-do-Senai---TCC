using System;
using System.IO;
using UnityEngine;

public static class OperationArchive
{
#if UNITY_EDITOR
    public static string ReviewFolder;
#endif
    [Serializable] sealed class Entry { public int version=1;public string game="UrbanLink Flow",utc;public DeliveryPlanning.Operation operation; }
#if UNITY_WEBGL && !UNITY_EDITOR
    [System.Runtime.InteropServices.DllImport("__Internal")]static extern void UrbanLinkSyncOperationArchive();
#endif
    public static bool Save(DeliveryPlanning.Operation operation)
    {
        if (TrainingSession.Active) return true;
        try
        {
            string folder=Path.Combine(Application.persistentDataPath,"OperationHistory");Directory.CreateDirectory(folder);
#if UNITY_EDITOR
            if(!string.IsNullOrEmpty(ReviewFolder)){folder=ReviewFolder;Directory.CreateDirectory(folder);}
#endif
            var entry=new Entry{utc=DateTime.UtcNow.ToString("o"),operation=operation};
            string name="Operation-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff")+"-"+Guid.NewGuid().ToString("N")+".json";
            File.WriteAllText(Path.Combine(folder,name),JsonUtility.ToJson(entry,true));
#if UNITY_WEBGL && !UNITY_EDITOR
            UrbanLinkSyncOperationArchive();
#endif
            return true;
        }
        catch(Exception error){Debug.LogWarning("Não foi possível arquivar a operação: "+error.Message);return false;}
    }
}
