using UnityEngine;

/// <summary>9종 캐릭터 DB. 순서 = 코스트0 가위/바위/보, 코스트1 …, 코스트2 …. 드래프트 3×3 그리드 인덱스와 1:1.</summary>
[CreateAssetMenu(menuName = "Game/CharacterDatabase")]
public class CharacterDatabaseSO : ScriptableObject
{
    public CharacterSO[] characters;

    public int[] Costs()
    {
        var costs = new int[characters.Length];
        for (int i = 0; i < characters.Length; i++) costs[i] = characters[i].cost;
        return costs;
    }
}
