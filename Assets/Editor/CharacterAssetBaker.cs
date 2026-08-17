using UnityEditor;
using UnityEngine;

public static class CharacterAssetBaker
{
    const string Dir = "Assets/Resources/Game";

    static readonly (string name, int cost, HandType hand)[] Defs =
    {
        ("미유",   0, HandType.Scissors),
        ("모모",   0, HandType.Rock),
        ("루나",   0, HandType.Paper),
        ("세라",   1, HandType.Scissors),
        ("히카리", 1, HandType.Rock),
        ("아리아", 1, HandType.Paper),
        ("유키",   2, HandType.Scissors),
        ("레이나", 2, HandType.Rock),
        ("스텔라", 2, HandType.Paper),
    };

    /// <summary>캐릭터 일러 로드 — UI용 임포트 설정(FullRect 등) 보정 후 반환.</summary>
    static Sprite LoadCharSprite(string path)
    {
        if (!SpriteImportUtil.EnsureUISprite(path)) return null;
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    [MenuItem("Tools/Game/1. Bake Character Assets")]
    public static void Bake()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Resources"))
            AssetDatabase.CreateFolder("Assets", "Resources");
        if (!AssetDatabase.IsValidFolder(Dir))
            AssetDatabase.CreateFolder("Assets/Resources", "Game");

        var chars = new CharacterSO[Defs.Length];
        for (int i = 0; i < Defs.Length; i++)
        {
            var path = $"{Dir}/Char_{i}_{Defs[i].cost}{Defs[i].hand}.asset";
            var so = AssetDatabase.LoadAssetAtPath<CharacterSO>(path);
            if (so == null)
            {
                so = ScriptableObject.CreateInstance<CharacterSO>();
                AssetDatabase.CreateAsset(so, path);
            }
            so.displayName = Defs[i].name;
            so.cost = Defs[i].cost;
            so.hand = Defs[i].hand;
            // 아트 규칙: char_{타입}_{코스트}.png = 전신, head_{타입}_{코스트}.png = 두상 크롭
            so.sprite = LoadCharSprite($"{Dir}/char_{Defs[i].hand}_{Defs[i].cost}.png");
            so.head = LoadCharSprite($"{Dir}/head_{Defs[i].hand}_{Defs[i].cost}.png");
            EditorUtility.SetDirty(so);
            chars[i] = so;
        }

        var dbPath = $"{Dir}/CharacterDatabase.asset";
        var db = AssetDatabase.LoadAssetAtPath<CharacterDatabaseSO>(dbPath);
        if (db == null)
        {
            db = ScriptableObject.CreateInstance<CharacterDatabaseSO>();
            AssetDatabase.CreateAsset(db, dbPath);
        }
        db.characters = chars;
        EditorUtility.SetDirty(db);
        AssetDatabase.SaveAssets();
        Debug.Log($"[CharacterAssetBaker] {Defs.Length}종 + DB 베이크 완료 -> {Dir}");
    }
}
