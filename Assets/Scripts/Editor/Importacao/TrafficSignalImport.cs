using System;
using UnityEditor;
using UnityEngine;

public static class TrafficSignalImport
{
    public static void Apply()
    {
        const string folder = "Assets/Resources/Icons/TrafficSignals/";
        foreach (var name in new[] { "Red", "Amber", "Green" })
        {
            var path = folder + name + ".png";
            AssetDatabase.ImportAsset(path);
            if (AssetDatabase.LoadAssetAtPath<Sprite>(path) == null)
                throw new InvalidOperationException("Sprite do semáforo ausente: " + name);
        }
    }
}
