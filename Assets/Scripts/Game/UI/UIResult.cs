using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UIResult : UIHUD
{
    public enum Texts { WinnerText, ScoreText, GuideText, BgSpam }
    public enum Imgs { WinnerIcon, Silhouette }

    public override void Init()
    {
        Bind<TextMeshProUGUI>(typeof(Texts));
        Bind<Image>(typeof(Imgs));
    }

    public void Play(int winner, int score1, int score2, Sprite lastPick)
    {
        // 승자가 마지막으로 낸 캐릭터 — 일러가 있으면 실루엣 대신 그것만 보여준다
        var icon = Get<Image>((int)Imgs.WinnerIcon);
        var sil = Get<Image>((int)Imgs.Silhouette);
        if (lastPick != null)
        {
            icon.gameObject.SetActive(true);
            icon.sprite = lastPick;
            sil.enabled = false;
            UIJuice.PopIn(icon.transform, 0.5f);
        }
        else
        {
            icon.gameObject.SetActive(false);
            sil.enabled = true;
        }
        var w = Get<TextMeshProUGUI>((int)Texts.WinnerText);
        var s = Get<TextMeshProUGUI>((int)Texts.ScoreText);
        var g = Get<TextMeshProUGUI>((int)Texts.GuideText);
        PlayBgSpam(winner);

        // Text Animator 태그 — 무지개 + 글자별 흔들림 + 바운스
        w.text = $"<rainb><wiggle><bounce>{winner + 1}P WIN!!</bounce></wiggle></rainb>";
        g.text = "확인 키를 누르면 타이틀로";

        // 승리 텍스트: 과장된 오버슛 등장 → 촐싹대는 루프 (루프 트윈은 시퀀스 밖에서 시작)
        var wt = w.transform;
        var wr = w.rectTransform;
        wt.DOKill();
        wr.DOKill();
        if (!_baseCached) { _winnerBase = wr.anchoredPosition; _baseCached = true; }
        wr.anchoredPosition = _winnerBase;
        wt.localScale = Vector3.zero;
        wt.localRotation = Quaternion.identity;

        transform.DOKill();
        transform.DOShakePosition(0.6f, 26f, 30).SetLink(gameObject, LinkBehaviour.KillOnDisable);

        DOTween.Sequence().SetLink(gameObject, LinkBehaviour.KillOnDisable)
            .Append(wt.DOScale(1.55f, 0.32f).SetEase(Ease.OutBack))
            .AppendCallback(() => UIJuice.Burst((RectTransform)transform, _winnerBase, 22))
            .Append(wt.DOScale(0.82f, 0.11f))
            .Append(wt.DOScale(1.22f, 0.09f))
            .Append(wt.DOScale(0.94f, 0.09f))
            .Append(wt.DOScale(1f, 0.1f))
            .AppendCallback(StartWinnerIdle);

        // 스코어 카운트업
        s.transform.DOKill();
        float t = 0f;
        s.text = "P1 0 : 0 P2";
        DOTween.To(() => t, x =>
        {
            t = x;
            s.text = $"P1 {Mathf.RoundToInt(score1 * t)} : {Mathf.RoundToInt(score2 * t)} P2";
        }, 1f, 0.8f).SetLink(gameObject, LinkBehaviour.KillOnDisable);

        g.DOKill();
        var c = g.color; c.a = 1f; g.color = c;
        g.DOFade(0.25f, 0.6f).SetLoops(-1, LoopType.Yoyo)
            .SetLink(gameObject, LinkBehaviour.KillOnDisable);
    }

    Vector2 _winnerBase, _spamBase;
    bool _baseCached, _spamCached;

    /// <summary>배경을 "nP WINS!"로 도배 + 위로 흐르는 무한 스크롤.</summary>
    void PlayBgSpam(int winner)
    {
        var spam = Get<TextMeshProUGUI>((int)Texts.BgSpam);
        if (spam == null) return;   // 프리팹 리베이크 전이면 건너뜀
        // 반복 단위마다 색상환을 돌려 무지개로 (글자별 <rainb>는 3천 자에 걸리면 WebGL에서 무겁다)
        var sb = new System.Text.StringBuilder(16000);
        string unit = $"{winner + 1}P WINS! ";
        for (int i = 0; i < 420; i++)
        {
            var c = Color.HSVToRGB(i * 0.021f % 1f, 0.72f, 1f);
            c.a = 0.30f;
            sb.Append("<color=#").Append(ColorUtility.ToHtmlStringRGBA(c)).Append('>')
              .Append(unit).Append("</color>");
        }
        spam.text = sb.ToString();
        spam.color = Color.white;   // 실제 색은 태그가 결정

        var sr = spam.rectTransform;
        if (!_spamCached) { _spamBase = sr.anchoredPosition; _spamCached = true; }
        sr.DOKill();
        sr.anchoredPosition = _spamBase;
        // 두 줄 높이(44 * 1.2 * 2)만큼 올린 뒤 되돌리면 이음새가 안 보인다
        sr.DOAnchorPosY(_spamBase.y + 105.6f, 2.6f)
            .SetLoops(-1, LoopType.Restart).SetEase(Ease.Linear)
            .SetLink(gameObject, LinkBehaviour.KillOnDisable);
    }

    /// <summary>등장 후 계속 촐싹대는 루프 — 스케일 펄스 + 좌우 갸웃 + 위아래 통통 + 반복 폭죽.</summary>
    void StartWinnerIdle()
    {
        var w = Get<TextMeshProUGUI>((int)Texts.WinnerText);
        var wt = w.transform;
        var wr = w.rectTransform;

        wt.localRotation = Quaternion.Euler(0, 0, -10f);
        wt.DOLocalRotate(new Vector3(0, 0, 10f), 0.2f)
            .SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine)
            .SetLink(gameObject, LinkBehaviour.KillOnDisable);

        wt.DOScale(1.16f, 0.26f)
            .SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine)
            .SetLink(gameObject, LinkBehaviour.KillOnDisable);

        wr.DOAnchorPosY(_winnerBase.y + 22f, 0.34f)
            .SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine)
            .SetLink(gameObject, LinkBehaviour.KillOnDisable);

        DOVirtual.DelayedCall(0.6f, () => UIJuice.Burst((RectTransform)transform, _winnerBase, 10))
            .SetLoops(-1).SetLink(gameObject);
    }
}
