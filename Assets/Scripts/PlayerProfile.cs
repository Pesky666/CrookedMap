using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public enum PlayerCharacter
{
    Bronch,
    Pip
}

public static class PlayerSlotInput
{
    public static Vector2 ReadMovement(int slot)
    {
#if ENABLE_INPUT_SYSTEM
        var keyboard = Keyboard.current;
        var keyboardInput = Vector2.zero;
        if (keyboard != null)
        {
            if (slot == 1)
            {
                keyboardInput.x = (keyboard.dKey.isPressed ? 1 : 0) - (keyboard.aKey.isPressed ? 1 : 0);
                keyboardInput.y = (keyboard.wKey.isPressed ? 1 : 0) - (keyboard.sKey.isPressed ? 1 : 0);
            }
            else
            {
                keyboardInput.x = (keyboard.rightArrowKey.isPressed ? 1 : 0) - (keyboard.leftArrowKey.isPressed ? 1 : 0);
                keyboardInput.y = (keyboard.upArrowKey.isPressed ? 1 : 0) - (keyboard.downArrowKey.isPressed ? 1 : 0);
            }
        }
        var gamepad = GetGamepad(slot);
        if (gamepad == null) return keyboardInput;
        var gamepadInput = gamepad.leftStick.ReadValue();
        var dpadInput = gamepad.dpad.ReadValue();
        if (dpadInput.sqrMagnitude > 0.01f) gamepadInput = dpadInput;
        return gamepadInput.sqrMagnitude > keyboardInput.sqrMagnitude ? gamepadInput : keyboardInput;
#else
        return slot == 1
            ? new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"))
            : Vector2.zero;
#endif
    }

    public static bool AttackPressed(int slot) => ReadAttack(slot, 0);
    public static bool AttackReleased(int slot) => ReadAttack(slot, 1);
    public static bool AttackHeld(int slot) => ReadAttack(slot, 2);

    public static bool InventoryTogglePressed(int slot)
    {
#if ENABLE_INPUT_SYSTEM
        var keyboard = Keyboard.current;
        var key = keyboard != null && (slot == 1 ? keyboard.rKey.wasPressedThisFrame : keyboard.enterKey.wasPressedThisFrame);
        var gamepad = GetGamepad(slot);
        return key || (gamepad != null && gamepad.buttonNorth.wasPressedThisFrame);
#else
        return slot == 1 && Input.GetKeyDown(KeyCode.I);
#endif
    }

    public static bool InventoryCancelPressed(int slot)
    {
#if ENABLE_INPUT_SYSTEM
        var keyboard = Keyboard.current;
        var key = keyboard != null && (slot == 1
            ? keyboard.qKey.isPressed
            : keyboard.slashKey.isPressed);
        var gamepad = GetGamepad(slot);
        return key || (gamepad != null && gamepad.buttonEast.wasPressedThisFrame);
#else
        return slot == 1 && Input.GetKeyDown(KeyCode.Q);
#endif
    }

    public static bool QuestTogglePressed(int slot)
    {
#if ENABLE_INPUT_SYSTEM
        var keyboard = Keyboard.current;
        var key = keyboard != null && (slot == 1
            ? keyboard.tabKey.wasPressedThisFrame
            : keyboard.backspaceKey.wasPressedThisFrame);
        var gamepad = GetGamepad(slot);
        return key || (gamepad != null && gamepad.buttonWest.wasPressedThisFrame);
#else
        return slot == 1 && Input.GetKeyDown(KeyCode.R);
#endif
    }

    public static bool PausePressed(int slot)
    {
#if ENABLE_INPUT_SYSTEM
        var keyboard = Keyboard.current;
        // Pause is global: Escape is deliberately reserved for Options rather than
        // being reused as either Player's back control.
        var key = keyboard != null && keyboard.escapeKey.wasPressedThisFrame;
        var gamepad = GetGamepad(slot);
        return key || (gamepad != null && gamepad.startButton.wasPressedThisFrame);
#else
        return Input.GetKeyDown(KeyCode.Escape);
#endif
    }

    public static bool RestartPressed(int slot)
    {
#if ENABLE_INPUT_SYSTEM
        var keyboard = Keyboard.current;
        var key = keyboard != null && keyboard.deleteKey.wasPressedThisFrame;
        var gamepad = GetGamepad(slot);
        return key || (gamepad != null && gamepad.buttonSouth.wasPressedThisFrame);
#else
        return Input.GetKeyDown(KeyCode.Delete);
#endif
    }

    public static bool InventoryLeftPressed(int slot)
    {
#if ENABLE_INPUT_SYSTEM
        var keyboard = Keyboard.current;
        var key = keyboard != null && (slot == 1
            ? keyboard.leftBracketKey.wasPressedThisFrame
            : keyboard.commaKey.wasPressedThisFrame);
        var gamepad = GetGamepad(slot);
        return key || (gamepad != null &&
            (gamepad.dpad.left.wasPressedThisFrame || gamepad.leftShoulder.wasPressedThisFrame));
#else
        return slot == 1 && Input.GetKeyDown(KeyCode.LeftBracket);
#endif
    }

    public static bool InventoryRightPressed(int slot)
    {
#if ENABLE_INPUT_SYSTEM
        var keyboard = Keyboard.current;
        var key = keyboard != null && (slot == 1
            ? keyboard.rightBracketKey.wasPressedThisFrame
            : keyboard.periodKey.wasPressedThisFrame);
        var gamepad = GetGamepad(slot);
        return key || (gamepad != null &&
            (gamepad.dpad.right.wasPressedThisFrame || gamepad.rightShoulder.wasPressedThisFrame));
#else
        return slot == 1 && Input.GetKeyDown(KeyCode.RightBracket);
#endif
    }

    public static bool HorizontalNavigationLeftPressed(int slot)
    {
#if ENABLE_INPUT_SYSTEM
        var keyboard = Keyboard.current;
        var key = keyboard != null && (slot == 1 ? keyboard.aKey.wasPressedThisFrame : keyboard.leftArrowKey.wasPressedThisFrame);
        var gamepad = GetGamepad(slot);
        return key || (gamepad != null && gamepad.dpad.left.wasPressedThisFrame);
#else
        return slot == 1 && Input.GetKeyDown(KeyCode.A);
#endif
    }

    public static bool HorizontalNavigationRightPressed(int slot)
    {
#if ENABLE_INPUT_SYSTEM
        var keyboard = Keyboard.current;
        var key = keyboard != null && (slot == 1 ? keyboard.dKey.wasPressedThisFrame : keyboard.rightArrowKey.wasPressedThisFrame);
        var gamepad = GetGamepad(slot);
        return key || (gamepad != null && gamepad.dpad.right.wasPressedThisFrame);
#else
        return slot == 1 && Input.GetKeyDown(KeyCode.D);
#endif
    }

    private static bool ReadAttack(int slot, int phase)
    {
#if ENABLE_INPUT_SYSTEM
        var keyboard = Keyboard.current;
        var keyboardControl = keyboard == null ? null : slot == 1 ? keyboard.eKey : keyboard.rightShiftKey;
        var gamepad = GetGamepad(slot);
        return phase switch
        {
            0 => (keyboardControl != null && keyboardControl.wasPressedThisFrame) ||
                 (gamepad != null && gamepad.buttonSouth.wasPressedThisFrame),
            1 => (keyboardControl != null && keyboardControl.wasReleasedThisFrame) ||
                 (gamepad != null && gamepad.buttonSouth.wasReleasedThisFrame),
            _ => (keyboardControl != null && keyboardControl.isPressed) ||
                 (gamepad != null && gamepad.buttonSouth.isPressed)
        };
#else
        if (slot != 1) return false;
        return phase == 0 ? Input.GetKeyDown(KeyCode.E)
            : phase == 1 ? Input.GetKeyUp(KeyCode.E)
            : Input.GetKey(KeyCode.E);
#endif
    }

#if ENABLE_INPUT_SYSTEM
    private static Gamepad GetGamepad(int slot)
    {
        var index = slot - 1;
        return index >= 0 && index < Gamepad.all.Count ? Gamepad.all[index] : null;
    }
#endif
}
