using UnityEngine;
using UnityEngine.InputSystem;

public class InputHandller : MonoBehaviour
{
    public Define _defineSO;
    [Header("5レーンの判定円 (Element 0: Lane1 ? Element 4: Lane5)")]
    public Transform[] targetCircles = new Transform[5];

    [Header("フリック検知設定")]
    [SerializeField] private float mouseFlickSpeedThreshold = 25f;

    private void Update()
    {
        if (_defineSO == null || Keyboard.current == null) return;

        // 1. 毎フレームの最初に入力フラグをリセット
        _defineSO.isInputDetected = false;
        _defineSO.isInputHold = false;
        _defineSO.isInputRush = false;
        _defineSO.isFlickDetected = false;

        int laneIdx = _defineSO.CurrentLaneIndex;
        Vector3 currentCirclePos = (targetCircles != null && laneIdx < targetCircles.Length && targetCircles[laneIdx] != null)
            ? targetCircles[laneIdx].position
            : Vector3.zero;

        if (Camera.main != null)
        {
            _defineSO.inputScreenPos = Camera.main.WorldToScreenPoint(currentCirclePos);
        }

        // 2. タップ・ホールド入力 (Spaceキー または マウス左ボタン)
        var spaceKey = Keyboard.current.spaceKey;
        var mouseLeft = Mouse.current != null ? Mouse.current.leftButton : null;

        bool pressed = spaceKey.wasPressedThisFrame || (mouseLeft != null && mouseLeft.wasPressedThisFrame);
        bool held = spaceKey.isPressed || (mouseLeft != null && mouseLeft.isPressed);
        bool released = spaceKey.wasReleasedThisFrame || (mouseLeft != null && mouseLeft.wasReleasedThisFrame);

        _defineSO.isSpaceKey = held;
        if (pressed) _defineSO.isInputDetected = true;
        if (held) _defineSO.isInputHold = true;
        if (released) _defineSO.isInputRush = true;

        // 3. フリック入力 (Shiftキー / 右矢印キー / マウスの素早い移動)
        bool keyFlick = Keyboard.current.leftShiftKey.wasPressedThisFrame ||
                        Keyboard.current.rightShiftKey.wasPressedThisFrame ||
                        Keyboard.current.rightArrowKey.wasPressedThisFrame;

        bool mouseFlick = false;
        if (Mouse.current != null)
        {
            Vector2 delta = Mouse.current.delta.ReadValue();
            if (delta.magnitude >= mouseFlickSpeedThreshold)
            {
                mouseFlick = true;
            }
        }

        if (keyFlick || mouseFlick)
        {
            _defineSO.isFlickDetected = true;
        }

        // 4. 矢印キー状態の同期
        CheckArrowKeyInput();
    }

    public void CheckArrowKeyInput()
    {
        if (_defineSO == null || Keyboard.current == null) return;

        _defineSO.isUpArrowKey = Keyboard.current.upArrowKey.isPressed;
        _defineSO.isDownArrowKey = Keyboard.current.downArrowKey.isPressed;
        _defineSO.isLeftArrowKey = Keyboard.current.leftArrowKey.isPressed;
        _defineSO.isRightArrowKey = Keyboard.current.rightArrowKey.isPressed;
    }
}