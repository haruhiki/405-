using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;
using TMPro;

public class MusicSelectButton : MonoBehaviour
{
    [Header("UIパーツ参照（未設定なら自動取得）")]
    [SerializeField] private TextMeshProUGUI titleLabel;
    [SerializeField] private TextMeshProUGUI levelLabel; // 任意：バナー内の難易度表示用
    [SerializeField] private Image backgroundImage;
    [SerializeField] private Image miniJacketImage;
    [SerializeField] private Sprite defaultJacketSprite; // ジャケット未設定時のダミー画像
    [SerializeField] private GameObject detailPanel;     // 任意：中央選択時のみ開く詳細パネル

    private Button _button;
    private StageSelectionButton _stageSelection;
    private RectTransform _rectTransform;
    private CanvasGroup _canvasGroup;

    private MusicSelectUI _ownerUI;
    private int _slotOffsetFromCenter = 0;
    private bool _isCenter = false;

    private void Awake()
    {
        _button = GetComponent<Button>();
        _stageSelection = GetComponent<StageSelectionButton>();
        _rectTransform = GetComponent<RectTransform>();
        _canvasGroup = GetComponent<CanvasGroup>();

        if (titleLabel == null) titleLabel = GetComponentInChildren<TextMeshProUGUI>();
        if (backgroundImage == null) backgroundImage = GetComponent<Image>();

        if (_button != null)
        {
            _button.onClick.RemoveAllListeners();
            _button.onClick.AddListener(OnButtonClicked);
        }
    }

    public void BindOwner(MusicSelectUI owner, int offsetFromCenter)
    {
        _ownerUI = owner;
        _slotOffsetFromCenter = offsetFromCenter;
    }

    private void OnButtonClicked()
    {
        if (_isCenter)
        {
            // 中央の選択中バナーをクリックした場合はゲーム開始
            if (_stageSelection != null) _stageSelection.SelectAndStart();
        }
        else if (_ownerUI != null)
        {
            // 上下のバナーをクリックした場合はその位置までスクロール
            _ownerUI.MoveBySteps(_slotOffsetFromCenter);
        }
    }

    public void MoveRealObjectToSlot(
        StageDataSO data,
        bool isCenter,
        int offsetFromCenter,
        Vector2 targetAnchoredPos,
        bool wrappedAround,
        int moveDir,
        float spacing,
        float duration,
        float delay,
        Color centerColor,
        Color normalColor)
    {
        if (data == null) return;
        _isCenter = isCenter;
        _slotOffsetFromCenter = offsetFromCenter;

        if (_stageSelection != null) _stageSelection.SetStage(data);
        if (_button != null) _button.interactable = true;

        // 曲名・難易度・ミニジャケットの更新
        if (titleLabel != null)
        {
            titleLabel.text = data.DisplayName;
            titleLabel.color = isCenter ? new Color(0.18f, 0.14f, 0.05f) : Color.white;
        }
        if (levelLabel != null)
        {
            levelLabel.text = $"Lv.{data.difficultyLevel}";
        }
        if (miniJacketImage != null)
        {
            Sprite targetSprite = data.DisplayJacket != null ? data.DisplayJacket : defaultJacketSprite;
            miniJacketImage.sprite = targetSprite;
            miniJacketImage.enabled = (targetSprite != null);
        }
        if (detailPanel != null)
        {
            detailPanel.SetActive(isCenter);
        }

        // 進行中のTweenを停止して競合防止
        _rectTransform.DOKill();
        transform.DOKill();
        if (backgroundImage != null) backgroundImage.DOKill();
        if (_canvasGroup != null) _canvasGroup.DOKill();

        // 端をまたいでワープする1枚だけ、反対側の外(1スロット分先)から入場させる
        if (wrappedAround && moveDir != 0)
        {
            _rectTransform.anchoredPosition = targetAnchoredPos + new Vector2(0f, -moveDir * spacing);
        }

        // 1. 位置移動（今いる現在地から目標スロットへ滑らかにスライド）
        _rectTransform.DOAnchorPos(targetAnchoredPos, duration)
            .SetDelay(delay)
            .SetEase(Ease.OutQuart)
            .SetUpdate(true);

        // 2. スケール変化（中央に入る瞬間は弾むように大きく、外れるバナーは縮小）
        Vector3 targetScale = isCenter ? new Vector3(1.10f, 1.10f, 1f) : new Vector3(0.88f, 0.88f, 1f);
        transform.DOScale(targetScale, duration)
            .SetDelay(delay)
            .SetEase(isCenter ? Ease.OutBack : Ease.OutCubic)
            .SetUpdate(true);

        // 3. 背景色変化
        if (backgroundImage != null)
        {
            backgroundImage.DOColor(isCenter ? centerColor : normalColor, duration)
                .SetDelay(delay)
                .SetUpdate(true);
        }

        // 4. 透明度変化（中央はくっきり、遠いほど薄く）
        if (_canvasGroup != null)
        {
            float targetAlpha = isCenter ? 1.0f : (Mathf.Abs(offsetFromCenter) == 1 ? 0.72f : 0.42f);
            _canvasGroup.DOFade(targetAlpha, duration)
                .SetDelay(delay)
                .SetUpdate(true);
        }
    }
}