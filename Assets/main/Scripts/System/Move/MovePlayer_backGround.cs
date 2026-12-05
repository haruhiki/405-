using UnityEngine;
using UnityEngine.InputSystem;

public class MovePlayer_backGround : MonoBehaviour
{
    [SerializeField] private Define define;

    public Define.LaneTyoe currentlaneType;

    private void Start()
    {
        if (!define) { define = FindFirstObjectByType<Define>(); }

        currentlaneType = define != null ? define.laneType : Define.LaneTyoe.Lane3;
        if (define != null) define.SetLane(currentlaneType, 0);
    }

    private void HandleInput()
    {
        if (define == null) return;

        bool moveUp = false;
        bool moveDown = false;

        if (Keyboard.current != null)
        {
            moveUp = Keyboard.current.upArrowKey.wasPressedThisFrame || Keyboard.current.wKey.wasPressedThisFrame;
            moveDown = Keyboard.current.downArrowKey.wasPressedThisFrame || Keyboard.current.sKey.wasPressedThisFrame;
        }
        else
        {
            moveUp = Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W);
            moveDown = Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S);
        }

        if (moveUp && currentlaneType > Define.LaneTyoe.Lane1)
        {
            currentlaneType--;
            define.SetLane(currentlaneType, -1); // ã•ûŒü‚ÖˆÚ“® (-1)
        }
        else if (moveDown && currentlaneType < Define.LaneTyoe.Lane5)
        {
            currentlaneType++;
            define.SetLane(currentlaneType, +1); // ‰º•ûŒü‚ÖˆÚ“® (+1)
        }
    }

    private void Update()
    {
        HandleInput();
    }
}