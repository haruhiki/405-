using UnityEngine;

public class Judge : MonoBehaviour
{
    [Header("判定ウィンドウ設定 (秒)")]
    [SerializeField] private float perfectWindow = 0.05f;
    [SerializeField] private float greatWindow = 0.12f;
    [SerializeField] private float badWindow = 0.20f;
    [SerializeField] private float flickWindow = 0.18f;
    [SerializeField] private float flickMoveGrace = 0.18f;
    [SerializeField] private float damageHitWindow = 0.06f;
    [SerializeField] private float misstakeDamage = 10.0f;
    [SerializeField] private float longStartGrace = 0.18f;

    [Tooltip("Rushノーツを消すのに必要な連打回数")]
    [SerializeField] private int requiredRushHits = 5;

    [Header("参照")]
    [SerializeField] private Define _defineSO;
    [SerializeField] private Charactor _charactor;

    private bool isLongPress;
    private NotesCon currentLongNote;
    private bool isLoopSEPlaying = false;

    private void LateUpdate()
    {
        if (PauseManager.Instance != null && PauseManager.IsPaused) return;
        if (_defineSO == null) return;

        float currentTime = AudioManager.Instance != null ? AudioManager.Instance.GetCurrentTime() : 0f;
        int playerLane = _defineSO.CurrentLaneIndex; // 0〜4

        // 1. ダメージノーツの自動通過チェック
        ProcessDamageNotes(currentTime, playerLane);

        // 2. レーン移動フリックノーツの判定（直近 flickMoveGrace 秒以内のレーン移動を有効とする）
        if (_defineSO.lastMoveDirection != 0 && (Time.time - _defineSO.lastMoveTime) <= flickMoveGrace)
        {
            ProcessLaneMoveFlickNotes(currentTime, _defineSO.previousLaneIndex, playerLane, _defineSO.lastMoveDirection);
        }

        if (isLongPress && currentLongNote == null)
        {
            ResetLongPressState();
            return;
        }

        bool isDetected = _defineSO.isInputDetected;
        bool isHold = _defineSO.isInputHold;

        if (isLongPress && currentLongNote != null && currentLongNote.GetLane() != playerLane)
        {
            isHold = false;
        }

        // 3. Rushノーツの最優先判定処理
        if (isDetected)
        {
            NotesCon rushNote = GetActiveRushNote();
            if (rushNote != null)
            {
                ProcessRushHit(rushNote);
                return;
            }
        }

        // 4. プレイヤーがいるレーンの通常・同時押し・ロングノーツ判定
        NotesCon targetNote = isLongPress ? currentLongNote : GetNearestNoteInLane(playerLane, currentTime);
        if (targetNote == null)
        {
            if (isLoopSEPlaying) StopLongPressSE();
            return;
        }

        float timeDiff = Mathf.Abs(targetNote.GetTargetTime() - currentTime);

        switch (targetNote.GetNoteType())
        {
            case NoteDate.NotesType.Short:
                if (isDetected) ProcessShortHit(targetNote, timeDiff);
                break;

            case NoteDate.NotesType.Both:
                if (isDetected && timeDiff <= greatWindow)
                {
                    ProcessBothHit(targetNote, timeDiff);
                }
                break;

            case NoteDate.NotesType.Long_Start:
                ProcessLongHit(targetNote, currentTime, isDetected, isHold, playerLane);
                break;
        }
    }

    private void ProcessLaneMoveFlickNotes(float currentTime, int fromLane, int toLane, int moveDir)
    {
        NotesCon[] notes = FindObjectsByType<NotesCon>(FindObjectsSortMode.None);
        NotesCon bestFlick = null;
        float minDiff = flickWindow;

        foreach (var n in notes)
        {
            if (n == null || !n.enabled) continue;
            NoteDate.NotesType type = n.GetNoteType();
            if (!NoteDate.IsFlickType(type)) continue;

            int requiredDir = NoteDate.GetFlickDirection(type);
            if (requiredDir != 0 && requiredDir != moveDir) continue;

            int startLane = n.GetLane();
            int endLane = Mathf.Clamp(startLane + (requiredDir != 0 ? requiredDir : moveDir), 0, 4);

            // またいでいる2レーン（startLane -> endLane）を横断したか確認
            bool crossedTargetLanes = (fromLane == startLane && toLane == endLane);
            if (!crossedTargetLanes) continue;

            float diff = Mathf.Abs(n.GetTargetTime() - currentTime);
            if (diff <= minDiff)
            {
                minDiff = diff;
                bestFlick = n;
            }
        }

        if (bestFlick != null)
        {
            _defineSO.ConsumeFlickMove();
            JudgePass(bestFlick, minDiff);
        }
    }

    private void ProcessDamageNotes(float currentTime, int playerLane)
    {
        NotesCon[] notes = FindObjectsByType<NotesCon>(FindObjectsSortMode.None);
        foreach (var n in notes)
        {
            if (n == null || !n.enabled || n.GetNoteType() != NoteDate.NotesType.Damage) continue;

            float diff = currentTime - n.GetTargetTime();
            if (diff >= -damageHitWindow && diff <= damageHitWindow)
            {
                if (n.GetLane() == playerLane)
                {
                    HandleMissProcessing(n, Mathf.Abs(diff));
                }
                else
                {
                    n.OnHit();
                }
            }
        }
    }

    private NotesCon GetActiveRushNote()
    {
        NotesCon[] notes = FindObjectsByType<NotesCon>(FindObjectsSortMode.None);
        foreach (var n in notes)
        {
            if (n != null && n.enabled && n.GetNoteType() == NoteDate.NotesType.Rush && n.IsRushReady)
            {
                return n;
            }
        }
        return null;
    }

    private NotesCon GetNearestNoteInLane(int playerLane, float currentTime)
    {
        NotesCon[] notes = FindObjectsByType<NotesCon>(FindObjectsSortMode.None);
        NotesCon best = null;
        float minDiff = badWindow;

        foreach (var n in notes)
        {
            if (n == null || !n.enabled) continue;
            NoteDate.NotesType type = n.GetNoteType();
            if (type == NoteDate.NotesType.Rush || type == NoteDate.NotesType.Damage || NoteDate.IsFlickType(type)) continue;
            if (isLongPress && n == currentLongNote) continue;

            if (n.GetLane() != playerLane) continue;

            if (type == NoteDate.NotesType.Long_Start && currentTime >= n.GetTargetTime() - longStartGrace && currentTime <= n.GetEndTime())
            {
                return n;
            }

            float diff = Mathf.Abs(n.GetTargetTime() - currentTime);
            if (diff < minDiff)
            {
                minDiff = diff;
                best = n;
            }
        }
        return best;
    }

    private void ProcessShortHit(NotesCon note, float timeDiff)
    {
        if (timeDiff <= greatWindow)
        {
            JudgePass(note, timeDiff);
        }
        else
        {
            HandleMissProcessing(note, timeDiff);
        }
    }

    private void ProcessBothHit(NotesCon mainNote, float timeDiff)
    {
        float targetTime = mainNote.GetTargetTime();
        JudgePass(mainNote, timeDiff);

        NotesCon[] notes = FindObjectsByType<NotesCon>(FindObjectsSortMode.None);
        foreach (var n in notes)
        {
            if (n != null && n.enabled && n != mainNote && n.GetNoteType() == NoteDate.NotesType.Both)
            {
                if (Mathf.Abs(n.GetTargetTime() - targetTime) <= 0.03f)
                {
                    n.OnHit();
                }
            }
        }
    }

    private void ProcessLongHit(NotesCon note, float currentTime, bool isDetected, bool isHold, int playerLane)
    {
        bool isOnCorrectLane = (note.GetLane() == playerLane);

        if (!isLongPress)
        {
            if (isOnCorrectLane && isDetected && currentTime >= note.GetTargetTime() - longStartGrace && currentTime <= note.GetEndTime())
            {
                BeginLongPress(note);
            }
            return;
        }

        note.SetHoldVisual(isOnCorrectLane && isHold);

        if (isOnCorrectLane && isHold && !isLoopSEPlaying)
        {
            PlayLongPressSE();
        }

        if (currentTime >= note.GetEndTime() - greatWindow)
        {
            FinishLongPress(note, currentTime);
            return;
        }

        if (!isOnCorrectLane || !isHold)
        {
            Debug.Log("<color=orange>[Judge] ホールドが途切れました（再ホールド受付中）</color>");
            StopLongPressSE();
            isLongPress = false;
            currentLongNote = null;
            note.SetHoldVisual(false);

            if (GameSystem1.Instance != null && GameSystem1.Instance.RuntimeCharaSO != null)
            {
                GameSystem1.Instance.ApplyDamageToCharacter(misstakeDamage * Time.deltaTime * 2f);
            }
        }
    }

    private void BeginLongPress(NotesCon note)
    {
        isLongPress = true;
        currentLongNote = note;
        note.SetHoldVisual(true);
        PlayLongPressSE();
    }

    private void FinishLongPress(NotesCon note, float currentTime)
    {
        if (note == null) return;
        float endDiff = Mathf.Abs(note.GetEndTime() - currentTime);

        if (endDiff <= greatWindow) JudgePass(note, endDiff);
        else HandleMissProcessing(note, endDiff);

        ResetLongPressState();
    }

    private void ResetLongPressState()
    {
        if (currentLongNote != null) currentLongNote.SetHoldVisual(false);
        StopLoopSE();
        isLongPress = false;
        currentLongNote = null;
    }

    private void ProcessRushHit(NotesCon note)
    {
        note.AddRushCount();
        _defineSO.PlayNoteSE(note.GetNoteType(), true);

        if (note.GetRushCount() >= requiredRushHits)
        {
            JudgePass(note, 0f);
        }
    }

    private void JudgePass(NotesCon targetNote, float calculateTimeDiff)
    {
        if (targetNote == null) return;
        _defineSO.PlayNoteSE(targetNote.GetNoteType(), true);
        targetNote.OnHit();

        if (ScoreManager.Instance != null)
        {
            string judgement = calculateTimeDiff <= perfectWindow ? "Perfect" : (calculateTimeDiff <= greatWindow ? "Great" : "Bad");
            int scoreAdd = ScoreManager.Instance.ScoreForJudgement(judgement);
            ScoreManager.Instance.AddHitScore(scoreAdd, targetNote.transform.position);
        }
    }

    private void HandleMissProcessing(NotesCon targetNote, float timeDiff)
    {
        if (targetNote == null) return;
        _defineSO.PlayNoteSE(targetNote.GetNoteType(), false);
        targetNote.OnMiss(false);

        if (GameSystem1.Instance != null && GameSystem1.Instance.RuntimeCharaSO != null)
        {
            GameSystem1.Instance.ApplyDamageToCharacter(misstakeDamage);
        }
        if (ScoreManager.Instance != null) ScoreManager.Instance.OnMiss();
    }

    private void PlayLongPressSE()
    {
        if (AudioManager.Instance != null && !isLoopSEPlaying)
        {
            AudioManager.Instance.PlayLoopSE(_defineSO.seCategory, _defineSO.longHitSE);
            isLoopSEPlaying = true;
        }
    }

    private void StopLongPressSE()
    {
        if (AudioManager.Instance != null && isLoopSEPlaying)
        {
            AudioManager.Instance.StopLoopSE();
            isLoopSEPlaying = false;
        }
    }

    private void StopLoopSE() => StopLongPressSE();
}