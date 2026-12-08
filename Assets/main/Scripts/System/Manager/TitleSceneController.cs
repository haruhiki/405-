using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class TitleSceneController : MonoBehaviour
{
    [SerializeField] private string selectSceneName = "MusicSelect";
    [SerializeField] private Button startButton;

    private bool _hasTriggered = false;

    private void Start()
    {
        Time.timeScale = 1f;
        if (startButton != null) startButton.onClick.AddListener(GoToSelectScene);
    }

    private void OnDestroy()
    {
        if (startButton != null) startButton.onClick.RemoveListener(GoToSelectScene);
    }

    private void Update()
    {
        if (!_hasTriggered && Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            GoToSelectScene();
        }
    }

    public void GoToSelectScene()
    {
        if (_hasTriggered) return;
        _hasTriggered = true;
        SceneTransitionManager.TransitionTo(selectSceneName);
    }
}