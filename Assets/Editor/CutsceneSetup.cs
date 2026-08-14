using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

public static class CutsceneSetup
{
    const string RtPath = "Assets/Settings/CutsceneRT.renderTexture";
    const string PrefabPath = "Assets/Prefabs/CutscenePlayer.prefab";

    [MenuItem("Tools/Setup Cutscene Prefab")]
    public static void Create()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Prefabs"))
            AssetDatabase.CreateFolder("Assets", "Prefabs");

        var rt = new RenderTexture(1280, 720, 0, RenderTextureFormat.ARGB32);
        AssetDatabase.CreateAsset(rt, RtPath);

        var root = new GameObject("CutscenePlayer",
            typeof(Canvas), typeof(CanvasScaler), typeof(VideoPlayer), typeof(CutscenePlayer));

        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);

        var screenGo = new GameObject("Screen", typeof(RawImage));
        screenGo.transform.SetParent(root.transform, false);
        var rect = screenGo.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        var raw = screenGo.GetComponent<RawImage>();
        raw.texture = rt;

        var vp = root.GetComponent<VideoPlayer>();
        vp.renderMode = VideoRenderMode.RenderTexture;
        vp.targetTexture = rt;
        vp.playOnAwake = false;

        var so = new SerializedObject(root.GetComponent<CutscenePlayer>());
        so.FindProperty("screen").objectReferenceValue = raw;
        so.ApplyModifiedProperties();

        PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets();
        Debug.Log($"Cutscene prefab created -> {PrefabPath}");
    }
}
