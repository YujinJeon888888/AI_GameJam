using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

/// <summary>
/// 열려 있는 씬에 코어루프 구동 오브젝트를 세팅한다.
/// @Managers(UIManager+SoundManager+GameFlowController), EventSystem, CutscenePlayer 확인.
/// </summary>
public static class GameSceneSetup
{
    [MenuItem("Tools/Game/3. Setup Scene")]
    public static void Setup()
    {
        // @Managers
        var managers = GameObject.Find("@Managers");
        if (managers == null) managers = new GameObject("@Managers");
        Ensure<UIManager>(managers);
        var sound = Ensure<SoundManager>(managers);
        Ensure<GameFlowController>(managers);

        // SoundManager 배선 (CutsceneSetup과 동일한 SerializedObject 패턴)
        var so = new SerializedObject(sound);
        so.FindProperty("_library").objectReferenceValue =
            AssetDatabase.LoadAssetAtPath<SoundLibrarySO>("Assets/Sound/Data/SoundLibrary.asset");
        so.FindProperty("_mixer").objectReferenceValue =
            AssetDatabase.LoadAssetAtPath<AudioMixer>("Assets/Sound/Data/GameAudioMixer.mixer");
        so.ApplyModifiedProperties();

        // EventSystem + Input System 모듈
        var es = Object.FindFirstObjectByType<EventSystem>();
        if (es == null)
        {
            var esGo = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        }

        // CutscenePlayer 인스턴스 확인 (없으면 경고만 — 컷신 없이도 Title로 진입함)
        if (Object.FindFirstObjectByType<CutscenePlayer>() == null)
            Debug.LogWarning("[GameSceneSetup] CutscenePlayer 없음 — 인트로 영상 스킵되고 바로 타이틀");

        EnsureUltCutin();

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();
        Debug.Log("[GameSceneSetup] 씬 세팅 완료 (저장됨)");
    }

    /// <summary>2코스트 컷인 영상 재생기 — 좌우 패널 위치에서 동시 재생.</summary>
    static void EnsureUltCutin()
    {
        var existing = Object.FindFirstObjectByType<UltCutin>();
        if (existing != null) Object.DestroyImmediate(existing.gameObject); // 구조가 바뀌었으므로 재생성

        var root = new GameObject("@UltCutin", typeof(Canvas), typeof(CanvasScaler),
            typeof(ResolutionFitter), typeof(UltCutin));
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.overrideSorting = true;
        canvas.sortingOrder = 1000;  // 모든 HUD 위
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);

        // 반투명 암막
        var dim = new GameObject("Dim", typeof(Image));
        dim.transform.SetParent(root.transform, false);
        var dr = (RectTransform)dim.transform;
        dr.anchorMin = Vector2.zero; dr.anchorMax = Vector2.one;
        dr.offsetMin = Vector2.zero; dr.offsetMax = Vector2.zero;
        dim.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.72f);
        dim.GetComponent<Image>().raycastTarget = false;

        // 좌우 화면 — 라운드 패널(±568) 위치, 영상 비율 834:1112 ≈ 3:4
        var raws = new RawImage[2];
        var vps = new UnityEngine.Video.VideoPlayer[2];
        for (int i = 0; i < 2; i++)
        {
            string side = i == 0 ? "P1" : "P2";
            string rtPath = $"Assets/Settings/UltCutinRT_{side}.renderTexture";
            var rt = AssetDatabase.LoadAssetAtPath<RenderTexture>(rtPath);
            if (rt == null)
            {
                rt = new RenderTexture(834, 1112, 0, RenderTextureFormat.ARGB32);
                AssetDatabase.CreateAsset(rt, rtPath);
            }

            var go = new GameObject($"{side}Screen", typeof(RawImage), typeof(UnityEngine.Video.VideoPlayer));
            go.transform.SetParent(root.transform, false);
            // 화면보다 크게 잡고 위로 올려 상단 로스터까지 완전히 덮는다 (비율 834:1112 = 0.75 유지)
            // 패널 폭(681)에 맞춘 크기 — 화면 세로 중앙(y=0) 정렬, 좌우 같은 높이
            var r = (RectTransform)go.transform;
            r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
            r.pivot = new Vector2(0.5f, 0.5f);
            r.anchoredPosition = new Vector2(i == 0 ? -568f : 568f, 0f);
            r.sizeDelta = new Vector2(681, 908);

            var raw = go.GetComponent<RawImage>();
            raw.texture = rt;
            raw.raycastTarget = false;
            raws[i] = raw;

            var vp = go.GetComponent<UnityEngine.Video.VideoPlayer>();
            vp.targetTexture = rt;
            vps[i] = vp;
        }

        var so = new SerializedObject(root.GetComponent<UltCutin>());
        var sp = so.FindProperty("screens");
        var pp = so.FindProperty("players");
        sp.arraySize = 2;
        pp.arraySize = 2;
        for (int i = 0; i < 2; i++)
        {
            sp.GetArrayElementAtIndex(i).objectReferenceValue = raws[i];
            pp.GetArrayElementAtIndex(i).objectReferenceValue = vps[i];
        }
        so.ApplyModifiedProperties();

        AssetDatabase.SaveAssets();
        Debug.Log("[GameSceneSetup] @UltCutin 생성 (2코스트 컷인 — 좌우 동시)");
    }

    static T Ensure<T>(GameObject go) where T : Component
    {
        var c = go.GetComponent<T>();
        if (c == null) c = go.AddComponent<T>();
        return c;
    }
}
