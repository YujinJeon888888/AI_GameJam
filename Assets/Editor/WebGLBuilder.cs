using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class WebGLBuilder
{
    const string BuildPath = "docs";        // GitHub Pages가 main 브랜치 /docs를 서빙
    const string ZipPath = "Build/WebGL.zip";  // itch용, 나중에

    [MenuItem("Build/WebGL (docs)")]
    public static void BuildForWeb()
    {
        ApplyItchSettings();

        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.WebGL)
        {
            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.WebGL, BuildTarget.WebGL);
        }

        var scenes = EnabledScenes();
        if (scenes.Length == 0)
        {
            Debug.LogError("No enabled scenes in Build Profiles(Build Settings). Add scenes first.");
            return;
        }
        Debug.Log($"Building {scenes.Length} scene(s):\n  {string.Join("\n  ", scenes)}");

        var report = BuildPipeline.BuildPlayer(scenes, BuildPath, BuildTarget.WebGL, BuildOptions.None);

        if (report.summary.result != BuildResult.Succeeded)
        {
            Debug.LogError($"WebGL build failed: {report.summary.result}");
            return;
        }

        if (File.Exists(ZipPath)) File.Delete(ZipPath);
        Directory.CreateDirectory("Build");
        ZipFile.CreateFromDirectory(BuildPath, ZipPath);

        Debug.Log($"WebGL build OK -> {BuildPath}/ ({report.summary.totalSize / (1024 * 1024)}MB, {report.summary.totalTime.TotalMinutes:F1}min)");
        EditorUtility.DisplayDialog("빌드 완료",
            "docs/ 생성됨.\n커밋+푸시하면 GitHub Pages가 몇 분 뒤 갱신됩니다.\n\nitch용 zip: Build/WebGL.zip", "OK");
    }

    static string[] EnabledScenes()
    {
        var scenes = EditorBuildSettings.scenes;
        var result = new List<string>(scenes.Length);
        foreach (var scene in scenes)
        {
            if (scene.enabled) result.Add(scene.path);
        }
        return result.ToArray();
    }

    static void ApplyItchSettings()
    {
        // itch.io는 Content-Encoding 헤더를 안 보냄 -> gzip + fallback 필수
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
        PlayerSettings.WebGL.decompressionFallback = true;
        PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.None;
        PlayerSettings.WebGL.dataCaching = true;
        PlayerSettings.WebGL.template = "APPLICATION:Default";
        PlayerSettings.runInBackground = true;
        // 16:9 캔버스 — UI 기준 해상도(1920×1080)와 같은 비율. itch 임베드도 이 비율로
        PlayerSettings.defaultWebScreenWidth = 1280;
        PlayerSettings.defaultWebScreenHeight = 720;
    }
}
