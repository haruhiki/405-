using UnityEngine;

public class NotesCon : MonoBehaviour
{
    private NoteDate.Notes myData;
    private float baseMoveDuration;
    private float moveDuration;
    private float startTime;
    private Vector3 spawnPos;
    private bool isInitialized = false;
    private Vector3 targetWorldPos;
    private float endTime;
    private bool isEndTimeSet = false;

    [Header("ロングノーツ向き調整")]
    [Tooltip("オンにすると、ロングの帯(trailObject)をレーンの進行方向の真後ろへ自動回転させます")]
    [SerializeField] private bool alignTrailToLaneDirection = true;

    [Header("Rush ノーツ用の中央基準設定")]
    [SerializeField] private Transform leftTargetTransform;
    [SerializeField] private Transform rightTargetTransform;

    [Header("Rushノーツの停止位置調整")]
    [SerializeField] private float rushStopThreshold = 0.88f;

    [Header("ミス判定時のダメージ量")]
    [SerializeField] private float misstakeDamage = 10f;

    [SerializeField] private Transform trailObject;
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private SpriteRenderer trailRenderer;
    [SerializeField] private SpriteRenderer headRend, TailRend;

    private Color originalSpriteColor = Color.white;
    private Color originalTrailColor = Color.white;
    private Color originalHeadColor = Color.white;
    private Color originalTailColor = Color.white;

    private float notesSpeed = 5.0f;
    private bool isHolding = false;
    private bool _isDestroyed = false;

    private int currentRushCount = 0;
    private bool hasStartedHolding = false;

    public bool IsRushReady { get; private set; } = false;
    private bool isRushLeaving = false;
    private float rushWaitStartTime = 0f;
    private Vector3 rushStopPos;

    private void Start()
    {
        if (spriteRenderer == null) { spriteRenderer = GetComponent<SpriteRenderer>(); }
        if (trailRenderer == null && trailObject != null)
        {
            trailRenderer = trailObject.GetComponentInChildren<SpriteRenderer>();
        }
        CaptureOriginalColors();
    }

    private void CaptureOriginalColors()
    {
        if (spriteRenderer != null) originalSpriteColor = spriteRenderer.color;
        if (trailRenderer != null) originalTrailColor = trailRenderer.color;
        if (headRend != null) originalHeadColor = headRend.color;
        if (TailRend != null) originalTailColor = TailRend.color;
    }

    public void Init(NoteDate.Notes data, float duration, Vector3 realTarget)
    {
        myData = data;
        baseMoveDuration = duration;
        moveDuration = duration;
        isHolding = false;
        _isDestroyed = false;
        currentRushCount = 0;
        hasStartedHolding = false;
        IsRushReady = false;
        isRushLeaving = false;
        CaptureOriginalColors();

        targetWorldPos = realTarget;
        spawnPos = transform.position;

        if (myData.noteType == NoteDate.NotesType.Rush)
        {
            if (leftTargetTransform != null && rightTargetTransform != null)
            {
                Vector3 centerTarget = (leftTargetTransform.position + rightTargetTransform.position) * 0.5f;
                targetWorldPos = centerTarget;
                spawnPos = new Vector3(centerTarget.x, transform.position.y, transform.position.z);
                transform.position = spawnPos;
            }
        }

        // ロングノーツの帯(trailObject)のローカルY軸が「判定位置 -> 出現位置(後ろ)」を向くよう回転
        if (myData.noteType == NoteDate.NotesType.Long_Start && alignTrailToLaneDirection)
        {
            Vector3 backDir = (spawnPos - targetWorldPos).normalized;
            if (backDir.sqrMagnitude > 0.001f)
            {
                if (trailObject != null)
                {
                    trailObject.rotation = Quaternion.FromToRotation(Vector3.up, backDir);
                }
                else
                {
                    transform.rotation = Quaternion.FromToRotation(Vector3.up, backDir);
                }
            }
        }

        startTime = myData.targetTime - moveDuration;
        rushStopPos = Vector3.Lerp(spawnPos, targetWorldPos, rushStopThreshold);

        float distance = Vector3.Distance(spawnPos, targetWorldPos);
        notesSpeed = duration > 0f ? distance / duration : 5.0f;
        isInitialized = true;

        if (myData.noteType != NoteDate.NotesType.Long_Start)
        {
            endTime = myData.targetTime;
            isEndTimeSet = true;
        }
        else if (myData.Length > 0f)
        {
            SetEndTime(myData.targetTime + myData.Length);
        }
    }

    /// <summary>
    /// インゲーム中のスライダー操作からノーツ速度倍率をリアルタイム更新する
    /// </summary>
    public void SetNoteSpeedMultiplier(float multiplier)
    {
        if (!isInitialized || multiplier <= 0.01f || baseMoveDuration <= 0f) return;

        moveDuration = baseMoveDuration / multiplier;
        startTime = myData.targetTime - moveDuration;
        rushStopPos = Vector3.Lerp(spawnPos, targetWorldPos, rushStopThreshold);

        float distance = Vector3.Distance(spawnPos, targetWorldPos);
        notesSpeed = moveDuration > 0f ? distance / moveDuration : 5.0f;

        if (myData.noteType == NoteDate.NotesType.Long_Start && isEndTimeSet)
        {
            float longDuration = endTime - myData.targetTime;
            SetTrailHeight(longDuration * notesSpeed);
        }
    }

    void Update()
    {
        if (!isInitialized || AudioManager.Instance == null || _isDestroyed) return;

        float currentTime = AudioManager.Instance.GetCurrentTime();

        // --- Rushノーツの特殊移動処理 ---
        if (myData.noteType == NoteDate.NotesType.Rush)
        {
            if (!IsRushReady && !isRushLeaving)
            {
                float progress = (currentTime - startTime) / (moveDuration * rushStopThreshold);
                progress = Mathf.Clamp01(progress);
                transform.position = Vector3.Lerp(spawnPos, rushStopPos, progress);

                if (progress >= 1.0f)
                {
                    IsRushReady = true;
                    rushWaitStartTime = currentTime;
                }
            }
            else if (IsRushReady && !isRushLeaving)
            {
                transform.position = rushStopPos;

                if (currentTime > rushWaitStartTime + 3.0f)
                {
                    IsRushReady = false;
                    isRushLeaving = true;
                    startTime = currentTime;
                }
            }
            else if (isRushLeaving)
            {
                float leaveProgress = (currentTime - startTime) / (moveDuration * (1.0f - rushStopThreshold));
                transform.position = Vector3.LerpUnclamped(rushStopPos, targetWorldPos, leaveProgress);

                if (leaveProgress >= 1.3f)
                {
                    OnMiss();
                }
            }
            return;
        }

        // --- ロングノーツの移動 ---
        if (myData.noteType == NoteDate.NotesType.Long_Start && isEndTimeSet)
        {
            float totalLongDuration = endTime - myData.targetTime;

            if (isHolding)
            {
                transform.position = targetWorldPos;
                float remainingTime = endTime - currentTime;
                SetTrailHeight(remainingTime > 0 ? remainingTime * notesSpeed : 0f);

                if (remainingTime <= 0) OnHit();
            }
            else
            {
                float progress = (currentTime - startTime) / moveDuration;
                transform.position = Vector3.LerpUnclamped(spawnPos, targetWorldPos, progress);
                SetTrailHeight(totalLongDuration * notesSpeed);
            }

            if (currentTime > endTime + 0.5f) OnMiss();
        }
        else
        {
            // --- Short / Both / Flick_Up / Flick_Down / Damage の移動 ---
            float progress = (currentTime - startTime) / moveDuration;
            transform.position = Vector3.LerpUnclamped(spawnPos, targetWorldPos, progress);

            if (myData.noteType == NoteDate.NotesType.Damage)
            {
                if (currentTime > myData.targetTime + 0.25f) OnHit();
            }
            else
            {
                if (currentTime > myData.targetTime + 0.35f) OnMiss();
            }
        }
    }

    public float GetTargetTime() => myData.targetTime;
    public float GetEndTime() => endTime;
    public int GetLane() => myData.lane;
    public NoteDate.NotesType GetNoteType() => myData.noteType;

    public void AddRushCount() => currentRushCount++;
    public int GetRushCount() => currentRushCount;

    public void OnHit()
    {
        if (_isDestroyed) return;
        _isDestroyed = true;

        // ▼ 追加：ダメージノーツ以外なら、自身の見た目をコピーして敵へ弾として飛ばす
        if (myData.noteType != NoteDate.NotesType.Damage && NoteBulletManager.Instance != null)
        {
            SpriteRenderer sr = spriteRenderer != null ? spriteRenderer : headRend;
            if (sr != null && sr.sprite != null)
            {
                NoteBulletManager.Instance.SpawnNoteBullet(
                    transform.position,
                    sr.sprite,
                    originalSpriteColor,
                    transform.localScale
                );
            }
        }

        HideAllRenderers();
        Destroy(this.gameObject);
    }

    public void OnMiss(bool applyDamageAndResetCombo = true)
    {
        if (_isDestroyed) return;
        _isDestroyed = true;

        if (applyDamageAndResetCombo)
        {
            if (GameSystem1.Instance != null)
            {
                GameSystem1.Instance.ApplyDamageToCharacter(misstakeDamage);
            }
            if (ScoreManager.Instance != null)
            {
                ScoreManager.Instance.OnMiss();
            }
            if (JudgeImageDisplay.Instance != null)
            {
                JudgeImageDisplay.Instance.ShowJudge(JudgeImageDisplay.JudgeType.Miss);
            }
        }

        HideAllRenderers();
        Destroy(this.gameObject);
    }

    private void HideAllRenderers()
    {
        if (spriteRenderer != null) spriteRenderer.enabled = false;
        if (trailRenderer != null) trailRenderer.enabled = false;
        if (headRend != null) headRend.enabled = false;
        if (TailRend != null) TailRend.enabled = false;
    }

    public void SetEndTime(float time)
    {
        endTime = time;
        isEndTimeSet = true;
        float longDuration = endTime - myData.targetTime;
        SetTrailHeight(longDuration * notesSpeed);
    }

    private void SetTrailHeight(float height)
    {
        if (trailObject == null) return;
        Vector3 localScale = trailObject.localScale;
        localScale.y = Mathf.Max(0f, height);
        trailObject.localScale = localScale;
    }

    public void SetHoldVisual(bool holding)
    {
        if (holding) hasStartedHolding = true;
        isHolding = holding;
        if (spriteRenderer != null) spriteRenderer.color = holding ? new Color(1f, 0.92f, 0.016f, 0.6f) : originalSpriteColor;
        if (trailRenderer != null) trailRenderer.color = holding ? new Color(1f, 0.92f, 0.016f, 0.6f) : originalTrailColor;
        if (headRend != null) headRend.color = holding ? new Color(1f, 0.92f, 0.016f, 0.6f) : originalHeadColor;
        if (TailRend != null) TailRend.color = holding ? new Color(1f, 0.92f, 0.016f, 0.6f) : originalTailColor;
    }
}