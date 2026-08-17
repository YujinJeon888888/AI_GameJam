using System;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

/// <summary>
/// 게임 UI 화면 4개(UITitle/UIDraft/UIRound/UIResult)를 피그마 시안 좌표로 굽는다.
/// → Assets/Resources/UI/HUD/ (UIManager 로드 경로). 자식 이름 = 각 뷰의 Bind enum과 일치.
/// 피그마(1920×1080, 좌상단 원점) → 유니티 center anchored: ux = cx-960, uy = 540-cy.
/// </summary>
public static class GameUIBaker
{
    const string OutDir = "Assets/Resources/UI/HUD";
    const string FontPath = "Assets/UI/Fonts/Galmuri11.ttf";
    const string TmpFontPath = "Assets/UI/Fonts/Galmuri11SDF.asset";
    const string Font9Path = "Assets/UI/Fonts/Galmuri9.ttf";
    const string TmpFont9Path = "Assets/UI/Fonts/Galmuri9SDF.asset";

    static TMP_FontAsset _font;   // 기본 (갈무리11)
    static TMP_FontAsset _font9;  // 수치 표시용 (갈무리9)
    static Sprite _cardBack, _cursorFrame, _silhouette, _slash, _vignette;
    static readonly Color BgColor = new Color(0.08f, 0.07f, 0.13f, 1f);
    static readonly Color PanelColor = new Color(0.13f, 0.12f, 0.22f, 1f);
    static readonly Color SlotColor = new Color(0.22f, 0.20f, 0.34f, 1f);
    static readonly Color ScoreGreen = new Color(0.55f, 1f, 0.42f, 1f);

    // 라운드 화면 로스터 슬롯 (패널 중심 ±568에 맞춘 5칸)
    static readonly float[] P1SlotX = { -817, -692, -567, -442, -317 };
    static readonly float[] P2SlotX = { 317, 442, 567, 692, 817 };
    const float SlotY = 374f;
    const float RoundSlotW = 118f, RoundSlotH = 140f;

    // 드래프트 배경 아트(1672×941) 실측 → 1920×1080 환산 좌표
    // 배경 아트의 투명 컷아웃을 스캔해 얻은 좌표 (2730×1536 → 1920×1080)
    const float ArtSlotY = 368f;
    static readonly float[] ArtP1SlotX2 = { -908, -783, -658, -533, -408 };
    static readonly float[] ArtP2SlotX2 = { 406, 531, 656, 781, 906 };
    const float ArtSlotW = 118f, ArtSlotH = 140f;
    static readonly float[] ArtCellX = { -185, 0, 184 };
    static readonly float[] ArtCellY = { 97, -88, -271 };
    const float ArtCellW = 143f, ArtCellH = 147f;
    const float ArtPanelX = 641f;     // 좌우 패널 중심 (핑크/하늘)

    [MenuItem("Tools/Game/2. Bake UI Prefabs")]
    public static void Bake()
    {
        _font = GetOrCreateTmpFont(FontPath, TmpFontPath, "Galmuri11SDF");
        if (_font == null) return;
        _font9 = GetOrCreateTmpFont(Font9Path, TmpFont9Path, "Galmuri9SDF") ?? _font;
        EnsureDir();
        EnsureSprites();

        BakeTitle();
        BakeDraft();
        BakeRound();
        BakeResult();

        AssetDatabase.SaveAssets();
        Debug.Log($"[GameUIBaker] UITitle/UIDraft/UIRound/UIResult 베이크 완료 -> {OutDir}");
    }

    // ── 타이틀 ───────────────────────────────────────────

    static void BakeTitle()
    {
        var root = MakeRoot("UITitle", typeof(UITitle), LoadArt("bg_title"));

        // 로고 이미지 (있으면). 글자 로고는 아트에 포함되므로 TitleText는 숨김
        var logoSprite = LoadArt("logo");
        var logo = MakeImage(root, "LogoImage", new Vector2(0, -240), new Vector2(700, 466), Color.white);
        if (logoSprite != null) { logo.sprite = logoSprite; logo.preserveAspect = true; }
        else logo.enabled = false;
        logo.raycastTarget = false;

        MakeText(root, "TitleText", "", 1, new Vector2(0, 5000), Vector2.one);   // 로고 이미지로 대체
        MakeText(root, "GuideText", "", 34, new Vector2(0, -495), new Vector2(1000, 60));
        SavePrefab(root, "UITitle");
    }

    // ── 드래프트 ─────────────────────────────────────────

    static void BakeDraft()
    {
        var root = MakeRoot("UIDraft", typeof(UIDraft));

        // 좌우 플레이어 패널 (1P 자홍 / 2P 하늘)
        MakeImage(root, "P1PanelBg", new Vector2(-ArtPanelX, -72), new Vector2(580, 660), new Color(0.55f, 0.13f, 0.32f, 0.55f));
        MakeImage(root, "P2PanelBg", new Vector2(ArtPanelX, -72), new Vector2(580, 660), new Color(0.10f, 0.30f, 0.60f, 0.55f));

        MakeText(root, "TitleText", "SELECT CHARACTER", 52, new Vector2(0, 452), new Vector2(900, 90));
        MakeText(root, "TimerLabel", "TIME", 26, new Vector2(0, 344), new Vector2(300, 40));
        MakeText(root, "P1Label", "1P", 40, new Vector2(-908, 486), new Vector2(90, 60));
        MakeText(root, "P2Label", "2P", 40, new Vector2(906, 486), new Vector2(90, 60));

        With9(MakeText(root, "TimerText", "", 56, new Vector2(0, 284), new Vector2(300, 80)));
        MakeBar(root, "TimerBar", new Vector2(-110, 234), new Vector2(220, 10));
        WithTA(MakeText(root, "TurnText", "", 34, new Vector2(0, -385), new Vector2(900, 50)));

        // 상단 로스터 — 슬롯 틀 + 두상 + 이름 + 키 힌트
        string[] p1Keys = { "1", "2", "3", "4", "5" };
        string[] p2Keys = { "M", "N", "<", ">", "/" };
        for (int k = 0; k < 5; k++)
        {
            MakeArtSlot(root, "P1", k, ArtP1SlotX2[k]);
            MakeArtSlot(root, "P2", k, ArtP2SlotX2[k]);
            MakeText(root, $"P1Key{k}", p1Keys[k], 24, new Vector2(ArtP1SlotX2[k], ArtSlotY - 88), new Vector2(60, 34));
            MakeText(root, $"P2Key{k}", p2Keys[k], 24, new Vector2(ArtP2SlotX2[k], ArtSlotY - 88), new Vector2(60, 34));
        }

        // 하단 조작 안내
        var hintBar = MakeImage(root, "HintBar", new Vector2(0, -478), new Vector2(1500, 56), new Color(0f, 0f, 0f, 0.7f));
        hintBar.raycastTarget = false;
        MakeText(hintBar.transform, "HintText",
            "1P: WASD 이동 + Left Shift 선택        2P: 방향키 이동 + Enter 선택",
            26, Vector2.zero, new Vector2(1480, 50));

        // 3×3 그리드 — 아트의 투명 컷아웃 안에 캐릭터 일러 + 라벨
        for (int i = 0; i < 9; i++)
        {
            var pos = new Vector2(ArtCellX[i % 3], ArtCellY[i / 3]);
            var bg = MakeImage(root, $"CellBg{i}", pos, new Vector2(ArtCellW, ArtCellH), SlotColor);
            // 두상 크롭 이미지(200×200)를 셀 상단에, 하단은 이름·코스트 라벨 자리
            var icon = MakeImage(bg.transform, $"CellIcon{i}", new Vector2(0, 20), new Vector2(100, 100), Color.white);
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            MakeStars(bg.transform, $"CellStar{i}", new Vector2(0, 62), 20);
            MakeText(bg.transform, $"Cell{i}", "", 19, new Vector2(0, -52), new Vector2(ArtCellW - 6, 44));
        }

        // 좌우 커서 프레임 (그리드 위에 얹힘)
        var cursorSize = new Vector2(ArtCellW + 20f, ArtCellH + 20f); // 칸을 살짝 감싸는 크기
        var c1 = MakeImage(root, "P1Cursor", new Vector2(ArtCellX[0], ArtCellY[0]), cursorSize, new Color(1f, 0.3f, 0.6f));
        c1.sprite = _cursorFrame;
        c1.raycastTarget = false;
        MakeText(c1.transform, "P1CursorTag", "1P", 26, new Vector2(-78, 86), new Vector2(60, 35));
        var c2 = MakeImage(root, "P2Cursor", new Vector2(ArtCellX[2], ArtCellY[1]), cursorSize, new Color(0.2f, 0.85f, 1f));
        c2.sprite = _cursorFrame;
        c2.raycastTarget = false;
        MakeText(c2.transform, "P2CursorTag", "2P", 26, new Vector2(78, -86), new Vector2(60, 35));

        // 좌우 패널 — 커서가 가리키는 캐릭터 대형 일러 (패널 내부 uy 245 ~ -396)
        BakeSilhouette(root, "P1", new Vector2(-ArtPanelX, -72));
        BakeSilhouette(root, "P2", new Vector2(ArtPanelX, -72));
        With9(MakeText(root, "P1Budget", "", 28, new Vector2(-ArtPanelX, -362), new Vector2(400, 45)));
        With9(MakeText(root, "P2Budget", "", 28, new Vector2(ArtPanelX, -362), new Vector2(400, 45)));

        // 셔플 트랜지션 카드 (평소 비활성)
        for (int i = 0; i < 9; i++)
        {
            var card = MakeImage(root, $"ShuffleCard{i}", new Vector2(0, -78), new Vector2(130, 176), Color.white);
            card.sprite = _cardBack;
            card.raycastTarget = false;
            card.gameObject.SetActive(false);
        }

        // 타이머 임박 테두리 펄스
        MakeFullscreen(root, "DangerVignette", _vignette, new Color(1f, 0.25f, 0.25f, 0f));

        SavePrefab(root, "UIDraft");
    }

    /// <summary>좌우 패널: 일러 전신이 잘리지 않게 세로 기준으로 채운다(일러는 상하 여백이 3% 뿐).</summary>
    static void BakeSilhouette(Transform root, string prefix, Vector2 pos)
    {
        var tint = prefix == "P1"
            ? new Color(0.85f, 0.35f, 0.60f, 0.75f)
            : new Color(0.30f, 0.55f, 0.90f, 0.75f);
        var mask = MakeMaskRect(root, prefix + "PanelMask", pos, new Vector2(PanelMaskW, PanelMaskH));
        var img = MakeImage(mask, prefix + "Silhouette", Vector2.zero, new Vector2(360, 540), tint);
        img.sprite = _silhouette;
        img.preserveAspect = true;
        img.raycastTarget = false;
        if (prefix == "P2") img.rectTransform.localScale = new Vector3(-1f, 1f, 1f); // 2P는 마주보게 좌우반전

        // 정보 텍스트는 마스크 밖(root 직속) — 일러 위에 얹히므로 가독용 바를 먼저 깐다
        var bar = MakeImage(root, prefix + "InfoBar", new Vector2(pos.x, -300), new Vector2(430, 48), new Color(0f, 0f, 0f, 0.55f));
        bar.raycastTarget = false;
        MakeText(root, prefix + "Info", "", 26, new Vector2(pos.x, -300), new Vector2(420, 70));
    }

    // 패널 내부(uy 245~-396) 거의 전체를 쓰는 마스크
    const float PanelMaskW = 560f, PanelMaskH = 640f;

    // ── 라운드 (블라인드픽 + 판정 통합) ──────────────────

    static void BakeRound()
    {
        var root = MakeRoot("UIRound", typeof(UIRound));

        // 좌우 대형 패널 (피그마 51,63 681×968)
        var p1 = MakeImage(root, "P1Panel", new Vector2(-568, -6), new Vector2(681, 968), PanelColor);
        var p2 = MakeImage(root, "P2Panel", new Vector2(568, -6), new Vector2(681, 968), PanelColor);
        foreach (var (panel, prefix) in new[] { (p1, "P1"), (p2, "P2") })
        {
            // 상단 로스터(절대 uy 328~420)를 피해서 배치
            WithTA(MakeText(panel.transform, prefix + "Status", "", 40, new Vector2(0, 226), new Vector2(620, 60)));
            // 패널 아래 공백을 채우도록 크게, 아래쪽으로
            var icon = MakeImage(panel.transform, prefix + "Icon", new Vector2(0, -80), new Vector2(430, 560), Color.white);
            icon.preserveAspect = true;   // 전신 일러도 비율 유지
            icon.raycastTarget = false;
            if (prefix == "P2") icon.rectTransform.localScale = new Vector3(-1f, 1f, 1f); // 2P 좌우반전
            WithTA(MakeText(panel.transform, prefix + "Name", "", 32, new Vector2(0, -400), new Vector2(620, 55))); // 승자 <rainb>용
            MakeText(panel.transform, prefix + "Label", prefix, 40, new Vector2(0, -455), new Vector2(120, 55));
        }

        // 상단 로스터 + 키 힌트 (패널 위에 얹힘). 1P/2P 라벨은 각 패널 하단(캐릭터 이름 아래)에 있음
        string[] p1Keys = { "1", "2", "3", "4", "5" };
        string[] p2Keys = { "M", "N", "<", ">", "/" };
        for (int k = 0; k < 5; k++)
        {
            BakeRosterSlot(root, "P1", k, P1SlotX[k], true);
            BakeRosterSlot(root, "P2", k, P2SlotX[k], true);
            MakeText(root, $"P1Key{k}", p1Keys[k], 24, new Vector2(P1SlotX[k], 278), new Vector2(60, 35));
            MakeText(root, $"P2Key{k}", p2Keys[k], 24, new Vector2(P2SlotX[k], 278), new Vector2(60, 35));
        }

        // 중앙: 스코어 · 라운드 · 타이머
        With9(MakeText(root, "ScoreLeft", "0", 60, new Vector2(-159, 384), new Vector2(120, 90))).color = ScoreGreen;
        MakeText(root, "RoundText", "", 46, new Vector2(0, 372), new Vector2(320, 90));
        With9(MakeText(root, "ScoreRight", "0", 60, new Vector2(159, 384), new Vector2(120, 90))).color = ScoreGreen;
        MakeText(root, "TimerLabel", "TIME", 26, new Vector2(0, 180), new Vector2(300, 40));
        With9(MakeText(root, "TimerText", "", 52, new Vector2(0, 116), new Vector2(300, 75)));
        MakeBar(root, "TimerBar", new Vector2(-130, 58), new Vector2(260, 12));

        // 중앙 하단: 판정 배너 + 진행 안내
        WithTA(MakeText(root, "OutcomeText", "", 76, new Vector2(0, -90), new Vector2(800, 120)));
        MakeText(root, "GuideText", "", 26, new Vector2(0, -195), new Vector2(800, 80));

        // 하단 힌트 바 (피그마 504,976 892×60)
        var hintBar = MakeImage(root, "HintBar", new Vector2(0, -466), new Vector2(892, 60), new Color(0f, 0f, 0f, 0.75f));
        hintBar.raycastTarget = false;
        MakeText(hintBar.transform, "CenterHint", "", 24, Vector2.zero, new Vector2(880, 55));

        // 타이머 임박 테두리 펄스 + 임팩트 플래시 (둘 다 평소 투명)
        MakeFullscreen(root, "DangerVignette", _vignette, new Color(1f, 0.25f, 0.25f, 0f));
        MakeFullscreen(root, "FlashOverlay", null, new Color(1f, 1f, 1f, 0f));

        SavePrefab(root, "UIRound");
    }

    /// <summary>화면 전체 오버레이 Image (평소 투명) — 플래시/비네트용.</summary>
    static Image MakeFullscreen(Transform root, string name, Sprite sprite, Color color)
    {
        var img = MakeImage(root, name, Vector2.zero, Vector2.zero, color);
        var r = img.GetComponent<RectTransform>();
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = Vector2.zero;
        r.offsetMax = Vector2.zero;
        if (sprite != null) img.sprite = sprite;
        img.raycastTarget = false;
        return img;
    }

    /// <summary>로스터 슬롯: 배경 + 두상 + 텍스트 (+라운드 화면은 빗금 마크).</summary>
    static void BakeRosterSlot(Transform root, string prefix, int k, float x, bool withMark)
    {
        var bg = MakeImage(root, $"{prefix}SlotBg{k}", new Vector2(x, SlotY), new Vector2(RoundSlotW, RoundSlotH), SlotColor);
        // 두상은 아래로, 별은 그 위 빈 공간에 (두상과 겹치면 잘 안 보임)
        var icon = MakeImage(bg.transform, $"{prefix}SlotIcon{k}", new Vector2(0, 2), new Vector2(RoundSlotW - 26, RoundSlotW - 26), Color.white);
        icon.preserveAspect = true;
        icon.raycastTarget = false;
        MakeStars(bg.transform, $"{prefix}SlotStar{k}", new Vector2(0, 56), 18);
        MakeText(bg.transform, $"{prefix}Slot{k}", "?", 18, new Vector2(0, -52), new Vector2(RoundSlotW + 10, 32));
        if (withMark)
        {
            var mark = MakeImage(bg.transform, $"{prefix}Mark{k}", Vector2.zero, new Vector2(RoundSlotW, RoundSlotH), new Color(0.85f, 0.2f, 0.2f, 0f));
            mark.sprite = _slash;
            mark.raycastTarget = false;
        }
    }

    // ── 결과 ─────────────────────────────────────────────

    static void BakeResult()
    {
        var root = MakeRoot("UIResult", typeof(UIResult));

        // 배경 전체를 "nP WINS!"로 도배 (제일 먼저 = 가장 뒤에 그려짐)
        var spam = MakeText(root, "BgSpam", "", 44, Vector2.zero, new Vector2(2100, 1400));
        spam.color = new Color(1f, 1f, 1f, 0.10f);
        spam.alignment = TextAlignmentOptions.TopLeft;
        spam.textWrappingMode = TextWrappingModes.Normal;
        spam.overflowMode = TextOverflowModes.Truncate;
        spam.raycastTarget = false;

        // 세로 중앙축 정렬: 승자 일러(위) → WIN!! → 스코어 → 안내
        var sil = MakeImage(root, "Silhouette", new Vector2(0, 150), new Vector2(225, 620), new Color(0.55f, 0.55f, 0.62f));
        sil.sprite = _silhouette;
        sil.preserveAspect = true;
        var wIcon = MakeImage(root, "WinnerIcon", new Vector2(0, 150), new Vector2(400, 600), Color.white);
        wIcon.preserveAspect = true;   // 전신 일러 비율 유지 (찌그러짐 방지)
        wIcon.raycastTarget = false;
        WithTA(MakeText(root, "WinnerText", "", 110, new Vector2(0, -250), new Vector2(1200, 200)));
        MakeText(root, "ScoreText", "", 40, new Vector2(0, -382), new Vector2(700, 70));
        MakeText(root, "GuideText", "", 26, new Vector2(0, -458), new Vector2(700, 45));
        SavePrefab(root, "UIResult");
    }

    // ── 임시 스프라이트 절차 생성 (아트 오면 같은 이름 PNG 교체) ──

    static void EnsureSprites()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Resources/Game"))
            AssetDatabase.CreateFolder("Assets/Resources", "Game");
        _cardBack = GenSprite("card_back", 112, 152, DrawCardBack);
        _cursorFrame = GenSprite("cursor_frame", 64, 64, DrawCursorFrame);
        _silhouette = GenSprite("silhouette", 96, 192, DrawSilhouette);
        _slash = GenSprite("slash", 96, 72, DrawSlash);
        _vignette = GenSprite("vignette", 128, 72, DrawVignette);
        GenSprite("hand_scissors", 96, 96, DrawScissors);
        GenSprite("hand_rock", 96, 96, DrawRock);
        GenSprite("hand_paper", 96, 96, DrawPaper);
    }

    static Sprite GenSprite(string name, int w, int h, Action<Texture2D> draw)
    {
        string path = $"Assets/Resources/Game/{name}.png";
        if (!File.Exists(path))
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var clear = new Color(0, 0, 0, 0);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    tex.SetPixel(x, y, clear);
            draw(tex);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            AssetDatabase.ImportAsset(path);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.filterMode = FilterMode.Point;
            imp.SaveAndReimport();
        }
        SpriteImportUtil.EnsureUISprite(path); // FullRect 보정 (Tight면 UI에서 확대됨)
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    static void DrawCardBack(Texture2D tex)
    {
        var border = new Color(0.42f, 0.35f, 0.80f);
        var fill = new Color(0.16f, 0.14f, 0.31f);
        var diamond = new Color(0.61f, 0.55f, 0.94f);
        for (int y = 0; y < 152; y++)
            for (int x = 0; x < 112; x++)
                tex.SetPixel(x, y, x < 6 || x >= 106 || y < 6 || y >= 146 ? border : fill);
        for (int y = 0; y < 152; y++)
            for (int x = 0; x < 112; x++)
                if (Mathf.Abs(x - 56) + Mathf.Abs(y - 76) < 26)
                    tex.SetPixel(x, y, diamond);
    }

    static void DrawCursorFrame(Texture2D tex)
    {
        // 테두리만 (흰색 — Image 틴트로 색 지정)
        for (int y = 0; y < 64; y++)
            for (int x = 0; x < 64; x++)
                if (x < 6 || x >= 58 || y < 6 || y >= 58)
                    tex.SetPixel(x, y, Color.white);
    }

    static void DrawSilhouette(Texture2D tex)
    {
        // 두상 원 + 몸통 타원 (흰색 — 틴트로 회색)
        for (int y = 0; y < 192; y++)
            for (int x = 0; x < 96; x++)
            {
                float dxh = (x - 48) / 27f, dyh = (y - 152) / 27f;
                float dxb = (x - 48) / 33f, dyb = (y - 66) / 60f;
                if (dxh * dxh + dyh * dyh < 1f || dxb * dxb + dyb * dyb < 1f)
                    tex.SetPixel(x, y, Color.white);
            }
    }

    static void DrawSlash(Texture2D tex)
    {
        // 좌하→우상 대각 빗금 (흰색 — 틴트로 색)
        for (int y = 0; y < 72; y++)
            for (int x = 0; x < 96; x++)
                if (Mathf.Abs(x * 72f / 96f - y) < 6f)
                    tex.SetPixel(x, y, Color.white);
    }

    /// <summary>가장자리로 갈수록 진해지는 테두리 그라디언트 (타이머 임박 펄스용).</summary>
    static void DrawVignette(Texture2D tex)
    {
        for (int y = 0; y < 72; y++)
            for (int x = 0; x < 128; x++)
            {
                float ex = Mathf.Min(x, 127 - x) / 22f;   // 가장자리부터 22px 구간
                float ey = Mathf.Min(y, 71 - y) / 14f;
                float a = 1f - Mathf.Clamp01(Mathf.Min(ex, ey));
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
            }
    }

    static void DrawScissors(Texture2D tex)
    {
        var c = new Color(0.88f, 0.90f, 0.95f);
        for (int y = 8; y < 88; y++)
            for (int x = 8; x < 88; x++)
                if (Mathf.Abs(x - y) < 9 || Mathf.Abs(x + y - 95) < 9)
                    tex.SetPixel(x, y, c);
    }

    static void DrawRock(Texture2D tex)
    {
        var fill = new Color(0.54f, 0.58f, 0.69f);
        var edge = new Color(0.36f, 0.39f, 0.50f);
        for (int y = 0; y < 96; y++)
            for (int x = 0; x < 96; x++)
            {
                int dx = x - 48, dy = y - 48;
                int r2 = dx * dx + dy * dy;
                if (r2 < 34 * 34) tex.SetPixel(x, y, fill);
                else if (r2 < 38 * 38) tex.SetPixel(x, y, edge);
            }
    }

    static void DrawPaper(Texture2D tex)
    {
        var fill = new Color(0.94f, 0.90f, 0.78f);
        var edge = new Color(0.72f, 0.66f, 0.50f);
        for (int y = 10; y < 86; y++)
            for (int x = 16; x < 80; x++)
                tex.SetPixel(x, y, x < 20 || x >= 76 || y < 14 || y >= 82 ? edge : fill);
    }

    // ── 공통 헬퍼 ────────────────────────────────────────

    static Transform MakeRoot(string name, Type viewType, Sprite bg = null)
    {
        var go = new GameObject(name, typeof(Image), viewType);
        var rect = go.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        go.GetComponent<Image>().color = BgColor;   // 배경 아트가 못 덮는 영역용 단색

        if (bg != null)
        {
            // 화면비가 달라도 비율 유지한 채 화면을 꽉 덮는다(넘치는 부분만 잘림)
            var bgGo = new GameObject("BgImage", typeof(Image), typeof(AspectRatioFitter));
            bgGo.transform.SetParent(go.transform, false);   // 첫 자식 = 가장 뒤에 그려짐
            var br = (RectTransform)bgGo.transform;
            br.anchorMin = br.anchorMax = new Vector2(0.5f, 0.5f);
            br.anchoredPosition = Vector2.zero;
            var bimg = bgGo.GetComponent<Image>();
            bimg.sprite = bg;
            bimg.color = Color.white;
            bimg.raycastTarget = false;
            var fit = bgGo.GetComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = 16f / 9f;
        }
        return go.transform;
    }

    /// <summary>팀 배경 아트 로드 — 없으면 null(단색 배경으로 폴백).</summary>
    static Sprite LoadArt(string name)
    {
        string path = $"Assets/Resources/Game/{name}.png";
        if (!SpriteImportUtil.EnsureUISprite(path, 4096))
        {
            Debug.LogWarning($"[GameUIBaker] 배경 아트 없음: {path} — 단색 배경 사용");
            return null;
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    /// <summary>로스터 슬롯: 틀 + 두상 크롭 이미지 + 이름 텍스트.</summary>
    static void MakeArtSlot(Transform root, string prefix, int k, float x)
    {
        MakeImage(root, $"{prefix}SlotBg{k}", new Vector2(x, ArtSlotY), new Vector2(ArtSlotW, ArtSlotH), SlotColor);
        // 두상은 아래로, 별은 그 위 빈 공간에 (두상과 겹치면 잘 안 보임)
        var icon = MakeImage(root, $"{prefix}SlotIcon{k}", new Vector2(x, ArtSlotY + 2), new Vector2(ArtSlotW - 26, ArtSlotW - 26), Color.white);
        icon.preserveAspect = true;
        icon.raycastTarget = false;
        MakeStars(root, $"{prefix}SlotStar{k}", new Vector2(x, ArtSlotY + 56), 18);
        MakeText(root, $"{prefix}Slot{k}", "?", 18, new Vector2(x, ArtSlotY - 52), new Vector2(ArtSlotW + 10, 32));
    }

    /// <summary>사각 마스크 컨테이너 (RectMask2D — 자식이 영역 밖으로 안 넘침).</summary>
    static Transform MakeMaskRect(Transform parent, string name, Vector2 pos, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(RectMask2D));
        go.transform.SetParent(parent, false);
        var r = (RectTransform)go.transform;
        r.anchoredPosition = pos;
        r.sizeDelta = size;
        return go.transform;
    }

    static TMP_FontAsset GetOrCreateTmpFont(string ttfPath, string assetPath, string assetName)
    {
        var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
        if (existing != null) return existing;

        var ttf = AssetDatabase.LoadAssetAtPath<Font>(ttfPath);
        if (ttf == null)
        {
            Debug.LogError($"[GameUIBaker] 폰트 없음: {ttfPath}");
            return null;
        }
        var tmp = TMP_FontAsset.CreateFontAsset(ttf, 64, 9, GlyphRenderMode.SDFAA, 1024, 1024,
            AtlasPopulationMode.Dynamic);
        tmp.name = assetName;
        AssetDatabase.CreateAsset(tmp, assetPath);
        tmp.material.name = $"{assetName} Material";
        tmp.atlasTextures[0].name = $"{assetName} Atlas";
        AssetDatabase.AddObjectToAsset(tmp.material, tmp);
        AssetDatabase.AddObjectToAsset(tmp.atlasTextures[0], tmp);
        AssetDatabase.SaveAssets();
        Debug.Log($"[GameUIBaker] TMP 폰트 생성 -> {assetPath}");
        return tmp;
    }

    /// <summary>코스트 별 라벨 — 썸네일 위에 얹히는 노란 ★ (뷰가 코스트만큼 채운다).</summary>
    static TextMeshProUGUI MakeStars(Transform parent, string name, Vector2 pos, int size)
    {
        var t = MakeText(parent, name, "", size, pos, new Vector2(120, size + 10));
        t.color = new Color(1f, 0.84f, 0.15f);
        return t;
    }

    /// <summary>수치 표시용 갈무리9 적용.</summary>
    static TextMeshProUGUI With9(TextMeshProUGUI t)
    {
        t.font = _font9;
        return t;
    }

    static TextMeshProUGUI MakeText(Transform parent, string name, string content, int size, Vector2 pos, Vector2 sizeDelta)
    {
        var go = new GameObject(name, typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var rect = go.GetComponent<RectTransform>();
        rect.anchoredPosition = pos;
        rect.sizeDelta = sizeDelta;
        var t = go.GetComponent<TextMeshProUGUI>();
        t.font = _font;
        t.fontSize = size;
        t.text = content;
        t.color = Color.white;
        t.alignment = TextAlignmentOptions.Center;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.overflowMode = TextOverflowModes.Overflow;
        return t;
    }

    static TextMeshProUGUI WithTA(TextMeshProUGUI t)
    {
        t.gameObject.AddComponent<Febucci.TextAnimatorForUnity.TextMeshPro.TextAnimator_TMP>();
        return t;
    }

    static Image MakeImage(Transform parent, string name, Vector2 pos, Vector2 sizeDelta, Color color)
    {
        var go = new GameObject(name, typeof(Image));
        go.transform.SetParent(parent, false);
        var rect = go.GetComponent<RectTransform>();
        rect.anchoredPosition = pos;
        rect.sizeDelta = sizeDelta;
        go.GetComponent<Image>().color = color;
        return go.GetComponent<Image>();
    }

    static Image MakeBar(Transform parent, string name, Vector2 leftPos, Vector2 sizeDelta)
    {
        var bar = MakeImage(parent, name, leftPos, sizeDelta, new Color(0.35f, 0.9f, 0.45f));
        bar.GetComponent<RectTransform>().pivot = new Vector2(0f, 0.5f);
        bar.raycastTarget = false;
        return bar;
    }

    static void EnsureDir()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Resources"))
            AssetDatabase.CreateFolder("Assets", "Resources");
        if (!AssetDatabase.IsValidFolder("Assets/Resources/UI"))
            AssetDatabase.CreateFolder("Assets/Resources", "UI");
        if (!AssetDatabase.IsValidFolder(OutDir))
            AssetDatabase.CreateFolder("Assets/Resources/UI", "HUD");
    }

    static void SavePrefab(Transform root, string name)
    {
        PrefabUtility.SaveAsPrefabAsset(root.gameObject, $"{OutDir}/{name}.prefab");
        UnityEngine.Object.DestroyImmediate(root.gameObject);
    }
}
