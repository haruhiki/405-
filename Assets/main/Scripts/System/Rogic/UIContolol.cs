using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;

public class UIContolol : MonoBehaviour
{
    private bool isUIEnabled = false;

    [Header("参照")]
    [SerializeField] private GameObject _uiObject;
    [SerializeField] private AudioManager _audioManager;
    [SerializeField] private Define _defineSO;
    [SerializeField] private SceneManage _sceneManage;
    [SerializeField] private StageFlowManager _stageFlowManager;

    [System.Serializable]
    public struct SliderSettings
    {
        public float minValue;
        public float maxValue;
        public float defaultValue;
    }

    [SerializeField] private SliderSettings _noteSpeedSliderSettings = new SliderSettings
    {
        minValue = 0.5f,
        maxValue = 2.0f,
        defaultValue = 1.0f
    };

    [Header("UI用ボタン/スライダー")]
    [SerializeField] private Button _retryButton;
    [SerializeField] private Button _button;
    [SerializeField] private Button _button2;
    [SerializeField] private Slider _bgmSlider;
    [SerializeField] private Slider _seSlider;
    [SerializeField] private Slider _noteSpeedSlider;

    [Header("数値表示テキスト（任意）")]
    [SerializeField] private TextMeshProUGUI _bgmValueText;
    [SerializeField] private TextMeshProUGUI _seValueText;
    [SerializeField] private TextMeshProUGUI _speedValueText;

    private float _currentNoteSpeedMultiplier = 1.0f;
    public float CurrentNoteSpeedMultiplier => _currentNoteSpeedMultiplier;
    public GameObject GetUIPanel() => _uiObject;

    private void Awake()
    {
        isUIEnabled = false;
        if (_uiObject != null) _uiObject.SetActive(false);
    }

    private void OnEnable()
    {
        if (PauseManager.Instance != null)
        {
            PauseManager.Instance.OnPaused += HandlePaused;
            PauseManager.Instance.OnResumed += HandleResumed;
        }
    }

    private void OnDisable()
    {
        if (PauseManager.Instance != null)
        {
            PauseManager.Instance.OnPaused -= HandlePaused;
            PauseManager.Instance.OnResumed -= HandleResumed;
        }
    }

    private void Start()
    {
        if (_audioManager == null) _audioManager = AudioManager.Instance;
        if (_stageFlowManager == null) _stageFlowManager = StageFlowManager.Instance;

        // Start時点でPauseManagerが生成済みの場合に備えて再購読
        if (PauseManager.Instance != null)
        {
            PauseManager.Instance.OnPaused -= HandlePaused;
            PauseManager.Instance.OnResumed -= HandleResumed;
            PauseManager.Instance.OnPaused += HandlePaused;
            PauseManager.Instance.OnResumed += HandleResumed;
        }

        isUIEnabled = PauseManager.Instance != null && PauseManager.IsPaused;
        if (_uiObject != null) _uiObject.SetActive(isUIEnabled);

        if (_retryButton != null) _retryButton.onClick.AddListener(RetryStage);
        if (_button != null) _button.onClick.AddListener(ReturnToScene);
        if (_button2 != null) _button2.onClick.AddListener(ExitGame);

        SliderDefoSet();

        if (_bgmSlider != null && _audioManager != null)
        {
            _bgmSlider.minValue = 0f;
            _bgmSlider.maxValue = 1f;
            float savedBgm = PlayerPrefs.GetFloat("BGM_VOLUME", _audioManager.GetBGMVolume());
            _bgmSlider.SetValueWithoutNotify(savedBgm);
            OnBGMVolumeChanged(savedBgm);
            _bgmSlider.onValueChanged.AddListener(OnBGMVolumeChanged);
        }

        if (_seSlider != null && _audioManager != null)
        {
            _seSlider.minValue = 0f;
            _seSlider.maxValue = 1f;
            float savedSe = PlayerPrefs.GetFloat("SE_VOLUME", _audioManager.GetSEVolume());
            _seSlider.SetValueWithoutNotify(savedSe);
            OnSEVolumeChanged(savedSe);
            _seSlider.onValueChanged.AddListener(OnSEVolumeChanged);
        }
    }

    private void OnDestroy()
    {
        if (_retryButton != null) _retryButton.onClick.RemoveListener(RetryStage);
        if (_button != null) _button.onClick.RemoveListener(ReturnToScene);
        if (_button2 != null) _button2.onClick.RemoveListener(ExitGame);
        if (_noteSpeedSlider != null) _noteSpeedSlider.onValueChanged.RemoveListener(AdjustNoteSpeed);
        if (_bgmSlider != null) _bgmSlider.onValueChanged.RemoveListener(OnBGMVolumeChanged);
        if (_seSlider != null) _seSlider.onValueChanged.RemoveListener(OnSEVolumeChanged);
    }

    private void HandlePaused()
    {
        isUIEnabled = true;
        if (_uiObject != null)
        {
            // 親階層が非アクティブでも確実に表示されるようCanvasまで有効化
            if (!_uiObject.transform.root.gameObject.activeSelf)
                _uiObject.transform.root.gameObject.SetActive(true);
            _uiObject.SetActive(true);
        }
    }

    private void HandleResumed()
    {
        isUIEnabled = false;
        if (_uiObject != null) _uiObject.SetActive(false);
    }

    private void Update()
    {
        // PauseManagerが存在しないシーンのみ単独でEsc処理を行う
        if (PauseManager.Instance != null) return;

        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            ToggleUI();
        }
    }

    public void ToggleUI()
    {
        if (_uiObject == null) return;

        isUIEnabled = !_uiObject.activeSelf;
        _uiObject.SetActive(isUIEnabled);

        if (_audioManager == null) return;

        if (isUIEnabled)
        {
            _audioManager.BGMPause();
            Time.timeScale = 0f;
        }
        else
        {
            _audioManager.BGMauPause();
            Time.timeScale = 1f;
        }
    }

    public bool IsUIEnabled() => isUIEnabled;

    private void OnBGMVolumeChanged(float value)
    {
        if (_audioManager != null) _audioManager.SetBGMVolume(value);
        PlayerPrefs.SetFloat("BGM_VOLUME", value);
        if (_bgmValueText != null) _bgmValueText.text = $"{Mathf.RoundToInt(value * 100)}%";
    }

    private void OnSEVolumeChanged(float value)
    {
        if (_audioManager != null) _audioManager.SetSEVolume(value);
        PlayerPrefs.SetFloat("SE_VOLUME", value);
        if (_seValueText != null) _seValueText.text = $"{Mathf.RoundToInt(value * 100)}%";
    }

    public float GetBGMVolume() => _audioManager != null ? _audioManager.GetBGMVolume() : 1.0f;
    public float GetMasterVolume() => _audioManager != null ? _audioManager.GetSEVolume() : 1.0f;

    public void RetryStage()
    {
        Time.timeScale = 1f;
        isUIEnabled = false;
        if (_uiObject != null) _uiObject.SetActive(false);

        if (_defineSO != null)
        {
            _defineSO.isEndGame = false;
            _defineSO.isInGame = true;
        }

        if (_audioManager != null) _audioManager.BGMStop();

        if (_stageFlowManager != null && _stageFlowManager.SelectedStage != null)
        {
            _stageFlowManager.StartSelectedStage();
        }
        else
        {
            SceneTransitionManager.TransitionTo(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
        }
    }

    public void ReturnToScene()
    {
        Time.timeScale = 1f;
        isUIEnabled = false;
        if (_uiObject != null) _uiObject.SetActive(false);

        if (_defineSO != null)
        {
            _defineSO.isEndGame = true;
            _defineSO.isInGame = false;
        }

        if (_audioManager != null) _audioManager.BGMStop();

        if (_stageFlowManager != null)
        {
            _stageFlowManager.ReturnToSelectScene();
        }
        else if (_sceneManage != null)
        {
            _sceneManage.SceneChange(1);
        }
    }

    public void ExitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void AdjustNoteSpeed(float multiplier)
    {
        _currentNoteSpeedMultiplier = Mathf.Clamp(multiplier, 0.25f, 4.0f);
        PlayerPrefs.SetFloat("NOTE_SPEED_MULT", _currentNoteSpeedMultiplier);

        if (_defineSO != null) _defineSO.userNoteSpeedMultiplier = _currentNoteSpeedMultiplier;
        if (_speedValueText != null) _speedValueText.text = $"{_currentNoteSpeedMultiplier:F2}x";

        NotesCon[] allNotes = FindObjectsByType<NotesCon>(FindObjectsSortMode.None);
        foreach (NotesCon note in allNotes)
        {
            if (note != null) note.SetNoteSpeedMultiplier(_currentNoteSpeedMultiplier);
        }
    }

    private void SliderDefoSet()
    {
        float defaultVal = _noteSpeedSliderSettings.defaultValue > 0.01f ? _noteSpeedSliderSettings.defaultValue : 1.0f;
        float savedMult = PlayerPrefs.GetFloat("NOTE_SPEED_MULT", defaultVal);
        if (savedMult <= 0.01f) savedMult = defaultVal;

        if (_noteSpeedSlider != null)
        {
            _noteSpeedSlider.minValue = _noteSpeedSliderSettings.minValue > 0f ? _noteSpeedSliderSettings.minValue : 0.5f;
            _noteSpeedSlider.maxValue = _noteSpeedSliderSettings.maxValue > 0f ? _noteSpeedSliderSettings.maxValue : 2.0f;
            _noteSpeedSlider.SetValueWithoutNotify(savedMult);
            _noteSpeedSlider.onValueChanged.AddListener(AdjustNoteSpeed);
        }

        AdjustNoteSpeed(savedMult);
    }
}