using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class PrototypeBuild
{
    public const string Version = "0.4.18";

    static string[] GetBuildScenes()
    {
        string[] scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray();
        if (!scenes.Select(Path.GetFileNameWithoutExtension).SequenceEqual(new[] { "MainMenu", "SelecionarFases", "Game", "Tutorial" }))
            throw new InvalidOperationException("Inclua MainMenu, SelecionarFases, Game e Tutorial, nessa ordem, na exportação.");
        return scenes;
    }

    public static void Windows()
    {BuildWindows(true);}

    public static void WindowsPlaytest()
    {BuildWindows(false);}

    static void BuildWindows(bool package)
    {
        PlayerSettings.bundleVersion = Version;
        var args=Environment.GetCommandLineArgs();int rootIndex=Array.IndexOf(args,"-urbanlinkOutputRoot");
        string root=rootIndex>=0&&rootIndex+1<args.Length?args[rootIndex+1]:Path.GetFullPath("Builds");
        string output = Path.Combine(Path.GetFullPath(root),$"UrbanLinkFlow-{Version}-Windows");
        Directory.CreateDirectory(output);
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = GetBuildScenes(),
            locationPathName = Path.Combine(output, "UrbanLinkFlow.exe"),
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        });
        File.WriteAllText(Path.Combine(Path.GetTempPath(),"UrbanLinkBuildWindows.txt"), report.summary.result + "\nErrors: "
            + report.summary.totalErrors + "\nWarnings: " + report.summary.totalWarnings);
        if (report.summary.result != BuildResult.Succeeded)
            throw new InvalidOperationException("Falha na exportação Windows: " + report.summary.result);
        Debug.Log("WINDOWS_PLAYER_READY: "+output);
        if(!package)return;
        string zipPath = output + ".zip";
        using (var archive = new ZipArchive(File.Create(zipPath), ZipArchiveMode.Create))
        {
            foreach (string file in Directory.GetFiles(output, "*", SearchOption.AllDirectories))
            {
                string relative = Path.GetRelativePath(output, file).Replace('\\', '/');
                if (relative.Split('/')[0].Contains("DoNotShip")) continue;
                var entry = archive.CreateEntry(relative, System.IO.Compression.CompressionLevel.Optimal);
                using (var input = File.OpenRead(file))
                using (var destination = entry.Open()) input.CopyTo(destination);
            }
        }
        Debug.Log("WINDOWS_ZIP_READY: " + zipPath);
    }

    public static void Web()
    {
        string[] scenes = GetBuildScenes();
        PlayerSettings.bundleVersion = Version;
        PlayerSettings.defaultWebScreenWidth = 1280;
        PlayerSettings.defaultWebScreenHeight = 720;
        PlayerSettings.WebGL.template = "PROJECT:UrbanLinkPrototype";
        // Arquivos sem compressão própria funcionam em hospedagem estática e no
        // servidor local. O ZIP e o CDN do itch.io fazem a compressão de transporte.
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
        PlayerSettings.WebGL.decompressionFallback = false;
        PlayerSettings.WebGL.initialMemorySize = 128;
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.WebGL, ScriptingImplementation.IL2CPP);
        PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.WebGL, ManagedStrippingLevel.Low);
        var args=Environment.GetCommandLineArgs();int rootIndex=Array.IndexOf(args,"-urbanlinkOutputRoot");
        string root=rootIndex>=0&&rootIndex+1<args.Length?args[rootIndex+1]:Path.GetFullPath("Builds");
        string output = Path.Combine(Path.GetFullPath(root),$"UrbanLinkFlow-{Version}-Web");
        Directory.CreateDirectory(output);
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = scenes, locationPathName = output,
            target = BuildTarget.WebGL, options = BuildOptions.None
        });
        File.WriteAllText(Path.Combine(Path.GetTempPath(),"UrbanLinkBuildWeb.txt"), "Version: " + Version + "\nResult: " + report.summary.result
            + "\nSize: " + report.summary.totalSize + "\nDuration: " + report.summary.totalTime
            + "\nErrors: " + report.summary.totalErrors + "\nWarnings: " + report.summary.totalWarnings);
        if (report.summary.result != BuildResult.Succeeded)
            throw new Exception("Falha na exportação: " + report.summary.result);
        StampBuildAssets(output);
        string zipPath = output + ".zip";
        using (var archive = new ZipArchive(File.Create(zipPath), ZipArchiveMode.Create))
        {
            foreach (string file in Directory.GetFiles(output, "*", SearchOption.AllDirectories))
            {
                string relative = Path.GetRelativePath(output, file).Replace('\\', '/');
                if (relative != "index.html" && !relative.StartsWith("Build/")
                    && !relative.StartsWith("StreamingAssets/") && !relative.StartsWith("TemplateData/")) continue;
                var entry = archive.CreateEntry(relative, System.IO.Compression.CompressionLevel.Optimal);
                using (var input = File.OpenRead(file))
                using (var destination = entry.Open()) input.CopyTo(destination);
            }
        }
        Debug.Log("PROTOTYPE_ZIP_READY: " + zipPath);
        Debug.Log("PROTOTYPE_BUILD_SUCCEEDED: " + output);
    }

    // A identificação depende do conteúdo, para nunca combinar código novo com dados em cache.
    public static string StampBuildAssets(string output)
    {
        using (var sha = SHA256.Create())
        using (var hashes = new MemoryStream())
        {
            foreach (string file in Directory.GetFiles(Path.Combine(output, "Build"), "*", SearchOption.AllDirectories).OrderBy(path => path, StringComparer.Ordinal))
            {
                using (var input = File.OpenRead(file))
                {
                    byte[] hash = sha.ComputeHash(input);
                    hashes.Write(hash, 0, hash.Length);
                }
            }
            string revision = BitConverter.ToString(sha.ComputeHash(hashes.ToArray())).Replace("-", "").ToLowerInvariant().Substring(0, 16);
            string index = Path.Combine(output, "index.html");
            string html = File.ReadAllText(index);
            html = System.Text.RegularExpressions.Regex.Replace(html,
                @"(?<=\?build=)(?:__URBANLINK_BUILD_HASH__|[0-9a-f]{16})", revision);
            File.WriteAllText(index, html);
            return revision;
        }
    }
}

// Também executa ao exportar manualmente pelos Build Profiles da Unity.
public sealed class PrototypeWebBuildPostprocessor : IPostprocessBuildWithReport
{
    public int callbackOrder => 1000;

    public void OnPostprocessBuild(BuildReport report)
    {
        string source = Path.Combine(Application.dataPath, "Art/Menu/UrbanLinkFlowIntro.mp4");
        string assets = report.summary.platform == BuildTarget.WebGL
            ? Path.Combine(report.summary.outputPath, "StreamingAssets")
            : Path.Combine(Path.GetDirectoryName(report.summary.outputPath),
                Path.GetFileNameWithoutExtension(report.summary.outputPath) + "_Data", "StreamingAssets");
        if (report.summary.platform == BuildTarget.WebGL || report.summary.platform == BuildTarget.StandaloneWindows64)
        {
            string video = Path.Combine(assets, "Video");
            Directory.CreateDirectory(video);
            File.Copy(source, Path.Combine(video, "UrbanLinkFlowIntro.mp4"), true);
        }
        if (report.summary.platform != BuildTarget.WebGL) return;
        FinalizeTemplate(report.summary.outputPath);
    }

    public static void FinalizeTemplate(string output)
    {
        string index = Path.Combine(output, "index.html");
        if (!File.Exists(index) || !Directory.Exists(Path.Combine(output, "Build"))) return;
        // Respeita outras páginas/templates escolhidos pelo desenvolvedor.
        if (!File.ReadAllText(index).Contains("__URBANLINK_BUILD_HASH__")) return;
        PrototypeBuild.StampBuildAssets(output);
    }
}





