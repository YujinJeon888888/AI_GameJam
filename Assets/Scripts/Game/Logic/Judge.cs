/// <summary>
/// 라운드 판정. 순수 static — 씬/유니티 비의존.
/// 규칙: 코스트 높은 쪽 무조건 승 → 동코스트면 가위바위보 → 동코스트·동타입 무승부.
/// </summary>
public static class Judge
{
    public enum Outcome { Draw, P1, P2 }

    public static Outcome JudgeRound(int cost1, HandType hand1, int cost2, HandType hand2)
    {
        if (cost1 != cost2) return cost1 > cost2 ? Outcome.P1 : Outcome.P2;
        return JudgeHand(hand1, hand2);
    }

    /// <summary>일반 가위바위보 (서든데스에서도 직접 사용).</summary>
    public static Outcome JudgeHand(HandType a, HandType b)
    {
        if (a == b) return Outcome.Draw;
        // Scissors(0) < Rock(1) < Paper(2) 순환: a가 b를 이기면 (b - a + 3) % 3 == 2
        return ((int)b - (int)a + 3) % 3 == 2 ? Outcome.P1 : Outcome.P2;
    }

    /// <summary>코스트를 별로 — 0코스트는 빈 문자열.</summary>
    public static string CostStars(int cost) => cost switch
    {
        1 => "★",
        2 => "★★",
        _ => "",
    };

    public static string HandToKorean(HandType h) => h switch
    {
        HandType.Scissors => "가위",
        HandType.Rock => "바위",
        _ => "보",
    };
}
