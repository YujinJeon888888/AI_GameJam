using System;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

/// <summary>
/// 게임 UI 화면 5개를 프리팹으로 굽는다 → Assets/Resources/UI/HUD/ (UIManager 로드 경로).
/// 자식 이름은 각 뷰의 Bind enum과 정확히 일치해야 함.
/// </summary>
public static class GameUIBaker
{
    const string OutDir = "Assets/Resources/UI/HUD";
    const string FontPath = "Assets/UI/Fonts/Galmuri9.ttf";
    const string TmpFontPath = "Assets/UI/Fonts/Galmuri9SDF.asset";

    static TMP_FontAsset _font;
    static readonly Color BgColor = new Color(0.08f, 0.07f, 0.13f, 1f); // 어두운 남보라

    [MenuItem("Tools/Game/2. Bake UI Prefabs")]
    public static void Bake()
    {
        _font = GetOrCreateTmpFont();
        if (_font == null) return;
        EnsureDir();

        BakeTitle();
        BakeDraft();
        BakeRoundPick();
        BakeReveal();
        BakeResult();

        AssetDatabase.SaveAssets();
        Debug.Log($"[GameUIBaker] 5개 프리팹 베이크 완료 -> {OutDir}");
    }

    // ── 화면별 ───────────────────────────────────────────

    static void BakeTitle()
    {
        var root = MakeRoot("UITitle", typeof(UITitle));
        MakeText(root, "TitleText", "마법소녀 하나빼기!", 90, new Vector2(0, 150), new Vector2(1400, 140));
        MakeText(root, "GuideText", "", 36, new Vector2(0, -150), new Vector2(1200, 300));
        SavePrefab(root, "UITitle");
    }

    static void BakeDraft()
    {
        var root = MakeRoot("UIDraft", typeof(UIDraft));
        MakeText(root, "TurnText", "", 44, new Vector2(0, 480), new Vector2(900, 60));
        MakeText(root, "TimerText", "", 40, new Vector2(760, 480), new Vector2(300, 60));
        MakeText(root, "P1BudgetText", "", 34, new Vector2(-760, 320), new Vector2(360, 50));
        MakeText(root, "P2BudgetText", "", 34, new Vector2(760, 320), new Vector2(360, 50));

        for (int k = 0; k < 5; k++)
        {
            MakeText(root, $"P1Slot{k}", "—", 28, new Vector2(-760, 240 - k * 64), new Vector2(360, 50));
            MakeText(root, $"P2Slot{k}", "—", 28, new Vector2(760, 240 - k * 64), new Vector2(360, 50));
        }

        for (int i = 0; i < 9; i++)
        {
            int col = i % 3, row = i / 3;
            var pos = new Vector2((col - 1) * 270, 190 - row * 170);
            var bg = MakeImage(root, $"CellBg{i}", pos, new Vector2(250, 150), new Color(0.2f, 0.2f, 0.3f));
            MakeText(bg.transform, $"Cell{i}", "", 30, Vector2.zero, new Vector2(240, 140));
        }
        SavePrefab(root, "UIDraft");
    }

    static void BakeRoundPick()
    {
        var root = MakeRoot("UIRoundPick", typeof(UIRoundPick));
        MakeText(root, "HeaderText", "", 44, new Vector2(0, 480), new Vector2(1200, 60));
        MakeText(root, "TimerText", "", 40, new Vector2(0, 410), new Vector2(300, 55));
        MakeText(root, "P1StatusText", "", 42, new Vector2(-480, 300), new Vector2(600, 60));
        MakeText(root, "P2StatusText", "", 42, new Vector2(480, 300), new Vector2(600, 60));
        for (int k = 0; k < 5; k++)
        {
            MakeText(root, $"P1Slot{k}", "", 34, new Vector2(-480, 200 - k * 80), new Vector2(600, 60));
            MakeText(root, $"P2Slot{k}", "", 34, new Vector2(480, 200 - k * 80), new Vector2(600, 60));
        }
        MakeText(root, "CenterHint", "", 26, new Vector2(0, -440), new Vector2(1400, 45));
        SavePrefab(root, "UIRoundPick");
    }

    static void BakeReveal()
    {
        var root = MakeRoot("UIReveal", typeof(UIReveal));
        MakeText(root, "P1PickText", "", 60, new Vector2(-420, 120), new Vector2(700, 90));
        MakeText(root, "P2PickText", "", 60, new Vector2(420, 120), new Vector2(700, 90));
        MakeText(root, "OutcomeText", "", 72, new Vector2(0, -100), new Vector2(1400, 110));
        MakeText(root, "ScoreText", "", 40, new Vector2(0, -230), new Vector2(700, 60));
        SavePrefab(root, "UIReveal");
    }

    static void BakeResult()
    {
        var root = MakeRoot("UIResult", typeof(UIResult));
        MakeText(root, "WinnerText", "", 80, new Vector2(0, 120), new Vector2(1400, 120));
        MakeText(root, "ScoreText", "", 48, new Vector2(0, -60), new Vector2(700, 70));
        MakeText(root, "GuideText", "", 30, new Vector2(0, -220), new Vector2(700, 50));
        SavePrefab(root, "UIResult");
    }

    // ── 헬퍼 ─────────────────────────────────────────────

    static Transform MakeRoot(string name, Type viewType)
    {
        var go = new GameObject(name, typeof(Image), viewType);
        var rect = go.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        go.GetComponent<Image>().color = BgColor; // 불투명 배경 — 화면 겹침 방지
        return go.transform;
    }

    /// <summary>TMP SDF 폰트(Dynamic 아틀라스 — 한글 사전 베이킹 불필요, 스케일 무관 선명).</summary>
    static TMP_FontAsset GetOrCreateTmpFont()
    {
        var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(TmpFontPath);
        if (existing != null) return existing;

        var ttf = AssetDatabase.LoadAssetAtPath<Font>(FontPath);
        if (ttf == null)
        {
            Debug.LogError($"[GameUIBaker] 한글 폰트 없음: {FontPath} — 베이크 중단");
            return null;
        }

        var tmp = TMP_FontAsset.CreateFontAsset(ttf, 64, 9, GlyphRenderMode.SDFAA, 1024, 1024,
            AtlasPopulationMode.Dynamic);
        tmp.name = "Galmuri9SDF";
        AssetDatabase.CreateAsset(tmp, TmpFontPath);
        tmp.material.name = "Galmuri9SDF Material";
        tmp.atlasTextures[0].name = "Galmuri9SDF Atlas";
        AssetDatabase.AddObjectToAsset(tmp.material, tmp);
        AssetDatabase.AddObjectToAsset(tmp.atlasTextures[0], tmp);
        AssetDatabase.SaveAssets();
        Debug.Log($"[GameUIBaker] TMP 폰트 생성 -> {TmpFontPath}");
        return tmp;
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
