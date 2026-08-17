using DG.Tweening;
using UnityEngine;

/// <summary>
/// 코어루프 상태머신: Boot → Title → Draft → RoundPick ⇄ Reveal → (SuddenDeath) → Result → Title.
/// 화면은 UIManager HUD 프리팹, 입력은 PlayerInputPoll, 판정은 Judge/DraftState/MatchState(순수 로직).
/// </summary>
public class GameFlowController : Singleton<GameFlowController>
{
    enum Flow { Boot, Title, Draft, RoundPick, Reveal, SuddenDeath, Result }
    enum AfterReveal { NextRound, Result, SuddenDeath }

    const float DraftPickTime = 10f;  // 드래프트 픽당 10초 (기획서 5초 → 유저 요청으로 완화)
    const float RoundPickTime = 10f;  // 기획서: 라운드 블라인드 픽 10초

    CharacterDatabaseSO _db;
    Flow _flow = Flow.Boot;
    DraftState _draft;
    MatchState _match;

    float _timer;
    readonly int[] _draftCur = { 4, 4 };   // 1P·2P 커서 (동시 표시, 픽은 턴제)
    readonly int[] _locked = new int[2];   // 라운드픽/서든데스 확정 슬롯, -1 = 미확정
    AfterReveal _afterReveal;
    int _sdWinner = -1;
    bool _roundFresh; // 라운드 화면 첫 진입 여부 (전환 연출용)
    bool _bgmDucked;  // 타이머 임박 덕킹 상태
    int _lastTickSec = -1; // 타이머 틱 SFX용
    readonly Sprite[] _lastPickSprite = new Sprite[2];   // 마지막으로 낸 캐릭터 (결과 화면용)
    readonly CharacterSO[] _lastPickChar = new CharacterSO[2];
    readonly CharacterSO[] _lastUltChar = new CharacterSO[2];   // 각 플레이어가 마지막으로 쓴 2코스트
    UltCutin _cutin;

    UIDraft _uiDraft;
    UIRound _uiRound;
    readonly bool[] _revealReady = new bool[2];

    void Start()
    {
        _db = Resources.Load<CharacterDatabaseSO>("Game/CharacterDatabase");
        if (_db == null)
        {
            Debug.LogError("[GameFlow] CharacterDatabase 없음 — Tools/Game/1. Bake Character Assets 실행 필요");
            return;
        }

        _cutin = FindFirstObjectByType<UltCutin>();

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
        _lastUltChar[0] = _lastUltChar[1] = null;
        HideAll();
        var title = UIManager.Instance.ShowHUDUI<UITitle>();
        UIJuice.ScreenIn(title, 0.6f);   // 컷신 암전에서 천천히 밝아지게
        title.SetTexts(
            "<rainb><wave>마법소녀 하나빼기!</wave></rainb>",
            "<b>Press Space to start ...</b>");
        title.PlayIntro();
        SoundManager.Instance.SetPhase(GamePhase.Title);
    }

    void UpdateTitle()
    {
        if (PlayerInputPoll.StartPressed()) StartDraft();
    }

    // ── Draft ────────────────────────────────────────────

    void StartDraft()
    {
        _flow = Flow.Draft;
        _draft = new DraftState();
        _draftCur[0] = 0; // 피그마: 1P 좌상단
        _draftCur[1] = 5; // 피그마: 2P 중단 우측
        _timer = DraftPickTime;
        HideAll();
        _uiDraft = UIManager.Instance.ShowHUDUI<UIDraft>();
        UIJuice.ScreenIn(_uiDraft);
        _uiDraft.Refresh(_draft, _db, _draftCur[0], _draftCur[1]);
        _uiDraft.SetTimer(_timer, DraftPickTime);
        _uiDraft.PlayShuffleIn();
        SoundManager.Instance.SetPhase(GamePhase.Draft);
        SoundManager.Instance.PlaySFX(SFXType.PickConfirm);
    }

    void UpdateDraft()
    {
        if (_draft.IsComplete) return; // 정렬 연출 중 — StartMatch는 DelayedCall이 호출

        _timer -= Time.deltaTime;
        _uiDraft.SetTimer(_timer, DraftPickTime);
        UpdateTimerDuck();

        // 커서 이동/픽 모두 현재 턴 플레이어만 — 상대 커서는 표시만 되고 얼어있음
        int player = _draft.CurrentPlayer;
        var navs = new PlayerInputPoll.Nav[2];
        navs[player] = PlayerInputPoll.Poll(player);
        if (navs[player].dx != 0 || navs[player].dy != 0)
        {
            int col = (_draftCur[player] % 3 + navs[player].dx + 3) % 3;
            int row = (_draftCur[player] / 3 + navs[player].dy + 3) % 3;
            _draftCur[player] = row * 3 + col;
            _uiDraft.Refresh(_draft, _db, _draftCur[0], _draftCur[1]);
            SoundManager.Instance.PlaySFX(SFXType.PickMove);
        }

        int cursor = _draftCur[player];
        int pickCell = -1;
        if (navs[player].confirm && _draft.CanPick(_db.characters[cursor].cost))
        {
            pickCell = cursor;
        }
        else if (navs[player].confirm)
        {
            _uiDraft.DenyCell(cursor); // 예산 부족 — 거부 피드백
            SoundManager.Instance.PlaySFX(SFXType.Deny);
        }
        else if (_timer <= 0f)
        {
            var pool = _draft.AffordableIndices(_db.Costs());
            pickCell = pool[Random.Range(0, pool.Count)];
        }

        if (pickCell < 0) return;
        int slotIdx = _draft.Rosters[player].Count; // 새로 추가될 슬롯 위치
        int pickedCost = _db.characters[pickCell].cost;
        _draft.Pick(pickCell, pickedCost);
        // 코스트별 확정음 음높이 차등 (0/1/2코 → 1.0/1.12/1.25)
        SoundManager.Instance.PlaySFX(SFXType.PickConfirm, 1f + pickedCost * 0.12f);
        _timer = DraftPickTime;
        ClearTimerDuck();
        _uiDraft.Refresh(_draft, _db, _draftCur[0], _draftCur[1]);
        _uiDraft.OnPicked(player, slotIdx, pickCell);
        if (_draft.IsComplete)
        {
            // 확보한 5장 정렬 연출 + 드래프트 브금 페이드아웃 → 라운드 브릿지
            _uiDraft.CelebrateRosters();
            SoundManager.Instance.PlaySFX(SFXType.DraftComplete);
            SoundManager.Instance.StopBGMFade();
            DOVirtual.DelayedCall(1.0f, StartMatch).SetLink(gameObject);
        }
        else if (_draft.CurrentPlayer != player)
        {
            SoundManager.Instance.PlaySFX(SFXType.TurnSwitch); // 1P↔2P 턴 전환
        }
    }

    // ── RoundPick / SuddenDeath ──────────────────────────

    void StartMatch()
    {
        _match = new MatchState(_draft.Rosters[0], _draft.Rosters[1]);
        _roundFresh = true;
        SoundManager.Instance.SetPhase(GamePhase.Round);
        StartRoundPick();
    }

    void StartRoundPick()
    {
        _flow = Flow.RoundPick;
        _timer = RoundPickTime;
        if (_roundFresh)
        {
            _roundFresh = false;
            HideAll();
            _uiRound = UIManager.Instance.ShowHUDUI<UIRound>();
            UIJuice.ScreenIn(_uiRound);
        }
        _uiRound.SetupRound(_db, _match);
        _uiRound.SetTimer(_timer, RoundPickTime);

        for (int p = 0; p < 2; p++)
        {
            var unused = _match.UnusedSlots(p);
            if (unused.Count == 1) // 마지막 남은 캐릭 강제픽
            {
                _locked[p] = unused[0];
                _uiRound.SetStatus(p, "자동 선택");
            }
            else
            {
                _locked[p] = -1;
                _uiRound.SetStatus(p, "<wave>선택중…</wave>");
                // 픽 대기 — 자기 로스터 5명의 두상이 번갈아 나타나는 연출 (피그마)
                var sprites = new Sprite[5];
                for (int k = 0; k < 5; k++)
                {
                    var rc = _db.characters[_match.Rosters[p][k]];
                    sprites[k] = rc.head != null ? rc.head : _uiRound.HandSprite(rc.hand);
                }
                _uiRound.StartIdleCycle(p, sprites);
            }
        }
        TryReveal();
    }

    void StartSuddenDeath()
    {
        _flow = Flow.SuddenDeath;
        _timer = RoundPickTime;
        // 서든데스 전용 테마 없음(에셋 대기) — 브금 페이드아웃으로 미니멀 긴장감 대체
        SoundManager.Instance.StopBGMFade();
        _uiRound.SetupSuddenDeath(_match);
        _uiRound.SetTimer(_timer, RoundPickTime);
        for (int p = 0; p < 2; p++)
        {
            _locked[p] = -1;
            _uiRound.SetStatus(p, "<wave>선택중…</wave>");
            _uiRound.StartIdleCycle(p, new[]
            {
                _uiRound.HandSprite(HandType.Scissors),
                _uiRound.HandSprite(HandType.Rock),
                _uiRound.HandSprite(HandType.Paper),
            });
        }
    }

    void UpdateRoundPick(bool sudden)
    {
        _timer -= Time.deltaTime;
        _uiRound.SetTimer(_timer, RoundPickTime);
        if (!sudden) UpdateTimerDuck(); // 서든데스는 브금 정지 상태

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
                _uiRound.StopIdleCycle(p);
                _uiRound.StampStatus(p, "<bounce>선택했어!</bounce>");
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
                _uiRound.StopIdleCycle(p);
                _uiRound.StampStatus(p, "<shake>시간 초과!</shake>");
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
        _lastPickSprite[0] = c1.sprite != null ? c1.sprite : _uiRound.HandSprite(c1.hand);
        _lastPickSprite[1] = c2.sprite != null ? c2.sprite : _uiRound.HandSprite(c2.hand);
        _lastPickChar[0] = c1;
        _lastPickChar[1] = c2;
        if (c1.cost == 2) _lastUltChar[0] = c1;
        if (c2.cost == 2) _lastUltChar[1] = c2;
        var outcome = Judge.JudgeRound(c1.cost, c1.hand, c2.cost, c2.hand);
        _match.Use(0, _locked[0]);
        _match.Use(1, _locked[1]);
        _match.ApplyOutcome(outcome);

        string banner = outcome == Judge.Outcome.Draw ? "<wiggle>무승부!</wiggle>"
            : outcome == Judge.Outcome.P1 ? "<shake>1P wins!</shake>" : "<shake>2P wins!</shake>";
        var kind = outcome == Judge.Outcome.Draw ? UIRound.Kind.Draw
            : c1.cost != c2.cost ? UIRound.Kind.Cost : UIRound.Kind.Hand;

        if (_match.IsOver)
            _afterReveal = _match.Winner.HasValue ? AfterReveal.Result : AfterReveal.SuddenDeath;
        else
            _afterReveal = AfterReveal.NextRound;

        // 사용 마킹 즉시 반영
        _uiRound.RefreshRoster(_db, _match);
        BeginReveal();

        void ShowIt() => _uiRound.PlayReveal(c1.ShortLabel, c2.ShortLabel,
            c1.sprite != null ? c1.sprite : _uiRound.HandSprite(c1.hand),
            c2.sprite != null ? c2.sprite : _uiRound.HandSprite(c2.hand),
            banner, kind, OutcomeToCard(outcome), _match.Score[0], _match.Score[1]);

        // 2코스트 컷인 — 각 플레이어 패널 위치에서 동시 재생
        HandType? u1 = c1.cost == 2 ? c1.hand : (HandType?)null;
        HandType? u2 = c2.cost == 2 ? c2.hand : (HandType?)null;

        if ((u1.HasValue || u2.HasValue) && _cutin != null) PlayCutin(u1, u2, ShowIt);
        else ShowIt();
    }

    /// <summary>컷인 영상 재생 후 콜백 — 구독 해제까지 처리.</summary>
    void PlayCutin(HandType? p1, HandType? p2, System.Action onDone)
    {
        System.Action handler = null;
        handler = () =>
        {
            _cutin.Finished -= handler;
            onDone();
        };
        _cutin.Finished += handler;
        _cutin.Play(p1, p2);
    }

    void RevealSuddenDeath()
    {
        var h1 = (HandType)_locked[0];
        var h2 = (HandType)_locked[1];
        _lastPickSprite[0] = _uiRound.HandSprite(h1);
        _lastPickSprite[1] = _uiRound.HandSprite(h2);
        var outcome = Judge.JudgeHand(h1, h2);

        string banner;
        int winnerCard;
        if (outcome == Judge.Outcome.Draw)
        {
            _afterReveal = AfterReveal.SuddenDeath;
            banner = "<wiggle>무승부! 다시!</wiggle>";
            winnerCard = -1;
        }
        else
        {
            _sdWinner = outcome == Judge.Outcome.P1 ? 0 : 1;
            _afterReveal = AfterReveal.Result;
            banner = $"<shake>{_sdWinner + 1}P wins!</shake>";
            winnerCard = _sdWinner;
        }
        BeginReveal();
        _uiRound.PlayReveal(Judge.HandToKorean(h1), Judge.HandToKorean(h2),
            _uiRound.HandSprite(h1), _uiRound.HandSprite(h2),
            banner, winnerCard < 0 ? UIRound.Kind.Draw : UIRound.Kind.Hand,
            winnerCard, _match.Score[0], _match.Score[1]);
    }

    static int OutcomeToCard(Judge.Outcome o) =>
        o == Judge.Outcome.P1 ? 0 : o == Judge.Outcome.P2 ? 1 : -1;

    void BeginReveal()
    {
        _flow = Flow.Reveal;
        _revealReady[0] = _revealReady[1] = false;
        // 콜 직전 브금 브레이크 → 콜(1.72s)+슬라이드(0.45s) 뒤 임팩트, 그 0.8초 후 자연 복귀
        SoundManager.Instance.DuckBGM(0.12f, 0.1f);
        DOVirtual.DelayedCall(2.8f, () => SoundManager.Instance.RestoreBGMDuck(0.8f))
            .SetLink(gameObject);
        _bgmDucked = false;
        SoundManager.Instance.PlaySFX(SFXType.RoundReveal);
    }

    void UpdateReveal()
    {
        // 둘 다 확인 키를 눌러야 다음으로
        for (int p = 0; p < 2; p++)
        {
            if (_revealReady[p] || !PlayerInputPoll.Poll(p).confirm) continue;
            _revealReady[p] = true;
            _uiRound.SetReady(_revealReady[0], _revealReady[1]);
            SoundManager.Instance.PlaySFX(SFXType.PickConfirm);
        }
        if (!_revealReady[0] || !_revealReady[1]) return;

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
        var result = UIManager.Instance.ShowHUDUI<UIResult>();
        UIJuice.ScreenIn(result);

        // 승자가 이번 매치에서 쓴 마지막 2코스트가 있으면: 가운데 컷인 → 끝나면 그 2성 정지 일러가 남는다
        var ult = _lastUltChar[winner];
        var showSprite = ult != null && ult.sprite != null ? ult.sprite : _lastPickSprite[winner];
        result.Play(winner, _match.Score[0], _match.Score[1], showSprite);

        if (ult != null && _cutin != null) _cutin.PlayCenter(ult.hand);
        // "끝났다" 느낌 — 라운드 브금 즉시 컷 후 승리 테마
        SoundManager.Instance.StopBGM();
        SoundManager.Instance.RestoreBGMDuck(0f);
        SoundManager.Instance.SetPhase(GamePhase.Result);
        SoundManager.Instance.PlaySFX(SFXType.MatchWin);
    }

    void UpdateResult()
    {
        if (PlayerInputPoll.AnyConfirm()) GoTitle();
    }

    // ── 공통 ─────────────────────────────────────────────

    /// <summary>타이머 마지막 2초 — 브금 덕킹으로 틱 SFX에 공간 내주기. 매초 틱 SFX도 여기서.</summary>
    void UpdateTimerDuck()
    {
        int sec = Mathf.CeilToInt(Mathf.Max(0f, _timer));
        if (sec != _lastTickSec)
        {
            _lastTickSec = sec;
            SoundManager.Instance.PlaySFX(SFXType.TimerTick, sec <= 2 ? 1.3f : 1f); // 임박하면 높은 틱
        }
        if (_timer <= 2f && !_bgmDucked)
        {
            _bgmDucked = true;
            SoundManager.Instance.DuckBGM(0.35f, 0.2f);
        }
    }

    void ClearTimerDuck()
    {
        if (!_bgmDucked) return;
        _bgmDucked = false;
        SoundManager.Instance.RestoreBGMDuck();
    }

    void HideAll()
    {
        UIManager.Instance.HideHUDUI<UITitle>();
        UIManager.Instance.HideHUDUI<UIDraft>();
        UIManager.Instance.HideHUDUI<UIRound>();
        UIManager.Instance.HideHUDUI<UIResult>();
    }
}
