using System.Collections;
using DG.Tweening;
using UnityEngine;

/// <summary>DOTween 기반 공용 쫀득 헬퍼.</summary>
public static class UIJuice
{
    public static void PopIn(Transform t, float dur = 0.35f)
    {
        t.DOKill();
        t.localScale = Vector3.zero;
        t.DOScale(1f, dur).SetEase(Ease.OutBack).SetUpdate(true)
            .SetLink(t.gameObject, LinkBehaviour.KillOnDisable);
    }

    /// <summary>화면 전환 — 페이드 + 살짝 확대 인. CanvasGroup 없으면 만들어 붙임.</summary>
    public static void ScreenIn(Component ui, float fade = 0.18f)
    {
        var cg = ui.GetComponent<CanvasGroup>();
        if (cg == null) cg = ui.gameObject.AddComponent<CanvasGroup>();
        cg.DOKill();
        cg.alpha = 0f;
        cg.DOFade(1f, fade).SetLink(ui.gameObject, LinkBehaviour.KillOnDisable);

        // 1.03 → 1 (오버스캔) — 축소 시작이면 트윈이 끊겼을 때 가장자리 여백이 남는다
        var tr = ui.transform;
        tr.localScale = Vector3.one * 1.03f;
        tr.DOScale(1f, Mathf.Max(fade, 0.22f)).SetEase(Ease.OutQuad)
            .SetLink(ui.gameObject, LinkBehaviour.KillOnDisable);
    }

    /// <summary>
    /// TMP 텍스트에 흰 외곽선. (머티리얼 인스턴스 1회 생성 — Init에서만 호출할 것)
    /// SDF 외곽선은 글자 경계에서 안쪽으로도 먹고 들어가므로, faceDilate로 글자를 먼저 굵혀
    /// 속살을 확보한 뒤 얇게 두른다.
    /// </summary>
    public static void AddOutline(TMPro.TMP_Text t, float width = 0.25f, float faceDilate = 0.28f)
    {
        if (t == null) return;
        var mat = t.fontMaterial;   // 인스턴스화
        mat.EnableKeyword("OUTLINE_ON");
        mat.SetColor(TMPro.ShaderUtilities.ID_OutlineColor, Color.white);
        mat.SetFloat(TMPro.ShaderUtilities.ID_OutlineWidth, width);
        mat.SetFloat(TMPro.ShaderUtilities.ID_FaceDilate, faceDilate);
    }

    /// <summary>타이머 임박 화면 테두리 펄스. on=true면 맥동 시작, false면 정지+투명.</summary>
    public static void DangerPulse(UnityEngine.UI.Image vignette, bool on)
    {
        if (vignette == null) return;
        if (!on)
        {
            vignette.DOKill();
            var c = vignette.color; c.a = 0f; vignette.color = c;
            return;
        }
        if (DOTween.IsTweening(vignette)) return; // 이미 맥동 중
        var c0 = vignette.color; c0.a = 0f; vignette.color = c0;
        vignette.DOFade(0.45f, 0.35f).SetLoops(-1, LoopType.Yoyo)
            .SetLink(vignette.gameObject, LinkBehaviour.KillOnDisable);
    }

    /// <summary>UI 파티클 버스트 — 색색 사각형이 사방으로 튀며 사라짐 (승자 연출 등).</summary>
    public static void Burst(RectTransform parent, Vector2 pos, int count = 14)
    {
        for (int i = 0; i < count; i++)
        {
            var go = new GameObject("burst", typeof(UnityEngine.UI.Image));
            var img = go.GetComponent<UnityEngine.UI.Image>();
            img.raycastTarget = false;
            img.color = Color.HSVToRGB(Random.value, 0.55f, 1f);
            var r = (RectTransform)go.transform;
            r.SetParent(parent, false);
            float s = Random.Range(10f, 22f);
            r.sizeDelta = new Vector2(s, s);
            r.anchoredPosition = pos;
            r.localRotation = Quaternion.Euler(0, 0, Random.Range(0f, 90f));
            var dir = Random.insideUnitCircle.normalized;
            float dist = Random.Range(140f, 300f);
            var seq = DOTween.Sequence().SetUpdate(true)
                .Append(r.DOAnchorPos(pos + dir * dist, Random.Range(0.45f, 0.7f)).SetEase(Ease.OutCubic))
                .Join(r.DORotate(new Vector3(0, 0, Random.Range(-180f, 180f)), 0.6f, RotateMode.FastBeyond360))
                .Join(img.DOFade(0f, 0.6f));
            seq.OnKill(() => { if (go != null) Object.Destroy(go); });
            seq.SetLink(parent.gameObject, LinkBehaviour.KillOnDisable);
        }
    }

    /// <summary>히트스톱 — 호스트는 비활성화 안 되는 오브젝트(GameFlowController)로.</summary>
    public static void HitStop(MonoBehaviour host, float dur = 0.08f)
    {
        if (host == null || Time.timeScale < 1f) return;
        host.StartCoroutine(HitStopCo(dur));
    }

    static IEnumerator HitStopCo(float dur)
    {
        Time.timeScale = 0.05f;
        yield return new WaitForSecondsRealtime(dur);
        Time.timeScale = 1f;
    }
}
