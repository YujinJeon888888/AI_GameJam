using System.Collections.Generic;

/// <summary>
/// 스네이크 드래프트 상태. 순수 C# — 랜덤은 호출부 책임.
/// 인당 5코스트, 5픽, 중복 허용.
/// </summary>
public class DraftState
{
    public static readonly int[] PickOrder = { 0, 1, 1, 0, 0, 1, 1, 0, 0, 1 }; // 스네이크 (기획서 확정)

    public int PickIndex { get; private set; }
    public readonly int[] Budgets = { 5, 5 };
    public readonly List<int>[] Rosters = { new List<int>(), new List<int>() };

    public bool IsComplete => PickIndex >= PickOrder.Length;
    public int CurrentPlayer => PickOrder[PickIndex];

    public bool CanPick(int cost) => cost <= Budgets[CurrentPlayer];

    public void Pick(int charIndex, int cost)
    {
        Budgets[CurrentPlayer] -= cost;
        Rosters[CurrentPlayer].Add(charIndex);
        PickIndex++;
    }

    /// <summary>현재 플레이어가 예산 내로 고를 수 있는 캐릭 인덱스. 0코스트가 항상 있어 비지 않음.</summary>
    public List<int> AffordableIndices(IReadOnlyList<int> costs)
    {
        var result = new List<int>();
        for (int i = 0; i < costs.Count; i++)
            if (CanPick(costs[i])) result.Add(i);
        return result;
    }
}
