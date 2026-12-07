using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;

public class ResultManager : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private TextMeshProUGUI titleText;
    [SerializeField] private TextMeshProUGUI resultText;
    [SerializeField] private TextMeshProUGUI hpText;
    [SerializeField] private TextMeshProUGUI scoreText;
    [SerializeField] private TextMeshProUGUI comboText;
    [SerializeField] private Button retryButton;
    [SerializeField] private Button selectButton;

    [Header("References")]
    [SerializeField] private StageFlowManager stageFlowManager;

    private bool _isTransitioning = false;

    private void Start()
    {
        Time.timeScale = 1f;

        // 親のCanvasが非アクティブ・カメラ未設定・Alpha=0 になっていないか強制チェック
        Canvas parentCanvas = GetComponentInParent<Canvas>(true);
        if (parentCanvas != null)
        {
            parentCanvas.gameObject.SetActive(true);
            if (parentCanvas.renderMode == RenderMode.ScreenSpaceCamera && parentCanvas.worldCamera == null)
            {
                parentCanvas.worldCamera = Camera.main;
            }
        }

        CanvasGroup cg = GetComponentInParent<CanvasGroup>(true);
        if (cg != null)
        {
            cg.alpha = 1f;
            cg.interactable = true;
            cg.blocksRaycasts = true;
        }

        if (retryButton != null) retryButton.onClick.AddListener(RetryStage);
        if (selectButton != null) selectButton.onClick.AddListener(BackToSelect);

        RefreshResult();
    }

    private void OnDestroy()
    {
        if (retryButton != null) retryButton.onClick.RemoveListener(RetryStage);
        if (selectButton != null) selectButton.onClick.RemoveListener(BackToSelect);
    }

    private void Update()
    {
        if (_isTransitioning) return;

        if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            BackToSelect();
        }
    }

    public void RefreshResult()
    {
        // テキストオブジェクト自体が非アクティブなら強制ON
        ActivateText(titleText);
        ActivateText(resultText);
        ActivateText(hpText);
        ActivateText(scoreText);
        ActivateText(comboText);

        StageFlowManager flow = stageFlowManager != null ? stageFlowManager : StageFlowManager.Instance;
        Debug.Log($"[ResultManager] RefreshResult実行: flow={(flow != null)}, LastResult={(flow != null && flow.LastResult != null)}");

        if (flow == null || flow.LastResult == null)
        {
            if (titleText != null) titleText.text = "RESULT";
            if (resultText != null) resultText.text = "No result data.";
            if (hpText != null) hpText.text = "HP: 0%";
            return;
        }

        StageResultData result = flow.LastResult;
        if (titleText != null) titleText.text = result.isClear ? "CLEAR" : "GAME OVER";
        if (resultText != null) resultText.text = result.stage != null ? result.stage.DisplayMusicTitle : "Stage";
        if (hpText != null) hpText.text = $"HP: {(int)(result.hpRatio * 100f)}%";

        if (ScoreManager.Instance != null)
        {
            if (scoreText != null) scoreText.text = $"SCORE: {ScoreManager.Instance.TotalScore:N0}";
            if (comboText != null) comboText.text = $"MAX COMBO: {ScoreManager.Instance.MaxCombo}";
        }
    }

    private void ActivateText(TextMeshProUGUI tmp)
    {
        if (tmp == null) return;
        tmp.gameObject.SetActive(true);
        Color c = tmp.color;
        if (c.a <= 0.01f)
        {
            c.a = 1f;
            tmp.color = c;
        }
    }

    private void RetryStage()
    {
        if (_isTransitioning) return;
        _isTransitioning = true;

        StageFlowManager flow = stageFlowManager != null ? stageFlowManager : StageFlowManager.Instance;
        if (flow != null) flow.StartSelectedStage();
    }

    private void BackToSelect()
    {
        if (_isTransitioning) return;
        _isTransitioning = true;

        StageFlowManager flow = stageFlowManager != null ? stageFlowManager : StageFlowManager.Instance;
        if (flow != null) flow.ReturnToSelectScene();
    }
}