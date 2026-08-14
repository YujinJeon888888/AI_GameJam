using UnityEngine;

[CreateAssetMenu(menuName = "Game/Character")]
public class CharacterSO : ScriptableObject
{
    public string displayName;
    public int cost;          // 0 / 1 / 2
    public HandType hand;
    public Sprite sprite;     // 일러 나오면 연결, null 허용

    public string ShortLabel => $"{displayName}({Judge.HandToKorean(hand)}·{cost})";
}
