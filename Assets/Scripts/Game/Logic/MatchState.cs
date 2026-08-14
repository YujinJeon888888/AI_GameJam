using System.Collections.Generic;

/// <summary>
/// 5판3선 매치 상태. 로스터는 고정 5슬롯(핫키 1:1) — 소모는 Used 마킹, 목록에서 제거하지 않음.
/// Winner == null && IsOver → 동점 → 서든데스.
/// </summary>
public class MatchState
{
    public readonly List<int>[] Rosters;
    public readonly bool[][] Used = { new bool[5], new bool[5] };
    public readonly int[] Score = new int[2];
    public int Round { get; private set; } = 1;

    public MatchState(List<int> roster1, List<int> roster2)
    {
        Rosters = new[] { new List<int>(roster1), new List<int>(roster2) };
    }

    public void ApplyOutcome(Judge.Outcome o)
    {
        if (o == Judge.Outcome.P1) Score[0]++;
        else if (o == Judge.Outcome.P2) Score[1]++;
        Round++;
    }

    public void Use(int player, int slot) => Used[player][slot] = true;

    public List<int> UnusedSlots(int player)
    {
        var result = new List<int>();
        for (int i = 0; i < Used[player].Length; i++)
            if (!Used[player][i]) result.Add(i);
        return result;
    }

    public bool IsOver => Score[0] >= 3 || Score[1] >= 3 || Round > 5;

    /// <summary>0/1 = 승자, null = 진행 중이거나 동점(서든데스행).</summary>
    public int? Winner
    {
        get
        {
            if (Score[0] >= 3) return 0;
            if (Score[1] >= 3) return 1;
            if (Round <= 5) return null;
            if (Score[0] > Score[1]) return 0;
            if (Score[1] > Score[0]) return 1;
            return null;
        }
    }
}
