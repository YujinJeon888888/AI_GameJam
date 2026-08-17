using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UITitle : UIHUD
{
    public enum Texts { TitleText, GuideText }
    public enum Imgs { LogoImage }

    Vector2 _logoBase;
    bool _logoCached;

    public override void Init()
    {
        Bind<TextMeshProUGUI>(typeof(Texts));
        Bind<Image>(typeof(Imgs));
    }

    /// <summary>로고 바운스 등장 → 둥둥 float.</summary>
    void PlayLogoIntro()
    {
        var logo = Get<Image>((int)Imgs.LogoImage);
        if (logo == null || !logo.enabled) return;
        var rt = logo.rectTransform;
        if (!_logoCached) { _logoBase = rt.anchoredPosition; _logoCached = true; }

        rt.DOKill();
        logo.transform.DOKill();
        rt.anchoredPosition = _logoBase;
        logo.transform.localScale = Vector3.zero;
        // 무한 루프 트윈은 Sequence 밖에서 시작해야 한다(DOTween 경고 방지)
        logo.transform.DOScale(1f, 0.6f).SetEase(Ease.OutBack)
            .SetLink(gameObject, LinkBehaviour.KillOnDisable)
            .OnComplete(() => rt.DOAnchorPosY(_logoBase.y + 16f, 1.3f)
                .SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine)
                .SetLink(gameObject, LinkBehaviour.KillOnDisable));
    }

    public void SetTexts(string title, string guide)
    {
        Get<TextMeshProUGUI>((int)Texts.TitleText).text = title;
        Get<TextMeshProUGUI>((int)Texts.GuideText).text = guide;
    }

    Vector2 _titleBase;
    bool _baseCached;

    public void PlayIntro()
    {
        var title = Get<TextMeshProUGUI>((int)Texts.TitleText);
        var guide = Get<TextMeshProUGUI>((int)Texts.GuideText);
        var rect = title.rectTransform;
        PlayLogoIntro();

        if (!_baseCached) { _titleBase = rect.anchoredPosition; _baseCached = true; }

        rect.DOKill();
        rect.anchoredPosition = _titleBase;
        title.transform.localScale = Vector3.zero;
        // 바운스 인 → (완료 후) 둥둥 float 루프. 루프는 Sequence 밖에서 시작
        title.transform.DOScale(1f, 0.6f).SetEase(Ease.OutBack)
            .SetLink(gameObject, LinkBehaviour.KillOnDisable)
            .OnComplete(() => rect.DOAnchorPosY(_titleBase.y + 14f, 1.3f)
                .SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine)
                .SetLink(gameObject, LinkBehaviour.KillOnDisable));

        guide.DOKill();
        var c = guide.color; c.a = 1f; guide.color = c;
        guide.DOFade(0.3f, 0.7f).SetLoops(-1, LoopType.Yoyo)
            .SetLink(gameObject, LinkBehaviour.KillOnDisable);
    }
}
