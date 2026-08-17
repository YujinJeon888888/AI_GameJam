using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// SoundLibrary.asset에 BGM(팀 제작)과 SFX(Feel 데모 임시 클립)를 배선한다.
/// SFX는 플레이스홀더 — 팀 클립이 오면 아래 SfxMap 경로만 바꾸고 다시 실행하면 된다.
/// </summary>
public static class SoundWirer
{
    const string LibPath = "Assets/Sound/Data/SoundLibrary.asset";

    static readonly (GamePhase phase, string clip)[] BgmMap =
    {
        (GamePhase.Title, "Assets/Sound/Audio/BGM/BGM_Title.mp3"),
        (GamePhase.Draft, "Assets/Sound/Audio/BGM/BGM_CharacterDraft.mp3"),
        (GamePhase.Round, "Assets/Sound/Audio/BGM/BGM_Battle.mp3"),
        (GamePhase.Result, "Assets/Sound/Audio/BGM/BGM_Victory.mp3"),
    };

    // 임시: Feel 데모 사운드 (Asset Store EULA — 최종 빌드 포함 가능).
    // NiceVibrations 햅틱팩은 CC BY-NC라 의도적으로 제외.
    const string Demos = "Assets/Feel/FeelDemos";
    const string Seq = "Assets/Feel/MMFeedbacks/Demos/SequencingDemo/Sounds";

    static readonly (SFXType type, string clip)[] SfxMap =
    {
        (SFXType.PickMove,      $"{Seq}/MMSequencingClick.wav"),      // 커서 이동 틱
        (SFXType.PickConfirm,   $"{Demos}/Blob/Sounds/FeelBlobNote1.wav"),   // 픽 확정(코스트별 피치)
        (SFXType.TimerTick,     $"{Seq}/Kit/MMSequencingTick.wav"),   // 초 단위 틱
        (SFXType.Deny,          $"{Demos}/Duck/Sounds/FeelDuckDenied.wav"),  // 예산 부족 경고
        (SFXType.TurnSwitch,    $"{Demos}/Duck/Sounds/FeelDuckWoosh.wav"),   // 1P↔2P 턴 전환
        (SFXType.DraftComplete, $"{Demos}/Blob/Sounds/FeelBlobNote2.wav"),   // 5픽 완료
        (SFXType.CallBeat,      "Assets/Sound/Audio/SFX/SFX_CallRPS.mp3"), // "가위바위보!" 육성 (팀 녹음)
        (SFXType.RoundReveal,   $"{Demos}/Duck/Sounds/FeelDuckBoom.wav"),    // 공개 임팩트
        (SFXType.MatchWin,      $"{Demos}/Blob/Sounds/FeelBlobNote3.wav"),   // 매치 승리
        (SFXType.UIClick,       $"{Seq}/MMSequencingClick.wav"),
    };

    [MenuItem("Tools/Game/4. Wire BGM + SFX")]
    public static void Wire()
    {
        var lib = AssetDatabase.LoadAssetAtPath<SoundLibrarySO>(LibPath);
        if (lib == null)
        {
            Debug.LogError($"[SoundWirer] SoundLibrary 없음: {LibPath}");
            return;
        }

        // ── BGM ──
        var bgm = new List<SoundLibrarySO.BGMEntry>(lib.bgmEntries ?? new SoundLibrarySO.BGMEntry[0]);
        int bgmOk = 0;
        foreach (var (phase, path) in BgmMap)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            if (clip == null) { Debug.LogWarning($"[SoundWirer] BGM 없음: {path}"); continue; }
            int i = bgm.FindIndex(e => e.phase == phase);
            var entry = new SoundLibrarySO.BGMEntry { phase = phase, clip = clip };
            if (i >= 0) bgm[i] = entry; else bgm.Add(entry);
            bgmOk++;
        }
        lib.bgmEntries = bgm.ToArray();

        // ── SFX ──
        var sfx = new List<SoundLibrarySO.SFXEntry>(lib.sfxEntries ?? new SoundLibrarySO.SFXEntry[0]);
        int sfxOk = 0;
        foreach (var (type, path) in SfxMap)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            if (clip == null) { Debug.LogWarning($"[SoundWirer] SFX 없음: {path}"); continue; }
            int i = sfx.FindIndex(e => e.type == type);
            var entry = new SoundLibrarySO.SFXEntry { type = type, clips = new[] { clip } };
            if (i >= 0) sfx[i] = entry; else sfx.Add(entry);
            sfxOk++;
        }
        lib.sfxEntries = sfx.ToArray();

        EditorUtility.SetDirty(lib);
        AssetDatabase.SaveAssets();
        Debug.Log($"[SoundWirer] BGM {bgmOk}개 · SFX {sfxOk}개 배선 완료 (SFX는 Feel 데모 임시 클립)");
    }
}
