using TMPro;

public class UIResult : UIHUD
{
    public enum Texts { WinnerText, ScoreText, GuideText }

    public override void Init()
    {
        Bind<TextMeshProUGUI>(typeof(Texts));
    }

    public void Show(int winner, int score1, int score2)
    {
        Get<TextMeshProUGUI>((int)Texts.WinnerText).text = $"P{winner + 1} 마법소녀 승리!";
        Get<TextMeshProUGUI>((int)Texts.ScoreText).text = $"P1 {score1} : {score2} P2";
        Get<TextMeshProUGUI>((int)Texts.GuideText).text = "확인 키를 누르면 타이틀로";
    }
}
