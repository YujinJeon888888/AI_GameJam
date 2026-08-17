using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>드래프트 화면 (피그마 시안). 1P·2P 커서 동시 표시, 픽은 턴제(스네이크).</summary>
public class UIDraft : UIHUD
{
    public enum Texts
    {
        TitleText, TurnText, TimerLabel, TimerText,
        P1Label, P2Label,
        P1Slot0, P1Slot1, P1Slot2, P1Slot3, P1Slot4,
        P2Slot0, P2Slot1, P2Slot2, P2Slot3, P2Slot4,
        Cell0, Cell1, Cell2, Cell3, Cell4, Cell5, Cell6, Cell7, Cell8,
        CellStar0, CellStar1, CellStar2, CellStar3, CellStar4, CellStar5, CellStar6, CellStar7, CellStar8,
        P1SlotStar0, P1SlotStar1, P1SlotStar2, P1SlotStar3, P1SlotStar4,
        P2SlotStar0, P2SlotStar1, P2SlotStar2, P2SlotStar3, P2SlotStar4,
        P1Info, P2Info, P1Budget, P2Budget,
    }

    public enum Imgs
    {
        CellBg0, CellBg1, CellBg2, CellBg3, CellBg4, CellBg5, CellBg6, CellBg7, CellBg8,
        CellIcon0, CellIcon1, CellIcon2, CellIcon3, CellIcon4, CellIcon5, CellIcon6, CellIcon7, CellIcon8,
        P1SlotIcon0, P1SlotIcon1, P1SlotIcon2, P1SlotIcon3, P1SlotIcon4,
        P2SlotIcon0, P2SlotIcon1, P2SlotIcon2, P2SlotIcon3, P2SlotIcon4,
        TimerBar,
        P1Cursor, P2Cursor, P1Silhouette, P2Silhouette,
        ShuffleCard0, ShuffleCard1, ShuffleCard2, ShuffleCard3, ShuffleCard4,
        ShuffleCard5, ShuffleCard6, ShuffleCard7, ShuffleCard8,
        DangerVignette,
    }

    static readonly Color ColNormal = new Color(0.28f, 0.26f, 0.44f);  // 커서 위 — 가장 밝음
    static readonly Color ColDimmed = new Color(0.17f, 0.16f, 0.27f);  // 그외 — 살짝 어둡게
    static readonly Color ColBlocked = new Color(0.11f, 0.11f, 0.13f); // 예산 초과
    static readonly Color ColActive = new Color(1f, 0.85f, 0.2f);
    static readonly Color ColInactive = new Color(0.6f, 0.6f, 0.65f);

    readonly Dictionary<TextMeshProUGUI, string> _lastText = new();
    readonly int[] _lastCursor = { -1, -1 };
    int _lastSec = -1;

    Sprite _silhouetteFallback;
    readonly Color[] _cursorBase = new Color[2];

    public override void Init()
    {
        Bind<TextMeshProUGUI>(typeof(Texts));
        Bind<Image>(typeof(Imgs));
        // 일러 없는 캐릭터용 폴백 (베이커가 넣어둔 실루엣)
        _silhouetteFallback = Get<Image>((int)Imgs.P1Silhouette).sprite;
        _cursorBase[0] = Get<Image>((int)Imgs.P1Cursor).color;
        _cursorBase[1] = Get<Image>((int)Imgs.P2Cursor).color;
    }

    void SetText(TextMeshProUGUI t, string s)
    {
        if (_lastText.TryGetValue(t, out var prev) && prev == s) return;
        _lastText[t] = s;
        t.text = s;
    }

    public void Refresh(DraftState ds, CharacterDatabaseSO db, int cur1, int cur2)
    {
        int cur = ds.IsComplete ? -1 : ds.CurrentPlayer;
        SetText(Get<TextMeshProUGUI>((int)Texts.TurnText),
            cur < 0 ? "<rainb>드래프트 완료!</rainb>"
                    : $"<rainb><wave>P{cur + 1} 선택 차례  ({ds.PickIndex + 1}/10)</wave></rainb>");

        var b1 = Get<TextMeshProUGUI>((int)Texts.P1Budget);
        var b2 = Get<TextMeshProUGUI>((int)Texts.P2Budget);
        SetText(b1, $"남은 코스트: {ds.Budgets[0]}");
        SetText(b2, $"남은 코스트: {ds.Budgets[1]}");
        b1.color = cur == 0 ? ColActive : ColInactive;
        b2.color = cur == 1 ? ColActive : ColInactive;

        // 로스터 슬롯 — 미확정 "?", 확정 시 일러 썸네일 + 이름
        for (int p = 0; p < 2; p++)
        {
            int baseIdx = p == 0 ? (int)Texts.P1Slot0 : (int)Texts.P2Slot0;
            int iconIdx = p == 0 ? (int)Imgs.P1SlotIcon0 : (int)Imgs.P2SlotIcon0;
            int starIdx = p == 0 ? (int)Texts.P1SlotStar0 : (int)Texts.P2SlotStar0;
            for (int k = 0; k < 5; k++)
            {
                bool filled = k < ds.Rosters[p].Count;
                var c = filled ? db.characters[ds.Rosters[p][k]] : null;
                SetText(Get<TextMeshProUGUI>(baseIdx + k), filled ? c.displayName : "?");
                SetIcon(Get<Image>(iconIdx + k), filled ? c.head : null);
                SetText(Get<TextMeshProUGUI>(starIdx + k), filled ? Judge.CostStars(c.cost) : "");
            }
        }

        // 셀 — 커서 둔 캐릭터는 밝기 원본, 그외 살짝 어둡게. 예산 초과는 가장 어둡게
        for (int i = 0; i < 9; i++)
        {
            var c = db.characters[i];
            SetText(Get<TextMeshProUGUI>((int)Texts.Cell0 + i), c.displayName);
            SetText(Get<TextMeshProUGUI>((int)Texts.CellStar0 + i), Judge.CostStars(c.cost));
            bool blocked = cur >= 0 && !ds.CanPick(c.cost);
            bool hovered = i == cur1 || i == cur2;
            Get<Image>((int)Imgs.CellBg0 + i).color =
                blocked ? ColBlocked : hovered ? ColNormal : ColDimmed;

            // 일러 밝기: 커서 위 원본, 그외 어둡게 (피그마 노트)
            var icon = Get<Image>((int)Imgs.CellIcon0 + i);
            SetIcon(icon, c.head);
            icon.color = blocked ? new Color(0.35f, 0.35f, 0.4f)
                : hovered ? Color.white : new Color(0.62f, 0.62f, 0.68f);
        }

        // 커서 프레임 이동 + 이동 시 펀치. 자기 차례가 아닌 쪽은 탁하게
        MoveCursor(0, cur1, cur == 0);
        MoveCursor(1, cur2, cur == 1);

        // 좌우 대형 패널 — 각 커서가 가리키는 캐릭터 일러(있으면) 또는 실루엣
        ShowPanel(0, db.characters[cur1]);
        ShowPanel(1, db.characters[cur2]);
    }

    static readonly Color SilTintP1 = new Color(0.85f, 0.35f, 0.60f, 0.75f);
    static readonly Color SilTintP2 = new Color(0.30f, 0.55f, 0.90f, 0.75f);

    // 일러(1024×1536, 상하 여백 3%)는 세로 기준으로 꽉 — 잘리지 않게. 폴백 실루엣은 작게.
    static readonly Vector2 IllustSize = new Vector2(427, 640);
    static readonly Vector2 IllustPos = Vector2.zero;
    static readonly Vector2 SilSize = new Vector2(360, 540);

    void ShowPanel(int player, CharacterSO c)
    {
        var img = Get<Image>(player == 0 ? (int)Imgs.P1Silhouette : (int)Imgs.P2Silhouette);
        var rt = img.rectTransform;
        if (c.sprite != null)
        {
            img.sprite = c.sprite;
            img.color = Color.white;                     // 일러는 원본 밝기
            rt.sizeDelta = IllustSize;
            rt.anchoredPosition = IllustPos;             // 얼굴이 위로 오게
        }
        else
        {
            img.sprite = _silhouetteFallback;            // 일러 없으면 실루엣 폴백
            img.color = player == 0 ? SilTintP1 : SilTintP2;
            rt.sizeDelta = SilSize;
            rt.anchoredPosition = Vector2.zero;
        }
        SetText(Get<TextMeshProUGUI>(player == 0 ? (int)Texts.P1Info : (int)Texts.P2Info),
            $"{c.displayName}  ·  {Judge.HandToKorean(c.hand)} {c.cost}코스트");
    }

    /// <summary>스프라이트 있으면 표시, 없으면 이미지 자체를 숨김.</summary>
    static void SetIcon(Image img, Sprite sprite)
    {
        if (sprite == null)
        {
            if (img.enabled) img.enabled = false;
            return;
        }
        if (!img.enabled) img.enabled = true;
        if (img.sprite != sprite) img.sprite = sprite;
    }

    void MoveCursor(int player, int cell, bool active)
    {
        var frame = Get<Image>(player == 0 ? (int)Imgs.P1Cursor : (int)Imgs.P2Cursor);
        frame.rectTransform.anchoredPosition = CellPos(cell);

        var b = player == 0 ? _cursorBase[0] : _cursorBase[1];
        frame.color = active ? b : new Color(b.r * 0.4f, b.g * 0.4f, b.b * 0.4f, 0.5f);

        if (_lastCursor[player] != cell)
        {
            _lastCursor[player] = cell;
            frame.transform.DOKill(true);
            frame.transform.DOPunchScale(Vector3.one * 0.1f, 0.15f, 6)
                .SetLink(gameObject, LinkBehaviour.KillOnDisable);
        }
    }

    Vector2 CellPos(int i) => Get<Image>((int)Imgs.CellBg0 + i).rectTransform.anchoredPosition;

    public void SetTimer(float remain, float max)
    {
        float ratio = Mathf.Clamp01(remain / max);
        var bar = Get<Image>((int)Imgs.TimerBar);
        bar.rectTransform.localScale = new Vector3(ratio, 1f, 1f);
        bar.color = Color.Lerp(new Color(0.95f, 0.3f, 0.3f), new Color(0.35f, 0.9f, 0.45f), ratio);

        var t = Get<TextMeshProUGUI>((int)Texts.TimerText);
        int sec = Mathf.CeilToInt(remain);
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

    /// <summary>예산 부족 픽 시도 — 셀 흔들림 + 빨강 플래시.</summary>
    public void DenyCell(int cellIdx)
    {
        var img = Get<Image>((int)Imgs.CellBg0 + cellIdx);
        img.DOKill();
        img.color = new Color(0.8f, 0.2f, 0.2f);
        img.DOColor(ColBlocked, 0.35f).SetLink(gameObject, LinkBehaviour.KillOnDisable);
        img.transform.DOKill(true);
        img.transform.DOShakePosition(0.25f, 12f, 25).SetLink(gameObject, LinkBehaviour.KillOnDisable);
    }

    /// <summary>픽 확정 — 셀 화이트 플래시 + 로스터 슬롯 pop-in. Refresh 이후 호출.</summary>
    public void OnPicked(int player, int slotIdx, int cellIdx)
    {
        var img = Get<Image>((int)Imgs.CellBg0 + cellIdx);
        var baseColor = img.color;
        img.DOKill();
        img.color = Color.white;
        img.DOColor(baseColor, 0.3f).SetLink(gameObject, LinkBehaviour.KillOnDisable);

        int baseIdx = player == 0 ? (int)Texts.P1Slot0 : (int)Texts.P2Slot0;
        UIJuice.PopIn(Get<TextMeshProUGUI>(baseIdx + slotIdx).transform);
    }

    /// <summary>5픽 완료 — 양쪽 로스터 순차 팝 정렬 연출.</summary>
    public void CelebrateRosters()
    {
        for (int p = 0; p < 2; p++)
        {
            int baseIdx = p == 0 ? (int)Texts.P1Slot0 : (int)Texts.P2Slot0;
            for (int k = 0; k < 5; k++)
            {
                var tr = Get<TextMeshProUGUI>(baseIdx + k).transform;
                tr.DOKill();
                tr.localScale = Vector3.zero;
                tr.DOScale(1f, 0.3f).SetDelay(k * 0.09f).SetEase(Ease.OutBack)
                    .SetLink(gameObject, LinkBehaviour.KillOnDisable);
            }
        }
    }

    /// <summary>진입 시 카드 셔플 트랜지션 — 카드백이 중앙에서 그리드로 날아간 뒤 사라짐.</summary>
    public void PlayShuffleIn()
    {
        for (int i = 0; i < 9; i++)
        {
            var card = Get<Image>((int)Imgs.ShuffleCard0 + i);
            var r = card.rectTransform;
            card.gameObject.SetActive(true);
            var c = card.color; c.a = 1f; card.color = c;
            r.DOKill();
            r.anchoredPosition = new Vector2(0, -218);
            r.localRotation = Quaternion.Euler(0, 0, Random.Range(-40f, 40f));
            var cardRef = card;
            DOTween.Sequence().SetLink(gameObject, LinkBehaviour.KillOnDisable)
                .AppendInterval(i * 0.05f)
                .Append(r.DOAnchorPos(CellPos(i), 0.3f).SetEase(Ease.OutCubic))
                .Join(r.DORotate(Vector3.zero, 0.3f))
                .Append(cardRef.DOFade(0f, 0.2f))
                .AppendCallback(() => cardRef.gameObject.SetActive(false));
        }
    }
}
