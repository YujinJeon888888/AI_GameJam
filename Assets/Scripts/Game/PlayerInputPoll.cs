using UnityEngine.InputSystem;

/// <summary>공유 키보드 2P 폴링. P0=WASD+LShift, P1=방향키+Enter. 전부 wasPressedThisFrame(리핏 없음).</summary>
public static class PlayerInputPoll
{
    public struct Nav
    {
        public int dx, dy;
        public bool confirm;
    }

    public static Nav Poll(int player)
    {
        var kb = Keyboard.current;
        if (kb == null) return default; // WebGL 캔버스 포커스 전

        if (player == 0)
        {
            return new Nav
            {
                dx = (kb.dKey.wasPressedThisFrame ? 1 : 0) - (kb.aKey.wasPressedThisFrame ? 1 : 0),
                dy = (kb.sKey.wasPressedThisFrame ? 1 : 0) - (kb.wKey.wasPressedThisFrame ? 1 : 0),
                confirm = kb.leftShiftKey.wasPressedThisFrame,
            };
        }
        return new Nav
        {
            dx = (kb.rightArrowKey.wasPressedThisFrame ? 1 : 0) - (kb.leftArrowKey.wasPressedThisFrame ? 1 : 0),
            dy = (kb.downArrowKey.wasPressedThisFrame ? 1 : 0) - (kb.upArrowKey.wasPressedThisFrame ? 1 : 0),
            confirm = kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame,
        };
    }

    public static bool AnyConfirm() => Poll(0).confirm || Poll(1).confirm;

    /// <summary>타이틀 시작 키 — Space 포함 (피그마: "Press Space to start").</summary>
    public static bool StartPressed()
    {
        var kb = Keyboard.current;
        return AnyConfirm() || (kb != null && kb.spaceKey.wasPressedThisFrame);
    }

    /// <summary>라운드 블라인드 픽 핫키. 1P=1~5, 2P=N/M/,/./슬래시. 없으면 -1.</summary>
    public static int SlotPressed(int player)
    {
        var kb = Keyboard.current;
        if (kb == null) return -1;

        if (player == 0)
        {
            if (kb.digit1Key.wasPressedThisFrame) return 0;
            if (kb.digit2Key.wasPressedThisFrame) return 1;
            if (kb.digit3Key.wasPressedThisFrame) return 2;
            if (kb.digit4Key.wasPressedThisFrame) return 3;
            if (kb.digit5Key.wasPressedThisFrame) return 4;
            return -1;
        }
        // 디자인 표기 순서: M N < > /
        if (kb.mKey.wasPressedThisFrame) return 0;
        if (kb.nKey.wasPressedThisFrame) return 1;
        if (kb.commaKey.wasPressedThisFrame) return 2;
        if (kb.periodKey.wasPressedThisFrame) return 3;
        if (kb.slashKey.wasPressedThisFrame) return 4;
        return -1;
    }
}
