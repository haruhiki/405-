using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;

public class MusicSelectUI : MonoBehaviour
{
    [Header("ステージ・ボタンリスト（3個または5個を上から順に登録）")]
    [SerializeField] private List<StageDataSO> stageList;
    [SerializeField] private List<MusicSelectButton> buttonList;

    [Header("右側プレビュー表示")]
    [SerializeField] private Image jacketImage;
    [SerializeField] private TextMeshProUGUI titleText;
    [SerializeField] private TextMeshProUGUI artistOrDescText;

    [Header("レイアウト・アニメーション設定（参考画像風）")]
    [Tooltip("ボタン同士の縦の間隔(px)")]
    [SerializeField] private float itemVerticalSpacing = 95f;
    [Tooltip("中央の選択中ボタンだけ少し右へせり出す量(px)")]
    [SerializeField] private float centerHighlightOffsetX = 35f;
    [Tooltip("基準となるX座標")]
    [SerializeField] private float basePosX = 0f;
    [Tooltip("基準となるY座標")]
    [SerializeField] private float basePosY = 0f;
    [Tooltip("スライドアニメーション時間(秒)")]
    [SerializeField] private float slideDuration = 0.22f;

    [Header("バナー配色")]
    [SerializeField] private Color centerBannerColor = new Color(1f, 0.98f, 0.88f, 1f);
    [SerializeField] private Color normalBannerColor = new Color(0.85f, 0.85f, 0.88f, 1f);

    private int _currentIndex = 0;

    private void Start()
    {
        // DOTweenの初期化保証
        DOTween.Init();
        RefreshUI(0);
    }

    private void Update()
    {
        if (stageList == null || stageList.Count == 0) return;

        // キーボード上下矢印キーやマウスホイールでも快適にスクロール
        if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W) || Input.mouseScrollDelta.y > 0.1f)
        {
            OnClickUp();
        }
        else if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S) || Input.mouseScrollDelta.y < -0.1f)
        {
            OnClickDown();
        }
    }

    /// <summary>
    /// 上へ移動（前の曲へ）
    /// </summary>
    public void OnClickUp()
    {
        if (stageList == null || stageList.Count == 0) return;
        _currentIndex = (_currentIndex - 1 + stageList.Count) % stageList.Count;
        RefreshUI(-1); // 上から下へスライドする演出方向
    }

    /// <summary>
    /// 下へ移動（次の曲へ）
    /// </summary>
    public void OnClickDown()
    {
        if (stageList == null || stageList.Count == 0) return;
        _currentIndex = (_currentIndex + 1) % stageList.Count;
        RefreshUI(+1); // 下から上へスライドする演出方向
    }

    /// <summary>
    /// UI全体の更新とDOTweenアニメーション実行
    /// </summary>
    /// <param name="slideDirection">-1:上ボタン押下, +1:下ボタン押下, 0:初期表示</param>
    private void RefreshUI(int slideDirection)
    {
        if (stageList == null || stageList.Count == 0 || buttonList == null || buttonList.Count == 0) return;

        int centerSlot = buttonList.Count / 2; // 3個なら1、5個なら2が中央

        for (int i = 0; i < buttonList.Count; i++)
        {
            if (buttonList[i] == null) continue;

            int offsetFromCenter = i - centerSlot; // 例: -2, -1, 0, +1, +2
            int targetStageIndex = (_currentIndex + offsetFromCenter + stageList.Count * 10) % stageList.Count;
            bool isCenter = (i == centerSlot);

            // 目標座標の計算（上ほどYが高く、中央だけ右へ少しせり出す）
            float targetY = basePosY - (offsetFromCenter * itemVerticalSpacing);
            float targetX = basePosX + (isCenter ? centerHighlightOffsetX : 0f);
            Vector2 targetPos = new Vector2(targetX, targetY);

            // スライド開始時のズレ量（1スロット分ずれた位置から滑り込ませる）
            Vector2 startOffset = new Vector2(0f, -slideDirection * itemVerticalSpacing * 0.85f);

            // 中央のボタンを一番手前（最前面）に描画する
            if (isCenter)
            {
                buttonList[i].transform.SetAsLastSibling();
            }

            buttonList[i].AnimateToSlot(
                stageList[targetStageIndex],
                isCenter,
                targetPos,
                startOffset,
                slideDirection == 0 ? 0.01f : slideDuration,
                centerBannerColor,
                normalBannerColor
            );
        }

        // 中央の曲情報を右側のジャケット＆詳細へ反映
        StageDataSO currentData = stageList[_currentIndex];
        if (StageFlowManager.Instance != null)
        {
            StageFlowManager.Instance.SelectStage(currentData);
        }

        // ジャケット画像のクロスフェード＋軽いズーム演出
        if (jacketImage != null)
        {
            jacketImage.DOKill();
            jacketImage.transform.DOKill();

            jacketImage.DOFade(0f, 0.1f).SetUpdate(true).OnComplete(() =>
            {
                jacketImage.sprite = currentData.backgroundSprite;
                jacketImage.color = new Color(1f, 1f, 1f, 0f);
                jacketImage.transform.localScale = Vector3.one * 0.95f;

                jacketImage.DOFade(1f, 0.18f).SetUpdate(true);
                jacketImage.transform.DOScale(1.0f, 0.22f).SetEase(Ease.OutQuad).SetUpdate(true);
            });
        }

        if (titleText != null) titleText.text = currentData.DisplayName;
        if (artistOrDescText != null) artistOrDescText.text = currentData.description;
    }
}