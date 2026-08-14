using TMPro;
using UnityEngine;

/// <summary>블라인드 픽 화면. 커서 없음 — 슬롯 핫키 직접 입력(1P=1~5, 2P=N/M/,/./슬래시). 서든데스 재사용.</summary>
public class UIRoundPick : UIHUD
{
    public enum Texts
    {
        HeaderText, TimerText, P1StatusText, P2StatusText, CenterHint,
        P1Slot0, P1Slot1, P1Slot2, P1Slot3, P1Slot4,
        P2Slot0, P2Slot1, P2Slot2, P2Slot3, P2Slot4,
    }

    static readonly string[] P1Keys = { "1", "2", "3", "4", "5" };
    static readonly string[] P2Keys = { "N", "M", ",", ".", "/" };

    public override void Init()
    {
        Bind<TextMeshProUGUI>(typeof(Texts));
    }

    public void SetHeader(int round, int score1, int score2)
    {
        Get<TextMeshProUGUI>((int)Texts.HeaderText).text = $"라운드 {round}   |   P1 {score1} : {score2} P2";
    }

    public void SetSuddenDeathHeader(int score1, int score2)
    {
        Get<TextMeshProUGUI>((int)Texts.HeaderText).text = $"서든데스! 진짜 가위바위보   |   P1 {score1} : {score2} P2";
    }

    /// <summary>고정 5슬롯 로스터 — 사용완료는 흐리게 + ✔ (정보용 마킹).</summary>
    public void SetRosters(CharacterDatabaseSO db, MatchState ms)
    {
        for (int p = 0; p < 2; p++)
        {
            int baseIdx = p == 0 ? (int)Texts.P1Slot0 : (int)Texts.P2Slot0;
            var keys = p == 0 ? P1Keys : P2Keys;
            for (int k = 0; k < 5; k++)
            {
                string label = $"[{keys[k]}] {db.characters[ms.Rosters[p][k]].ShortLabel}";
                Get<TextMeshProUGUI>(baseIdx + k).text =
                    ms.Used[p][k] ? $"<color=#777777>{label} ✔사용</color>" : label;
            }
        }
        Get<TextMeshProUGUI>((int)Texts.CenterHint).text =
            "몰래 선택! 자기 슬롯 키를 눌러 픽 (1P: 1~5 / 2P: N M , . /)";
    }

    public void SetSuddenDeathOptions()
    {
        string[] hands = { "가위", "바위", "보" };
        for (int p = 0; p < 2; p++)
        {
            int baseIdx = p == 0 ? (int)Texts.P1Slot0 : (int)Texts.P2Slot0;
            var keys = p == 0 ? P1Keys : P2Keys;
            for (int k = 0; k < 5; k++)
                Get<TextMeshProUGUI>(baseIdx + k).text = k < 3 ? $"[{keys[k]}] {hands[k]}" : "";
        }
        Get<TextMeshProUGUI>((int)Texts.CenterHint).text =
            "비기면 반복! (1P: 1/2/3 = 가위/바위/보, 2P: N/M/,)";
    }

    public void SetStatus(int player, string msg)
    {
        Get<TextMeshProUGUI>(player == 0 ? (int)Texts.P1StatusText : (int)Texts.P2StatusText).text = msg;
    }

    public void SetTimer(float remain)
    {
        Get<TextMeshProUGUI>((int)Texts.TimerText).text = $"{Mathf.CeilToInt(remain)}초";
    }
}
