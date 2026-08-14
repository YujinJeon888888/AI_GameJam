using UnityEngine;

/// <summary>
/// 코어루프 상태머신: Boot → Title → Draft → RoundPick ⇄ Reveal → (SuddenDeath) → Result → Title.
/// 화면은 UIManager HUD 프리팹, 입력은 PlayerInputPoll, 판정은 Judge/DraftState/MatchState(순수 로직).
/// </summary>
public class GameFlowController : Singleton<GameFlowController>
{
    enum Flow { Boot, Title, Draft, RoundPick, Reveal, SuddenDeath, Result }
    enum AfterReveal { NextRound, Result, SuddenDeath }

    const float DraftPickTime = 5f;   // 기획서: 드래프트 픽당 5초
    const float RoundPickTime = 10f;  // 기획서: 라운드 블라인드 픽 10초
    const float RevealTime = 2.5f;

    CharacterDatabaseSO _db;
    Flow _flow = Flow.Boot;
    DraftState _draft;
    MatchState _match;

    float _timer;
    int _draftCursor;
    readonly int[] _locked = new int[2];   // 라운드픽/서든데스 확정 슬롯, -1 = 미확정
    AfterReveal _afterReveal;
    int _sdWinner = -1;

    UIDraft _uiDraft;
    UIRoundPick _uiPick;

    void Start()
    {
        _db = Resources.Load<CharacterDatabaseSO>("Game/CharacterDatabase");
        if (_db == null)
        {
            Debug.LogError("[GameFlow] CharacterDatabase 없음 — Tools/Game/1. Bake Character Assets 실행 필요");
            return;
        }

        var cutscene = FindFirstObjectByType<CutscenePlayer>();
        if (cutscene != null) cutscene.Finished += GoTitle;
        else GoTitle();
    }

    void Update()
    {
        switch (_flow)
        {
            case Flow.Title: UpdateTitle(); break;
            case Flow.Draft: UpdateDraft(); break;
            case Flow.RoundPick: UpdateRoundPick(false); break;
            case Flow.SuddenDeath: UpdateRoundPick(true); break;
            case Flow.Reveal: UpdateReveal(); break;
            case Flow.Result: UpdateResult(); break;
        }
    }

    // ── Title ────────────────────────────────────────────

    void GoTitle()
    {
        _flow = Flow.Title;
        _draft = null;
        _match = null;
        _sdWinner = -1;
        HideAll();
        UIManager.Instance.ShowHUDUI<UITitle>().SetTexts(
            "마법소녀 하나빼기!",
            "1P: WASD 이동 · 왼쪽 Shift 확인\n2P: 방향키 이동 · Enter 확인\n\n아무 확인 키로 시작!");
        SoundManager.Instance.SetPhase(GamePhase.Title);
    }

    void UpdateTitle()
    {
        if (PlayerInputPoll.AnyConfirm()) StartDraft();
    }

    // ── Draft ────────────────────────────────────────────

    void StartDraft()
    {
        _flow = Flow.Draft;
        _draft = new DraftState();
        _draftCursor = 4; // 3×3 중앙
        _timer = DraftPickTime;
        HideAll();
        _uiDraft = UIManager.Instance.ShowHUDUI<UIDraft>();
        _uiDraft.Refresh(_draft, _db, _draftCursor);
        _uiDraft.SetTimer(_timer);
        SoundManager.Instance.SetPhase(GamePhase.Draft);
        SoundManager.Instance.PlaySFX(SFXType.PickConfirm);
    }

    void UpdateDraft()
    {
        _timer -= Time.deltaTime;
        _uiDraft.SetTimer(_timer);

        var nav = PlayerInputPoll.Poll(_draft.CurrentPlayer);
        if (nav.dx != 0 || nav.dy != 0)
        {
            int col = (_draftCursor % 3 + nav.dx + 3) % 3;
            int row = (_draftCursor / 3 + nav.dy + 3) % 3;
            _draftCursor = row * 3 + col;
            _uiDraft.Refresh(_draft, _db, _draftCursor);
            SoundManager.Instance.PlaySFX(SFXType.PickMove);
        }

        bool picked = false;
        if (nav.confirm && _draft.CanPick(_db.characters[_draftCursor].cost))
        {
            _draft.Pick(_draftCursor, _db.characters[_draftCursor].cost);
            picked = true;
        }
        else if (_timer <= 0f)
        {
            var pool = _draft.AffordableIndices(_db.Costs());
            int idx = pool[Random.Range(0, pool.Count)];
            _draft.Pick(idx, _db.characters[idx].cost);
            picked = true;
        }

        if (!picked) return;
        SoundManager.Instance.PlaySFX(SFXType.PickConfirm);
        _timer = DraftPickTime;
        _uiDraft.Refresh(_draft, _db, _draftCursor);
        if (_draft.IsComplete) StartMatch();
    }

    // ── RoundPick / SuddenDeath ──────────────────────────

    void StartMatch()
    {
        _match = new MatchState(_draft.Rosters[0], _draft.Rosters[1]);
        SoundManager.Instance.SetPhase(GamePhase.Round);
        StartRoundPick();
    }

    void StartRoundPick()
    {
        _flow = Flow.RoundPick;
        _timer = RoundPickTime;
        HideAll();
        _uiPick = UIManager.Instance.ShowHUDUI<UIRoundPick>();
        _uiPick.SetHeader(_match.Round, _match.Score[0], _match.Score[1]);
        _uiPick.SetRosters(_db, _match);
        _uiPick.SetTimer(_timer);

        for (int p = 0; p < 2; p++)
        {
            var unused = _match.UnusedSlots(p);
            if (unused.Count == 1) // 마지막 남은 캐릭 강제픽
            {
                _locked[p] = unused[0];
                _uiPick.SetStatus(p, "자동 선택");
            }
            else
            {
                _locked[p] = -1;
                _uiPick.SetStatus(p, "선택중…");
            }
        }
        TryReveal();
    }

    void StartSuddenDeath()
    {
        _flow = Flow.SuddenDeath;
        _timer = RoundPickTime;
        HideAll();
        _uiPick = UIManager.Instance.ShowHUDUI<UIRoundPick>();
        _uiPick.SetSuddenDeathHeader(_match.Score[0], _match.Score[1]);
        _uiPick.SetSuddenDeathOptions();
        _uiPick.SetTimer(_timer);
        for (int p = 0; p < 2; p++)
        {
            _locked[p] = -1;
            _uiPick.SetStatus(p, "선택중…");
        }
    }

    void UpdateRoundPick(bool sudden)
    {
        _timer -= Time.deltaTime;
        _uiPick.SetTimer(_timer);

        for (int p = 0; p < 2; p++)
        {
            if (_locked[p] >= 0) continue;

            int slot = PlayerInputPoll.SlotPressed(p);
            bool valid = sudden
                ? slot >= 0 && slot < 3
                : slot >= 0 && !_match.Used[p][slot];

            if (valid)
            {
                _locked[p] = slot;
                _uiPick.SetStatus(p, "선택했어!");
                SoundManager.Instance.PlaySFX(SFXType.PickConfirm);
            }
            else if (_timer <= 0f)
            {
                if (sudden) _locked[p] = Random.Range(0, 3);
                else
                {
                    var unused = _match.UnusedSlots(p);
                    _locked[p] = unused[Random.Range(0, unused.Count)];
                }
                _uiPick.SetStatus(p, "시간 초과 — 랜덤!");
            }
        }
        TryReveal();
    }

    void TryReveal()
    {
        if (_locked[0] < 0 || _locked[1] < 0) return;
        if (_flow == Flow.SuddenDeath) RevealSuddenDeath();
        else RevealRound();
    }

    // ── Reveal ───────────────────────────────────────────

    void RevealRound()
    {
        var c1 = _db.characters[_match.Rosters[0][_locked[0]]];
        var c2 = _db.characters[_match.Rosters[1][_locked[1]]];
        var outcome = Judge.JudgeRound(c1.cost, c1.hand, c2.cost, c2.hand);
        _match.Use(0, _locked[0]);
        _match.Use(1, _locked[1]);
        _match.ApplyOutcome(outcome);

        string reason = c1.cost != c2.cost ? "코스트 우세" : "상성 승";
        string banner = outcome == Judge.Outcome.Draw ? "무승부!"
            : outcome == Judge.Outcome.P1 ? $"P1 승리! ({reason})" : $"P2 승리! ({reason})";

        if (_match.IsOver)
            _afterReveal = _match.Winner.HasValue ? AfterReveal.Result : AfterReveal.SuddenDeath;
        else
            _afterReveal = AfterReveal.NextRound;

        ShowReveal(c1.ShortLabel, c2.ShortLabel, banner);
    }

    void RevealSuddenDeath()
    {
        var h1 = (HandType)_locked[0];
        var h2 = (HandType)_locked[1];
        var outcome = Judge.JudgeHand(h1, h2);

        if (outcome == Judge.Outcome.Draw)
        {
            _afterReveal = AfterReveal.SuddenDeath;
            ShowReveal(Judge.HandToKorean(h1), Judge.HandToKorean(h2), "무승부! 다시!");
        }
        else
        {
            _sdWinner = outcome == Judge.Outcome.P1 ? 0 : 1;
            _afterReveal = AfterReveal.Result;
            ShowReveal(Judge.HandToKorean(h1), Judge.HandToKorean(h2), $"P{_sdWinner + 1} 승리!");
        }
    }

    void ShowReveal(string p1, string p2, string banner)
    {
        _flow = Flow.Reveal;
        _timer = RevealTime;
        HideAll();
        var ui = UIManager.Instance.ShowHUDUI<UIReveal>();
        ui.Show(p1, p2, $"가위~바위~보!\n{banner}", $"P1 {_match.Score[0]} : {_match.Score[1]} P2");
        SoundManager.Instance.PlaySFX(SFXType.RoundReveal);
    }

    void UpdateReveal()
    {
        _timer -= Time.deltaTime;
        if (_timer > 0f && !PlayerInputPoll.AnyConfirm()) return;

        switch (_afterReveal)
        {
            case AfterReveal.NextRound: StartRoundPick(); break;
            case AfterReveal.SuddenDeath: StartSuddenDeath(); break;
            case AfterReveal.Result: ShowResult(); break;
        }
    }

    // ── Result ───────────────────────────────────────────

    void ShowResult()
    {
        _flow = Flow.Result;
        HideAll();
        int winner = _match.Winner ?? _sdWinner;
        UIManager.Instance.ShowHUDUI<UIResult>().Show(winner, _match.Score[0], _match.Score[1]);
        SoundManager.Instance.SetPhase(GamePhase.Result);
        SoundManager.Instance.PlaySFX(SFXType.MatchWin);
    }

    void UpdateResult()
    {
        if (PlayerInputPoll.AnyConfirm()) GoTitle();
    }

    // ── 공통 ─────────────────────────────────────────────

    void HideAll()
    {
        UIManager.Instance.HideHUDUI<UITitle>();
        UIManager.Instance.HideHUDUI<UIDraft>();
        UIManager.Instance.HideHUDUI<UIRoundPick>();
        UIManager.Instance.HideHUDUI<UIReveal>();
        UIManager.Instance.HideHUDUI<UIResult>();
    }
}
