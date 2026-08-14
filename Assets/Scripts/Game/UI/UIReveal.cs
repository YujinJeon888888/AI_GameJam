using TMPro;

public class UIReveal : UIHUD
{
    public enum Texts { P1PickText, P2PickText, OutcomeText, ScoreText }

    public override void Init()
    {
        Bind<TextMeshProUGUI>(typeof(Texts));
    }

    public void Show(string p1Pick, string p2Pick, string outcome, string score)
    {
        Get<TextMeshProUGUI>((int)Texts.P1PickText).text = p1Pick;
        Get<TextMeshProUGUI>((int)Texts.P2PickText).text = p2Pick;
        Get<TextMeshProUGUI>((int)Texts.OutcomeText).text = outcome;
        Get<TextMeshProUGUI>((int)Texts.ScoreText).text = score;
    }
}
