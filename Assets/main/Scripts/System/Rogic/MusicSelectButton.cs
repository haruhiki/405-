using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;
using TMPro;

public class MusicSelectButton : MonoBehaviour
{
    [Header("UIパーツ参照（未設定なら自動取得）")]
    [SerializeField] private TextMeshProUGUI titleLabel;
    [SerializeField] private Image backgroundImage;
    [SerializeField] private Image miniJacketImage; // 左端のミニジャケット枠（任意）
    [SerializeField] private GameObject detailPanel;  // 中央選択時だけ開く詳細パネル（任意）

    private Button _button;
    private StageSelectionButton _stageSelection;
    private RectTransform _rectTransform;
    private CanvasGroup _canvasGroup;

    private void Awake()
    {
        _button = GetComponent<Button>();
        _stageSelection = GetComponent<StageSelectionButton>();
        _rectTransform = GetComponent<RectTransform>();
        _canvasGroup = GetComponent<CanvasGroup>();

        if (titleLabel == null) titleLabel = GetComponentInChildren<TextMeshProUGUI>();
        if (backgroundImage == null) backgroundImage = GetComponent<Image>();
    }

    /// <summary>
    /// データをセットし、目標座標・スケールへDOTweenで滑らかにアニメーションさせる
    /// </summary>
    public void AnimateToSlot(
        StageDataSO data,
        bool isCenter,
        Vector2 targetAnchoredPos,
        Vector2 startOffsetPos,
        float duration,
        Color centerColor,
        Color normalColor)
    {
        if (data == null) return;

        // 開始ボタンにステージデータをセット
        if (_stageSelection != null)
        {
            _stageSelection.SetStage(data);
        }
        else
        {
            var field = typeof(StageSelectionButton).GetField("stage",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (field != null) field.SetValue(_stageSelection, data);
        }

        if (_button != null) _button.interactable = isCenter;

        // テキストとミニジャケット更新
        if (titleLabel != null)
        {
            titleLabel.text = data.DisplayName;
            titleLabel.color = isCenter ? new Color(0.2f, 0.15f, 0.05f) : Color.white;
        }
        if (miniJacketImage != null && data.backgroundSprite != null)
        {
            miniJacketImage.sprite = data.backgroundSprite;
        }
        if (detailPanel != null)
        {
            detailPanel.SetActive(isCenter);
        }

        // 実行中のTweenをリセットして競合を防ぐ
        _rectTransform.DOKill();
        transform.DOKill();
        if (backgroundImage != null) backgroundImage.DOKill();
        if (_canvasGroup != null) _canvasGroup.DOKill();

        // 移動前のオフセット位置から目標位置へスライド
        _rectTransform.anchoredPosition = targetAnchoredPos + startOffsetPos;
        _rectTransform.DOAnchorPos(targetAnchoredPos, duration)
            .SetEase(Ease.OutCubic)
            .SetUpdate(true);

        // 中央は大きく(1.08倍)、上下は少し小さく(0.92倍)
        Vector3 targetScale = isCenter ? new Vector3(1.08f, 1.08f, 1f) : new Vector3(0.92f, 0.92f, 1f);
        transform.DOScale(targetScale, duration)
            .SetEase(Ease.OutBack)
            .SetUpdate(true);

        // 背景色（画像のように中央は明るい白?ゴールド枠、上下は落ち着いたグレー）
        if (backgroundImage != null)
        {
            backgroundImage.DOColor(isCenter ? centerColor : normalColor, duration)
                .SetUpdate(true);
        }

        // 透明度
        if (_canvasGroup != null)
        {
            _canvasGroup.DOFade(isCenter ? 1.0f : 0.65f, duration)
                .SetUpdate(true);
        }
    }
}