using System;
using UnityEngine;

[CreateAssetMenu(fileName = "Define", menuName = "Scriptable Objects/Define")]
public class Define : ScriptableObject
{
    public enum SceneState
    {
        Title,    //0
        Load,     //1
        Select,   //2
        Game,     //3
        Result,   //4
    }

    public enum LaneTyoe
    {
        Lane1 = 1,
        Lane2 = 2,
        Lane3 = 3,
        Lane4 = 4,
        Lane5 = 5,
    };

    // レーンタイプの初期値を設定 (中央: Lane3)
    public LaneTyoe laneType = LaneTyoe.Lane3;

    // 0?4の配列インデックス変換プロパティ (Lane1=0 ... Lane5=4)
    public int CurrentLaneIndex => Mathf.Clamp((int)laneType - 1, 0, 4);

    [Header("ゲームロジック管理用")]
    public bool isInGame;
    public bool isSlideAnim;
    public bool isEndGame;

    [Header("プレイヤー設定（ノーツスピード倍率）")]
    [Range(0.25f, 4.0f)]
    public float userNoteSpeedMultiplier = 1.0f;

    [Header("操作検知用")]
    public bool isInputDetected; // 押した瞬間 (Tap)
    public bool isInputHold;     // 押している間 (Hold)
    public bool isInputRush;     // 離した瞬間 (Release)
    public bool isFlickDetected; // フリック検知 (Flick)

    public bool isRightKey;
    public bool isLeftKey;

    [Header("操作検知-> 改善案_1ver")]
    public bool isSpaceKey;       // 通常タップ
    public bool isLeftArrowKey;   // 左矢印キー
    public bool isRightArrowKey;  // 右矢印キー
    public bool isUpArrowKey;     // 上矢印キー
    public bool isDownArrowKey;   // 下矢印キー

    public Vector2 inputScreenPos;

    [Header("共通参照")]
    public CharactorSO charactorSO;

    [Header("SE設定")]
    public string seCategory = "SE_SoundTap";
    public SESound.SEDATA inputSE = SESound.SEDATA.Tap;
    public SESound.SEDATA shortHitSE = SESound.SEDATA.Tap;
    public SESound.SEDATA longHitSE = SESound.SEDATA.character;
    public SESound.SEDATA rushHitSE = SESound.SEDATA.Tap;
    public SESound.SEDATA flickHitSE = SESound.SEDATA.Tap;
    public SESound.SEDATA missSE = SESound.SEDATA.System;

    [Header("操作検知時のアクション")]
    public Action TouchActionEvect;

    public event Action RightKeyEvent;
    public event Action LeftKeyEvent;
    public event Action<LaneTyoe> OnLaneChanged; // 5レーン移動通知イベント

    public event Action<SceneState> gameState;

    public void CallGameStateEvent(SceneState state) { gameState?.Invoke(state); }
    public void CallTouchEvent() { TouchActionEvect?.Invoke(); }

    [Header("レーン移動フリック判定用")]
    public int previousLaneIndex = 2; // 移動直前のレーン (0?4)
    public int lastMoveDirection = 0; // 移動方向 (-1:上へ移動, +1:下へ移動, 0:なし)
    public float lastMoveTime = -10f; // 最後にレーン移動した時刻

    public void SetLane(LaneTyoe newLane, int moveDir = 0)
    {
        int clamped = Mathf.Clamp((int)newLane, (int)LaneTyoe.Lane1, (int)LaneTyoe.Lane5);
        LaneTyoe target = (LaneTyoe)clamped;
        if (laneType != target)
        {
            previousLaneIndex = CurrentLaneIndex;
            laneType = target;
            if (moveDir != 0)
            {
                lastMoveDirection = moveDir;
                lastMoveTime = Time.time;
            }
            OnLaneChanged?.Invoke(laneType);
        }
    }

    public void ConsumeFlickMove()
    {
        lastMoveDirection = 0;
        lastMoveTime = -10f;
    }

    public void Reset()
    {
        laneType = LaneTyoe.Lane3;
        isInputDetected = false;
        isInputHold = false;
        isInputRush = false;
        isFlickDetected = false;
        isEndGame = false;
        isInGame = false;
        isSlideAnim = false;
        isRightKey = false;
        isLeftKey = false;
        isSpaceKey = false;
        inputScreenPos = Vector2.zero;
    }

    public void SetInput(Vector2 pos, bool down, bool stay, bool up)
    {
        inputScreenPos = pos;
        isInputDetected = down;
        isInputHold = stay;
        isInputRush = up;

        CallTouchEvent();
    }

    public void SetInputKey(bool rightHeld, bool leftHeld, bool rightPressed = false, bool leftPressed = false)
    {
        isRightKey = rightHeld;
        isLeftKey = leftHeld;

        if (leftPressed) { LeftKeyEvent?.Invoke(); }
        if (rightPressed) { RightKeyEvent?.Invoke(); }
    }

    public bool HasInput => isInputDetected || isInputHold || isInputRush || isFlickDetected;

    public void PlayInputSE()
    {
        if (AudioManager.Instance == null) return;
        AudioManager.Instance.PlaySE(seCategory, inputSE);
    }

    public void PlayNoteSE(NoteDate.NotesType noteType, bool hit)
    {
        if (AudioManager.Instance == null) return;

        if (!hit)
        {
            AudioManager.Instance.PlaySE(seCategory, missSE);
            return;
        }

        switch (noteType)
        {
            case NoteDate.NotesType.Short:
            case NoteDate.NotesType.Both:
            case NoteDate.NotesType.Flick:
            case NoteDate.NotesType.Flick_Up:
            case NoteDate.NotesType.Flick_Down:
                // フリック時も通常ノーツと同じヒットSEを鳴らす
                AudioManager.Instance.PlaySE(seCategory, shortHitSE);
                break;
            case NoteDate.NotesType.Long_Start:
                AudioManager.Instance.PlaySE(seCategory, longHitSE);
                break;
            case NoteDate.NotesType.Rush:
                AudioManager.Instance.PlaySE(seCategory, rushHitSE);
                break;
            default:
                AudioManager.Instance.PlaySE(seCategory, shortHitSE);
                break;
        }
    }
}