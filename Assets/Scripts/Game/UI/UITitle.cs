using TMPro;

public class UITitle : UIHUD
{
    public enum Texts { TitleText, GuideText }

    public override void Init()
    {
        Bind<TextMeshProUGUI>(typeof(Texts));
    }

    public void SetTexts(string title, string guide)
    {
        Get<TextMeshProUGUI>((int)Texts.TitleText).text = title;
        Get<TextMeshProUGUI>((int)Texts.GuideText).text = guide;
    }
}
