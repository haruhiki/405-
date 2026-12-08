using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;

public class ResultManager : MonoBehaviour
{
    [Header("リザルトUI（ヒエラルキー上で常にActiveにしておく）")]
    [SerializeField] private GameObject resultRootObject;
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

    private void Awake()
    {
        if (resultRootObject != null)
        {
            resultRootObject.SetActive(true);
        }
    }

    private void Start()
    {
        Time.timeScale = 1f;

        if (resultRootObject != null)
        {
            resultRootObject.SetActive(true);
        }

        if (retryButton != null)
        {
            retryButton.onClick.RemoveListener(RetryStage);
            retryButton.onClick.AddListener(RetryStage);
        }

        if (selectButton != null)
        {
            selectButton.onClick.RemoveListener(BackToSelect);
            selectButton.onClick.AddListener(BackToSelect);
        }

        RefreshResult();
    }

    private void OnDestroy()
    {
        if (retryButton != null)
        {
            retryButton.onClick.RemoveListener(RetryStage);
        }

        if (selectButton != null)
        {
            selectButton.onClick.RemoveListener(BackToSelect);
        }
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
        
        if (resultRootObject != null)
        {
            resultRootObject.SetActive(true);
        }
        

        StageFlowManager flow = stageFlowManager != null ? stageFlowManager : StageFlowManager.Instance;
        if (flow == null || flow.LastResult == null)
        {
            if (titleText != null) titleText.text = "RESULT";
            if (resultText != null) resultText.text = "Stage Result";
            if (hpText != null) hpText.text = "HP: 100%";
        }
        else
        {
            StageResultData result = flow.LastResult;
            if (titleText != null) titleText.text = result.isClear ? "CLEAR" : "GAME OVER";
            if (resultText != null) resultText.text = result.stage != null ? result.stage.DisplayMusicTitle : "Stage";
            if (hpText != null) hpText.text = $"HP: {(int)(result.hpRatio * 100f)}%";
        }

        if (ScoreManager.Instance != null)
        {
            if (scoreText != null) scoreText.text = $"SCORE: {ScoreManager.Instance.TotalScore:N0}";
            if (comboText != null) comboText.text = $"MAX COMBO: {ScoreManager.Instance.MaxCombo}";
        }
    }

    public void RetryStage()
    {
        if (_isTransitioning) return;
        _isTransitioning = true;

        StageFlowManager flow = stageFlowManager != null ? stageFlowManager : StageFlowManager.Instance;
        if (flow != null)
        {
            flow.StartSelectedStage();
        }
    }

    public void BackToSelect()
    {
        if (_isTransitioning) return;
        _isTransitioning = true;

        StageFlowManager flow = stageFlowManager != null ? stageFlowManager : StageFlowManager.Instance;
        if (flow != null)
        {
            flow.ReturnToSelectScene();
        }
    }
}