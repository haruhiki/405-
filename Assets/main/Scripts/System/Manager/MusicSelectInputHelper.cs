using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

public class MusicSelectInputHelper : MonoBehaviour
{
    [Header("選曲画面のゲーム終了(Quit)ボタン")]
    [SerializeField] private Button quitButton;

    [Header("スペースキーで選択中の曲を決定")]
    [SerializeField] private bool enableSpaceKeyConfirm = true;

    private bool _isStarting = false;

    private void Start()
    {
        Time.timeScale = 1f;
        if (quitButton != null) quitButton.onClick.AddListener(QuitGame);
    }

    private void OnDestroy()
    {
        if (quitButton != null) quitButton.onClick.RemoveListener(QuitGame);
    }

    private void Update()
    {
        if (!enableSpaceKeyConfirm || _isStarting) return;

        if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            if (StageFlowManager.Instance != null && StageFlowManager.Instance.SelectedStage != null)
            {
                _isStarting = true;
                StageFlowManager.Instance.StartSelectedStage();
            }
        }
    }

    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}