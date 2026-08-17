using UnityEngine;

[CreateAssetMenu(menuName = "Game/Character")]
public class CharacterSO : ScriptableObject
{
    public string displayName;
    public int cost;          // 0 / 1 / 2
    public HandType hand;
    public Sprite sprite;     // 전신 일러 (좌우 패널용), null 허용
    public Sprite head;       // 두상 크롭 (그리드·로스터 슬롯용), null 허용

    public string ShortLabel => $"{displayName}({Judge.HandToKorean(hand)}·{cost})";
}
