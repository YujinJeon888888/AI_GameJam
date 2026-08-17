using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 화면비에 따라 CanvasScaler 기준축을 바꿔 UI가 절대 잘리지 않게 한다.
/// 기준(16:9)보다 넓은 화면 → 높이 기준(match=1), 좁은 화면 → 너비 기준(match=0).
/// 고정 match(0.5)는 21:9에서 세로가, 16:10에서 가로가 잘리는 문제가 있다.
/// </summary>
[RequireComponent(typeof(CanvasScaler))]
public class ResolutionFitter : MonoBehaviour
{
    const float RefAspect = 1920f / 1080f;

    CanvasScaler _scaler;
    int _w, _h;

    void Awake()
    {
        _scaler = GetComponent<CanvasScaler>();
        Apply();
    }

    void Update()
    {
        if (Screen.width != _w || Screen.height != _h) Apply();
    }

    void Apply()
    {
        _w = Mathf.Max(1, Screen.width);
        _h = Mathf.Max(1, Screen.height);
        _scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        _scaler.referenceResolution = new Vector2(1920, 1080);
        _scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        _scaler.matchWidthOrHeight = (float)_w / _h > RefAspect ? 1f : 0f;
    }
}
