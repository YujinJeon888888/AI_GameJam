using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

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

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();
        Debug.Log("[GameSceneSetup] 씬 세팅 완료 (저장됨)");
    }

    static T Ensure<T>(GameObject go) where T : Component
    {
        var c = go.GetComponent<T>();
        if (c == null) c = go.AddComponent<T>();
        return c;
    }
}
