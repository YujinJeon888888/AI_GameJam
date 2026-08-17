using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.Video;

[RequireComponent(typeof(VideoPlayer))]
public class CutscenePlayer : MonoBehaviour
{
    [SerializeField] string fileName = "cutscene.mp4";
    [SerializeField] RawImage screen;
    [SerializeField] bool skippable = true;
    [SerializeField] bool playOnStart = true;

    public event Action Finished;

    VideoPlayer player;

    void Awake()
    {
        player = GetComponent<VideoPlayer>();
        player.source = VideoSource.Url;                       // WebGL은 VideoClip 미지원
        player.audioOutputMode = VideoAudioOutputMode.Direct;  // WebGL은 AudioSource 모드 미지원
        player.playOnAwake = false;
        player.isLooping = false;
        player.waitForFirstFrame = true;
        player.loopPointReached += OnReachedEnd;
        player.prepareCompleted += OnPrepared;
        player.errorReceived += OnError;

        // RenderTexture 참조가 비어 있으면(프리팹 참조 유실) 런타임에 만들어 붙인다.
        // 이게 null이면 RawImage가 텍스처 없이 흰 사각형만 그려진다.
        if (player.targetTexture == null)
        {
            _ownedRT = new RenderTexture(1280, 720, 0, RenderTextureFormat.ARGB32) { name = "CutsceneRT (runtime)" };
            player.targetTexture = _ownedRT;
        }
        player.renderMode = VideoRenderMode.RenderTexture;
        screen.texture = player.targetTexture;   // RawImage가 같은 RT를 보게 맞춤

        screen.enabled = false;
    }

    RenderTexture _ownedRT;

    void OnPrepared(VideoPlayer p)
    {
        // 첫 프레임이 준비된 뒤에 화면을 켠다 — 준비 전엔 RenderTexture가 비어 흰 화면으로 보인다
        if (_stopping) return;
        p.Play();
        _skipAllowedAt = Time.time + SkipGuard;
        Debug.Log($"[Cutscene] 준비 완료 → 재생. {p.width}x{p.height}, {p.frameCount}프레임, RT={(p.targetTexture != null ? p.targetTexture.name : "없음")}");
        screen.DOKill();
        screen.enabled = true;
        screen.color = new Color(1f, 1f, 1f, 0f);
        screen.DOFade(1f, 0.2f).SetLink(gameObject);
    }

    void OnError(VideoPlayer p, string msg)
    {
        Debug.LogError($"[CutscenePlayer] 재생 실패: {msg}\nurl={p.url}");
        Stop();   // 영상이 안 되면 흰 화면으로 멈추지 말고 타이틀로 넘어간다
    }

    void Start()
    {
        if (playOnStart) Play();
    }

    void OnDestroy()
    {
        player.loopPointReached -= OnReachedEnd;
        player.prepareCompleted -= OnPrepared;
        player.errorReceived -= OnError;
        if (_ownedRT != null) _ownedRT.Release();
    }

    public void Play()
    {
        _stopping = false;
        screen.DOKill();
        screen.enabled = false;       // 준비 완료(OnPrepared) 후에 켠다
        screen.color = Color.white;
        player.url = Application.streamingAssetsPath + "/" + fileName;
        Debug.Log($"[Cutscene] Prepare 시작 url={player.url}");
        player.Prepare();
    }

    void Update()
    {
        // 재생 시작 직후엔 스킵 무시 — 에디터 Play 버튼 클릭/직전 입력이 스킵으로 먹히는 것 방지
        if (skippable && screen.enabled && Time.time >= _skipAllowedAt && SkipPressed()) Stop();
    }

    float _skipAllowedAt;
    const float SkipGuard = 0.8f;

    static bool SkipPressed()
    {
        // 마우스는 제외 — 에디터에서 Play 버튼 클릭이 그대로 스킵으로 들어온다
        var kb = Keyboard.current;
        return kb != null && kb.anyKey.wasPressedThisFrame;
    }

    void OnReachedEnd(VideoPlayer _) => Stop();

    bool _stopping;

    /// <summary>암전으로 페이드아웃한 뒤 Finished — 타이틀은 이어서 페이드인한다.</summary>
    void Stop()
    {
        if (_stopping) return;
        _stopping = true;
        Debug.Log($"[Cutscene] Stop 호출 — frame={player.frame}/{player.frameCount}, isPlaying={player.isPlaying}, t={Time.time:F2}");

        screen.DOKill();
        screen.DOColor(Color.black, FadeOutTime)
            .SetLink(gameObject)
            .OnComplete(() =>
            {
                player.Stop();
                screen.enabled = false;
                Finished?.Invoke();
            });
    }

    const float FadeOutTime = 0.5f;
}
