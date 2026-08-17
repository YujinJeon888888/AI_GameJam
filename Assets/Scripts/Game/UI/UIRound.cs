using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 라운드 통합 화면 (피그마 시안): 블라인드 픽 → 동시 공개 → 판정이 한 화면에서 진행.
/// 좌우 대형 패널 = 캐릭터 등장 연출 영역, 상단 = 고정 로스터 + 키 힌트.
/// </summary>
public class UIRound : UIHUD
{
    public enum Texts
    {
        RoundText, ScoreLeft, ScoreRight, TimerLabel, TimerText,
        P1Label, P2Label,
        P1Slot0, P1Slot1, P1Slot2, P1Slot3, P1Slot4,
        P2Slot0, P2Slot1, P2Slot2, P2Slot3, P2Slot4,
        P1Key0, P1Key1, P1Key2, P1Key3, P1Key4,
        P2Key0, P2Key1, P2Key2, P2Key3, P2Key4,
        P1Status, P2Status, P1Name, P2Name,
        P1SlotStar0, P1SlotStar1, P1SlotStar2, P1SlotStar3, P1SlotStar4,
        P2SlotStar0, P2SlotStar1, P2SlotStar2, P2SlotStar3, P2SlotStar4,
        OutcomeText, GuideText, CenterHint,
    }

    public enum Imgs
    {
        TimerBar, FlashOverlay, P1Panel, P2Panel, P1Icon, P2Icon,
        P1SlotBg0, P1SlotBg1, P1SlotBg2, P1SlotBg3, P1SlotBg4,
        P2SlotBg0, P2SlotBg1, P2SlotBg2, P2SlotBg3, P2SlotBg4,
        P1Mark0, P1Mark1, P1Mark2, P1Mark3, P1Mark4,
        P2Mark0, P2Mark1, P2Mark2, P2Mark3, P2Mark4,
        P1SlotIcon0, P1SlotIcon1, P1SlotIcon2, P1SlotIcon3, P1SlotIcon4,
        P2SlotIcon0, P2SlotIcon1, P2SlotIcon2, P2SlotIcon3, P2SlotIcon4,
        DangerVignette,
    }

    public enum Kind { Cost, Hand, Draw }

    static readonly Color PanelColor = new Color(0.13f, 0.12f, 0.22f);
    static readonly Color PanelDim = new Color(0.09f, 0.08f, 0.13f);
    static readonly Color SlotUsed = new Color(0.4f, 0.38f, 0.45f);
    static readonly Color SlotNormal = Color.white;
    static readonly Color LoserGray = new Color(0.45f, 0.45f, 0.5f);

    Sprite[] _hands;
    readonly Dictionary<TextMeshProUGUI, string> _lastText = new();
    readonly Sequence[] _idle = new Sequence[2];
    bool _ready1, _ready2, _impacted;
    int _lastSec = -1;
    Vector2 _iconBase = new Vector2(0, -80);   // 베이커의 P1Icon/P2Icon 위치와 일치해야 함

    public override void Init()
    {
        Bind<TextMeshProUGUI>(typeof(Texts));
        Bind<Image>(typeof(Imgs));
        _hands = new[]
        {
            Resources.Load<Sprite>("Game/hand_scissors"),
            Resources.Load<Sprite>("Game/hand_rock"),
            Resources.Load<Sprite>("Game/hand_paper"),
        };
    }

    public Sprite HandSprite(HandType h) => _hands[(int)h];

    void SetText(TextMeshProUGUI t, string s)
    {
        if (_lastText.TryGetValue(t, out var prev) && prev == s) return;
        _lastText[t] = s;
        t.text = s;
    }

    // ── 라운드 셋업 ─────────────────────────────────────

    public void SetupRound(CharacterDatabaseSO db, MatchState ms)
    {
        SetText(Get<TextMeshProUGUI>((int)Texts.RoundText), $"ROUND {ms.Round}");
        RefreshScore(ms.Score[0], ms.Score[1], false);
        RefreshRoster(db, ms);
        ResetPanels();
        SetText(Get<TextMeshProUGUI>((int)Texts.OutcomeText), "");
        SetText(Get<TextMeshProUGUI>((int)Texts.GuideText), "");
        SetText(Get<TextMeshProUGUI>((int)Texts.CenterHint),
            "몰래 선택! 자기 슬롯 키를 눌러 픽 (1P: 1~5 / 2P: M N < > /)");
    }

    public void SetupSuddenDeath(MatchState ms)
    {
        var round = Get<TextMeshProUGUI>((int)Texts.RoundText);
        SetText(round, "서든데스!");
        round.transform.DOKill();
        round.transform.localScale = Vector3.one * 2f;
        round.transform.DOScale(1f, 0.35f).SetEase(Ease.OutBack)
            .SetLink(gameObject, LinkBehaviour.KillOnDisable);

        RefreshScore(ms.Score[0], ms.Score[1], false);
        ResetPanels();
        SetText(Get<TextMeshProUGUI>((int)Texts.OutcomeText), "");
        SetText(Get<TextMeshProUGUI>((int)Texts.GuideText), "진짜 가위바위보! 비기면 반복!");
        SetText(Get<TextMeshProUGUI>((int)Texts.CenterHint),
            "1P: 1/2/3 = 가위/바위/보   ·   2P: M/N/< = 가위/바위/보");
    }

    /// <summary>로스터 슬롯 + 사용완료 마킹(어둡게 + 빗금).</summary>
    public void RefreshRoster(CharacterDatabaseSO db, MatchState ms)
    {
        for (int p = 0; p < 2; p++)
        {
            int slotBase = p == 0 ? (int)Texts.P1Slot0 : (int)Texts.P2Slot0;
            int bgBase = p == 0 ? (int)Imgs.P1SlotBg0 : (int)Imgs.P2SlotBg0;
            int markBase = p == 0 ? (int)Imgs.P1Mark0 : (int)Imgs.P2Mark0;
            int iconBase = p == 0 ? (int)Imgs.P1SlotIcon0 : (int)Imgs.P2SlotIcon0;
            int starBase = p == 0 ? (int)Texts.P1SlotStar0 : (int)Texts.P2SlotStar0;
            for (int k = 0; k < 5; k++)
            {
                var c = db.characters[ms.Rosters[p][k]];
                var t = Get<TextMeshProUGUI>(slotBase + k);
                SetText(t, c.displayName);
                bool used = ms.Used[p][k];
                t.color = used ? SlotUsed : SlotNormal;

                var star = Get<TextMeshProUGUI>(starBase + k);
                SetText(star, Judge.CostStars(c.cost));
                star.color = used ? SlotUsed : new Color(1f, 0.84f, 0.15f);
                Get<Image>(bgBase + k).color = used
                    ? new Color(0.13f, 0.12f, 0.17f) : new Color(0.22f, 0.20f, 0.34f);
                var mark = Get<Image>(markBase + k);
                var mc = mark.color; mc.a = used ? 0.8f : 0f; mark.color = mc;

                var icon = Get<Image>(iconBase + k);   // 두상 — 사용 완료면 흐리게
                if (c.head == null) icon.enabled = false;
                else
                {
                    icon.enabled = true;
                    icon.sprite = c.head;
                    icon.color = used ? SlotUsed : SlotNormal;
                }
            }
        }
    }

    /// <summary>픽 대기 중 — 로스터 실루엣이 번갈아 나타나는 연출 (피그마).</summary>
    public void StartIdleCycle(int player, Sprite[] sprites)
    {
        StopIdleCycle(player);
        if (sprites == null || sprites.Length == 0) return;
        var icon = Get<Image>(player == 0 ? (int)Imgs.P1Icon : (int)Imgs.P2Icon);
        icon.gameObject.SetActive(true);
        icon.color = new Color(0.07f, 0.06f, 0.11f, 0.95f); // 실루엣 톤
        icon.rectTransform.anchoredPosition = _iconBase;
        icon.rectTransform.localScale = IconScale(player);
        icon.rectTransform.localRotation = Quaternion.identity;
        int i = 0;
        icon.sprite = sprites[0];
        _idle[player] = DOTween.Sequence().SetLink(gameObject, LinkBehaviour.KillOnDisable).SetLoops(-1)
            .AppendInterval(0.5f)
            .AppendCallback(() =>
            {
                i = (i + 1) % sprites.Length;
                icon.sprite = sprites[i];
            });
    }

    public void StopIdleCycle(int player)
    {
        _idle[player]?.Kill();
        _idle[player] = null;
        Get<Image>(player == 0 ? (int)Imgs.P1Icon : (int)Imgs.P2Icon).gameObject.SetActive(false);
    }

    /// <summary>2P 일러는 마주보도록 좌우반전 상태를 유지한다.</summary>
    static Vector3 IconScale(int player) => new Vector3(player == 1 ? -1f : 1f, 1f, 1f);

    void ResetPanels()
    {
        StopIdleCycle(0);
        StopIdleCycle(1);
        int pi = 0;
        foreach (var (panel, icon, name, status) in PanelSets())
        {
            panel.DOKill();
            panel.color = PanelColor;
            panel.transform.DOKill();
            panel.transform.localScale = Vector3.one;
            icon.DOKill();
            icon.gameObject.SetActive(false);
            icon.color = Color.white;
            icon.rectTransform.anchoredPosition = _iconBase;
            icon.rectTransform.localRotation = Quaternion.identity;
            icon.rectTransform.localScale = IconScale(pi++);
            name.DOKill();
            name.color = Color.white;
            name.transform.localScale = Vector3.one;
            SetText(name, "");
        }
    }

    (Image panel, Image icon, TextMeshProUGUI name, TextMeshProUGUI status)[] PanelSets() => new[]
    {
        (Get<Image>((int)Imgs.P1Panel), Get<Image>((int)Imgs.P1Icon),
         Get<TextMeshProUGUI>((int)Texts.P1Name), Get<TextMeshProUGUI>((int)Texts.P1Status)),
        (Get<Image>((int)Imgs.P2Panel), Get<Image>((int)Imgs.P2Icon),
         Get<TextMeshProUGUI>((int)Texts.P2Name), Get<TextMeshProUGUI>((int)Texts.P2Status)),
    };

    // ── 상태/타이머 ─────────────────────────────────────

    public void SetStatus(int player, string msg)
    {
        var t = Get<TextMeshProUGUI>(player == 0 ? (int)Texts.P1Status : (int)Texts.P2Status);
        t.transform.DOKill();
        t.transform.localScale = Vector3.one;
        SetText(t, msg);
    }

    public void StampStatus(int player, string msg)
    {
        var t = Get<TextMeshProUGUI>(player == 0 ? (int)Texts.P1Status : (int)Texts.P2Status);
        _lastText[t] = msg;
        t.text = msg;
        var tr = t.transform;
        tr.DOKill(true);
        tr.localScale = Vector3.one * 2.5f;
        DOTween.Sequence().SetLink(gameObject, LinkBehaviour.KillOnDisable)
            .Append(tr.DOScale(1f, 0.22f).SetEase(Ease.InQuad))
            .Append(tr.DOShakePosition(0.15f, 8f, 20));
    }

    public void SetTimer(float remain, float max)
    {
        float ratio = Mathf.Clamp01(remain / max);
        var bar = Get<Image>((int)Imgs.TimerBar);
        bar.rectTransform.localScale = new Vector3(ratio, 1f, 1f);
        bar.color = Color.Lerp(new Color(0.95f, 0.3f, 0.3f), new Color(0.35f, 0.9f, 0.45f), ratio);

        var t = Get<TextMeshProUGUI>((int)Texts.TimerText);
        int sec = Mathf.CeilToInt(Mathf.Max(0f, remain));
        t.text = sec.ToString();
        if (sec == _lastSec) return;
        _lastSec = sec;
        if (sec <= 3)
        {
            t.color = new Color(1f, 0.35f, 0.35f);
            t.transform.DOKill(true);
            t.transform.DOPunchScale(Vector3.one * 0.3f, 0.25f, 6)
                .SetLink(gameObject, LinkBehaviour.KillOnDisable);
        }
        else t.color = Color.white;
        UIJuice.DangerPulse(Get<Image>((int)Imgs.DangerVignette), sec > 0 && sec <= 2);
    }

    static readonly Color ScoreGreen = new Color(0.55f, 1f, 0.42f);

    void RefreshScore(int s1, int s2, bool punch)
    {
        var l = Get<TextMeshProUGUI>((int)Texts.ScoreLeft);
        var r = Get<TextMeshProUGUI>((int)Texts.ScoreRight);
        SetText(l, s1.ToString());
        SetText(r, s2.ToString());
        l.color = ScoreGreen;
        r.color = ScoreGreen;
        if (!punch) return;
        foreach (var t in new[] { l, r })
        {
            t.transform.DOKill(true);
            t.transform.DOPunchScale(Vector3.one * 0.4f, 0.35f, 6).SetUpdate(true)
                .SetLink(gameObject, LinkBehaviour.KillOnDisable);
        }
    }

    // ── 공개/판정 연출 ──────────────────────────────────

    public void PlayReveal(string name1, string name2, Sprite icon1, Sprite icon2,
        string banner, Kind kind, int winnerCard, int s1, int s2)
    {
        _ready1 = _ready2 = _impacted = false;

        var sets = PanelSets();
        var outcome = Get<TextMeshProUGUI>((int)Texts.OutcomeText);
        var flash = Get<Image>((int)Imgs.FlashOverlay);

        // 패널/아이콘 리셋 + 화면 밖 배치
        ResetPanels();
        for (int p = 0; p < 2; p++)
        {
            var icon = sets[p].icon;
            icon.gameObject.SetActive(true);
            icon.sprite = p == 0 ? icon1 : icon2;
            icon.rectTransform.anchoredPosition = _iconBase + new Vector2(p == 0 ? -700f : 700f, 0f);
        }
        outcome.transform.DOKill();
        outcome.transform.localScale = Vector3.one;
        SetText(outcome, "");

        DOTween.Sequence().SetUpdate(true).SetLink(gameObject, LinkBehaviour.KillOnDisable)
            // 콜 음성(SFX_CallRPS 1.72초)에 자막 타이밍을 맞춤: 가위 0.00 / 바위 0.70 / 보 1.36
            .AppendCallback(() =>
            {
                SoundManager.Instance.PlaySFX(SFXType.CallBeat);
                Call(outcome, "가위~");
            })
            .AppendInterval(0.70f)
            .AppendCallback(() => Call(outcome, "가위~ 바위~"))
            .AppendInterval(0.66f)
            .AppendCallback(() => Call(outcome, "가위~ 바위~ 보!"))
            .AppendInterval(0.15f)
            .Append(sets[0].icon.rectTransform.DOAnchorPos(_iconBase, 0.45f).SetEase(Ease.OutBack))
            .Join(sets[1].icon.rectTransform.DOAnchorPos(_iconBase, 0.45f).SetEase(Ease.OutBack))
            .AppendCallback(() =>
            {
                UIJuice.HitStop(GameFlowController.Instance);
                transform.DOShakePosition(0.3f, 14f, 25).SetUpdate(true)
                    .SetLink(gameObject, LinkBehaviour.KillOnDisable);

                flash.DOKill();
                var fc = flash.color; fc.a = 0.55f; flash.color = fc;
                flash.DOFade(0f, 0.3f).SetUpdate(true).SetLink(gameObject, LinkBehaviour.KillOnDisable);

                // 승자 이름은 무지개, 패자는 회색
                SetText(sets[0].name, winnerCard == 0 ? $"<rainb>{name1}</rainb>" : name1);
                SetText(sets[1].name, winnerCard == 1 ? $"<rainb>{name2}</rainb>" : name2);
                if (winnerCard >= 0) sets[1 - winnerCard].name.color = LoserGray;

                _lastText[outcome] = banner;
                outcome.text = banner;
                outcome.transform.localScale = Vector3.one * 2.4f;

                _impacted = true;
                ApplyGuideText();
                RefreshScore(s1, s2, true);
                PlayKindEffect(sets, kind, winnerCard);
            })
            .Append(outcome.transform.DOScale(1f, 0.22f).SetEase(Ease.OutQuad));
    }

    void PlayKindEffect((Image panel, Image icon, TextMeshProUGUI name, TextMeshProUGUI status)[] sets,
        Kind kind, int winnerCard)
    {
        if (kind == Kind.Draw)
        {
            // 무승부 — 두 아이콘이 부딪히고 튕겨나감
            sets[0].icon.rectTransform.DOPunchAnchorPos(new Vector2(-90f, 0f), 0.45f, 5).SetUpdate(true)
                .SetLink(gameObject, LinkBehaviour.KillOnDisable);
            sets[1].icon.rectTransform.DOPunchAnchorPos(new Vector2(90f, 0f), 0.45f, 5).SetUpdate(true)
                .SetLink(gameObject, LinkBehaviour.KillOnDisable);
            return;
        }
        if (winnerCard < 0) return;

        var w = sets[winnerCard];
        var l = sets[1 - winnerCard];

        // 승자: 아이콘 펀치 + 파티클, 패자: 패널 어둡게 + 아이콘 회전 퇴장
        w.icon.rectTransform.DOPunchScale(Vector3.one * 0.35f, 0.45f, 6).SetUpdate(true)
            .SetLink(gameObject, LinkBehaviour.KillOnDisable);
        UIJuice.Burst((RectTransform)transform, w.panel.rectTransform.anchoredPosition + _iconBase);

        l.panel.DOColor(PanelDim, 0.35f).SetUpdate(true).SetLink(gameObject, LinkBehaviour.KillOnDisable);
        l.icon.DOColor(new Color(0.45f, 0.45f, 0.45f), 0.3f).SetUpdate(true)
            .SetLink(gameObject, LinkBehaviour.KillOnDisable);

        if (kind == Kind.Hand)
        {
            // 상성 판정 — 승자 아이콘 돌진, 패자 아이콘 회전하며 밀려남
            float dir = winnerCard == 0 ? 1f : -1f;
            w.icon.rectTransform.DOPunchAnchorPos(new Vector2(dir * 120f, 0f), 0.5f, 4).SetUpdate(true)
                .SetLink(gameObject, LinkBehaviour.KillOnDisable);
            l.icon.rectTransform.DOAnchorPos(_iconBase + new Vector2(dir * 160f, -80f), 0.5f).SetUpdate(true)
                .SetLink(gameObject, LinkBehaviour.KillOnDisable);
            l.icon.rectTransform.DORotate(new Vector3(0, 0, dir * -400f), 0.5f, RotateMode.FastBeyond360)
                .SetUpdate(true).SetLink(gameObject, LinkBehaviour.KillOnDisable);
        }
        else // Cost — 승자 이름(코스트 포함) 강조. 색은 <rainb>가 담당하므로 스케일만 튕긴다
        {
            var nameTr = w.name.transform;
            nameTr.DOKill(true);
            nameTr.DOPunchScale(Vector3.one * 0.5f, 0.5f, 5).SetUpdate(true)
                .SetLink(gameObject, LinkBehaviour.KillOnDisable);
        }
    }

    /// <summary>자막 갱신 + 튕김. 사운드는 콜 시작에 통짜로 한 번만 재생된다.</summary>
    static void Call(TextMeshProUGUI t, string text)
    {
        t.text = text;
        t.transform.DOKill();
        t.transform.localScale = Vector3.one * 1.6f;
        t.transform.DOScale(1f, 0.2f).SetUpdate(true)
            .SetLink(t.gameObject, LinkBehaviour.KillOnDisable);
    }

    // ── 진행 대기 ───────────────────────────────────────

    public void SetReady(bool p1, bool p2)
    {
        _ready1 = p1;
        _ready2 = p2;
        if (_impacted) ApplyGuideText();
    }

    void ApplyGuideText()
    {
        var g = Get<TextMeshProUGUI>((int)Texts.GuideText);
        string s = !_ready1 && !_ready2
            ? "1P 2P 둘 다 확인 버튼을 눌러 다음 라운드를 이어가자~"
            : $"P1 {(_ready1 ? "준비완료!" : "확인 키…")}   ·   P2 {(_ready2 ? "준비완료!" : "확인 키…")}";
        _lastText[g] = s;
        g.text = s;
    }
}
