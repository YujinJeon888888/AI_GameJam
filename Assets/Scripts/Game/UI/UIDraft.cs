using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UIDraft : UIHUD
{
    public enum Texts
    {
        TurnText, TimerText, P1BudgetText, P2BudgetText,
        P1Slot0, P1Slot1, P1Slot2, P1Slot3, P1Slot4,
        P2Slot0, P2Slot1, P2Slot2, P2Slot3, P2Slot4,
        Cell0, Cell1, Cell2, Cell3, Cell4, Cell5, Cell6, Cell7, Cell8,
    }

    public enum Cells
    {
        CellBg0, CellBg1, CellBg2, CellBg3, CellBg4, CellBg5, CellBg6, CellBg7, CellBg8,
    }

    static readonly Color ColNormal = new Color(0.20f, 0.20f, 0.30f);
    static readonly Color ColCursor = new Color(0.85f, 0.70f, 0.15f);
    static readonly Color ColBlocked = new Color(0.12f, 0.12f, 0.14f);

    public override void Init()
    {
        Bind<TextMeshProUGUI>(typeof(Texts));
        Bind<Image>(typeof(Cells));
    }

    public void Refresh(DraftState ds, CharacterDatabaseSO db, int cursor)
    {
        int cur = ds.IsComplete ? -1 : ds.CurrentPlayer;
        Get<TextMeshProUGUI>((int)Texts.TurnText).text = cur < 0 ? "드래프트 완료!" : $"P{cur + 1} 선택 차례  ({ds.PickIndex + 1}/10)";
        Get<TextMeshProUGUI>((int)Texts.P1BudgetText).text = $"P1 남은 코스트: {ds.Budgets[0]}";
        Get<TextMeshProUGUI>((int)Texts.P2BudgetText).text = $"P2 남은 코스트: {ds.Budgets[1]}";

        for (int p = 0; p < 2; p++)
        {
            int baseIdx = p == 0 ? (int)Texts.P1Slot0 : (int)Texts.P2Slot0;
            for (int k = 0; k < 5; k++)
            {
                var t = Get<TextMeshProUGUI>(baseIdx + k);
                t.text = k < ds.Rosters[p].Count ? db.characters[ds.Rosters[p][k]].ShortLabel : "—";
            }
        }

        for (int i = 0; i < 9; i++)
        {
            var c = db.characters[i];
            Get<TextMeshProUGUI>((int)Texts.Cell0 + i).text = $"{c.displayName}\n{Judge.HandToKorean(c.hand)} · 코스트{c.cost}";
            bool blocked = cur >= 0 && !ds.CanPick(c.cost);
            var img = Get<Image>((int)Cells.CellBg0 + i);
            img.color = i == cursor ? ColCursor : blocked ? ColBlocked : ColNormal;
        }
    }

    public void SetTimer(float remain)
    {
        Get<TextMeshProUGUI>((int)Texts.TimerText).text = $"{Mathf.CeilToInt(remain)}초";
    }
}
