using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

/// <summary>
/// 2코스트 캐릭터 컷인 영상. 좌우 플레이어 패널 위치에서 동시에 재생한다.
/// StreamingAssets의 ult_{타입}.mp4 — WebGL은 VideoClip을 못 쓰므로 URL + RenderTexture.
/// </summary>
public class UltCutin : MonoBehaviour
{
    [SerializeField] RawImage[] screens = new RawImage[2];
    [SerializeField] VideoPlayer[] players = new VideoPlayer[2];

    public event Action Finished;

    Canvas _canvas;
    readonly RenderTexture[] _ownedRT = new RenderTexture[2];
    readonly bool[] _running = new bool[2];
    readonly Vector2[] _screenBase = new Vector2[2];
    readonly Vector2[] _screenSizeBase = new Vector2[2];
    bool _active;
    bool _centerMode;   // 결과 화면(가운데 재생) — 이때는 아무 키로나 스킵

    void Awake()
    {
        _canvas = GetComponent<Canvas>();
        if (_canvas != null) _canvas.enabled = false;

        for (int i = 0; i < 2; i++)
        {
            var p = players[i];
            if (p == null) continue;
            p.source = VideoSource.Url;                      // WebGL은 VideoClip 미지원
            p.audioOutputMode = VideoAudioOutputMode.Direct; // WebGL은 AudioSource 모드 미지원
            p.playOnAwake = false;
            p.isLooping = false;
            p.waitForFirstFrame = true;
            // RT 참조가 비면 RawImage가 흰 사각형으로만 보인다 → 런타임 생성해 붙임
            if (p.targetTexture == null)
            {
                _ownedRT[i] = new RenderTexture(834, 1112, 0, RenderTextureFormat.ARGB32) { name = $"UltCutinRT{i} (runtime)" };
                p.targetTexture = _ownedRT[i];
            }
            p.renderMode = VideoRenderMode.RenderTexture;
            if (screens[i] != null) screens[i].texture = p.targetTexture;
            int idx = i;
            p.loopPointReached += _ => OnOneEnd(idx);
            if (screens[i] != null)
            {
                screens[i].enabled = false;
                _screenBase[i] = screens[i].rectTransform.anchoredPosition;
                _screenSizeBase[i] = screens[i].rectTransform.sizeDelta;
            }
        }
    }

    /// <summary>결과 화면용 — 화면 세로 중앙(y=0)에서 잘리지 않게 재생.</summary>
    public void PlayCenter(HandType hand)
    {
        if (screens[0] != null)
        {
            var rt = screens[0].rectTransform;
            rt.anchoredPosition = Vector2.zero;
            // 화면 높이(1080)에 맞춤 — 비율 0.75 유지, 잘림 없음
            rt.sizeDelta = new Vector2(810f, 1080f);
        }
        Play(hand, null);
        _centerMode = true;   // Play가 false로 초기화하므로 그 뒤에 설정
    }

    /// <summary>둘 다 2코스트면 양쪽 동시 재생. null이면 그쪽은 건너뜀.</summary>
    public void Play(HandType? p1, HandType? p2)
    {
        if (!p1.HasValue && !p2.HasValue) { Finished?.Invoke(); return; }

        _active = true;
        _centerMode = false;   // 기본은 개별 스킵 (PlayCenter가 뒤에서 true로 덮는다)
        if (_canvas != null) _canvas.enabled = true;

        StartOne(0, p1);
        StartOne(1, p2);
    }

    void StartOne(int i, HandType? hand)
    {
        var scr = screens[i];
        var p = players[i];
        if (scr == null || p == null) { _running[i] = false; return; }

        if (!hand.HasValue)
        {
            _running[i] = false;
            scr.enabled = false;
            return;
        }

        _running[i] = true;
        // 캔버스를 껐다 켜는 구조라 컴포넌트가 비활성일 수 있다 — 재생 전 보장
        if (!p.gameObject.activeSelf) p.gameObject.SetActive(true);
        if (!p.enabled) p.enabled = true;
        scr.DOKill();
        scr.enabled = true;
        var c = scr.color; c.a = 0f; scr.color = c;
        scr.DOFade(1f, 0.15f).SetUpdate(true).SetLink(gameObject);

        p.url = $"{Application.streamingAssetsPath}/ult_{hand.Value}.mp4";
        p.Play();
    }

    void OnOneEnd(int i)
    {
        if (!_running[i]) return;
        _running[i] = false;
        var p = players[i];
        if (p != null) p.Stop();

        var scr = screens[i];
        if (scr != null)
        {
            scr.DOKill();
            scr.DOFade(0f, 0.2f).SetUpdate(true).SetLink(gameObject)
                .OnComplete(() => scr.enabled = false);
        }
        TryFinish();
    }

    void TryFinish()
    {
        if (!_active || _running[0] || _running[1]) return;
        _active = false;
        // 페이드아웃이 끝난 뒤 다음 연출로
        DOVirtual.DelayedCall(0.22f, () =>
        {
            if (_canvas != null) _canvas.enabled = false;
            // 중앙 재생으로 바꿨던 위치·크기 원복
            for (int i = 0; i < 2; i++)
            {
                if (screens[i] == null) continue;
                screens[i].rectTransform.anchoredPosition = _screenBase[i];
                screens[i].rectTransform.sizeDelta = _screenSizeBase[i];
            }
            Finished?.Invoke();
        }).SetUpdate(true).SetLink(gameObject);
    }

    void Update()
    {
        if (!_active) return;

        // 자기 쪽 컷인은 자기 확인 키로만 스킵 (상대가 끊지 못하게)
        if (_centerMode)
        {
            if (PlayerInputPoll.AnyConfirm() && _running[0]) OnOneEnd(0);
            return;
        }
        for (int i = 0; i < 2; i++)
            if (_running[i] && PlayerInputPoll.Poll(i).confirm) OnOneEnd(i);
    }
}
