using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;

public class MusicSelectUI : MonoBehaviour
{
    [Header("ステージ・ボタンリスト（5個を上から順に登録）")]
    [SerializeField] private List<StageDataSO> stageList;
    [SerializeField] private List<MusicSelectButton> buttonList;

    [Header("右側プレビュー表示")]
    [SerializeField] private Image jacketImage;
    [SerializeField] private Sprite defaultJacketSprite;
    [SerializeField] private TextMeshProUGUI titleText;
    [SerializeField] private TextMeshProUGUI artistOrDescText;
    [SerializeField] private TextMeshProUGUI levelAndBpmText; // 任意：難易度・BPM表示用

    [Header("レイアウト・アニメーション設定")]
    [SerializeField] private float itemVerticalSpacing = 105f;
    [SerializeField] private float centerHighlightOffsetX = 55f;
    [SerializeField] private float basePosX = -20f;
    [SerializeField] private float basePosY = 0f;
    [SerializeField] private float slideDuration = 0.28f;
    [Tooltip("バナー同士の時間差(秒)。少し遅れて追従することで塊感を消します")]
    [SerializeField] private float waveDelayPerItem = 0.02f;

    [Header("バナー配色")]
    [SerializeField] private Color centerBannerColor = new Color(1f, 0.98f, 0.88f, 1f);
    [SerializeField] private Color normalBannerColor = new Color(0.82f, 0.82f, 0.86f, 1f);

    private int _currentIndex = 0;
    private int[] _buttonSlotIndices;

    private void Start()
    {
        DOTween.Init();
        if (buttonList != null && buttonList.Count > 0)
        {
            _buttonSlotIndices = new int[buttonList.Count];
            for (int i = 0; i < buttonList.Count; i++)
            {
                _buttonSlotIndices[i] = i;
            }
        }
        RefreshUI();
    }

    private void Update()
    {
        if (stageList == null || stageList.Count == 0) return;

        if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W) || Input.mouseScrollDelta.y > 0.1f)
        {
            OnClickUp();
        }
        else if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S) || Input.mouseScrollDelta.y < -0.1f)
        {
            OnClickDown();
        }
    }

    public void OnClickUp() => MoveBySteps(-1);
    public void OnClickDown() => MoveBySteps(+1);

    public void MoveBySteps(int steps)
    {
        if (stageList == null || stageList.Count == 0 || buttonList == null || buttonList.Count == 0) return;
        if (steps == 0) return;

        int dir = steps > 0 ? +1 : -1;
        int absSteps = Mathf.Abs(steps);

        for (int s = 0; s < absSteps; s++)
        {
            _currentIndex = (_currentIndex + dir + stageList.Count) % stageList.Count;
            RotateButtonSlots(dir);
        }
    }

    private void RotateButtonSlots(int dir)
    {
        int count = buttonList.Count;
        int centerSlot = count / 2;

        for (int b = 0; b < count; b++)
        {
            if (buttonList[b] == null) continue;

            int oldSlot = _buttonSlotIndices[b];
            int newSlot = (oldSlot - dir + count) % count;
            _buttonSlotIndices[b] = newSlot;

            bool wrappedAround = (dir > 0 && oldSlot == 0) || (dir < 0 && oldSlot == count - 1);
            int offsetFromCenter = newSlot - centerSlot;
            int targetStageIndex = (_currentIndex + offsetFromCenter + stageList.Count * 10) % stageList.Count;
            bool isCenter = (newSlot == centerSlot);

            buttonList[b].BindOwner(this, offsetFromCenter);

            float curveX = isCenter ? centerHighlightOffsetX : -Mathf.Abs(offsetFromCenter) * 14f;
            float targetY = basePosY - (offsetFromCenter * itemVerticalSpacing);
            float targetX = basePosX + curveX;
            Vector2 targetPos = new Vector2(targetX, targetY);

            if (isCenter)
            {
                buttonList[b].transform.SetAsLastSibling();
            }

            float delay = Mathf.Abs(offsetFromCenter) * waveDelayPerItem;

            buttonList[b].MoveRealObjectToSlot(
                stageList[targetStageIndex],
                isCenter,
                offsetFromCenter,
                targetPos,
                wrappedAround,
                dir,
                itemVerticalSpacing,
                slideDuration,
                delay,
                centerBannerColor,
                normalBannerColor
            );
        }

        UpdateRightPreview();
    }

    private void RefreshUI()
    {
        if (stageList == null || stageList.Count == 0 || buttonList == null || buttonList.Count == 0) return;

        int count = buttonList.Count;
        int centerSlot = count / 2;

        for (int b = 0; b < count; b++)
        {
            if (buttonList[b] == null) continue;

            int slot = _buttonSlotIndices[b];
            int offsetFromCenter = slot - centerSlot;
            int targetStageIndex = (_currentIndex + offsetFromCenter + stageList.Count * 10) % stageList.Count;
            bool isCenter = (slot == centerSlot);

            buttonList[b].BindOwner(this, offsetFromCenter);

            float curveX = isCenter ? centerHighlightOffsetX : -Mathf.Abs(offsetFromCenter) * 14f;
            float targetY = basePosY - (offsetFromCenter * itemVerticalSpacing);
            float targetX = basePosX + curveX;
            Vector2 targetPos = new Vector2(targetX, targetY);

            if (isCenter) buttonList[b].transform.SetAsLastSibling();

            buttonList[b].MoveRealObjectToSlot(
                stageList[targetStageIndex],
                isCenter,
                offsetFromCenter,
                targetPos,
                true,
                0,
                itemVerticalSpacing,
                0.01f,
                0f,
                centerBannerColor,
                normalBannerColor
            );
        }

        UpdateRightPreview();
    }

    private void UpdateRightPreview()
    {
        StageDataSO currentData = stageList[_currentIndex];
        if (StageFlowManager.Instance != null)
        {
            StageFlowManager.Instance.SelectStage(currentData);
        }

        if (jacketImage != null)
        {
            jacketImage.DOKill();
            jacketImage.transform.DOKill();

            jacketImage.DOFade(0f, 0.08f).SetUpdate(true).OnComplete(() =>
            {
                Sprite targetSprite = currentData.DisplayJacket != null ? currentData.DisplayJacket : defaultJacketSprite;
                jacketImage.sprite = targetSprite;
                jacketImage.color = new Color(1f, 1f, 1f, 0f);
                jacketImage.transform.localScale = Vector3.one * 0.92f;

                jacketImage.DOFade(1f, 0.18f).SetUpdate(true);
                jacketImage.transform.DOScale(1.0f, 0.24f).SetEase(Ease.OutBack).SetUpdate(true);
            });
        }

        if (titleText != null) titleText.text = currentData.DisplayName;

        if (artistOrDescText != null)
        {
            string artistPrefix = string.IsNullOrEmpty(currentData.artistName) ? "" : $"♪ {currentData.artistName}\n";
            artistOrDescText.text = artistPrefix + currentData.description;
        }

        if (levelAndBpmText != null)
        {
            levelAndBpmText.text = $"楽曲Lv {currentData.difficultyLevel}   /   BPM {currentData.bpm:0}";
        }
    }
}