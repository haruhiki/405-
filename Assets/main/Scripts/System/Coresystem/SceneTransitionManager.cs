using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using DG.Tweening;

public class SceneTransitionManager : MonoBehaviour
{
    public static SceneTransitionManager Instance { get; private set; }

    [Header("トランジション幕設定（未設定なら自動生成します）")]
    [SerializeField] private RectTransform wipePanel;
    [SerializeField] private Color wipeColor = new Color(0.08f, 0.09f, 0.14f, 1f);
    [SerializeField] private float slideInDuration = 0.35f;
    [SerializeField] private float slideOutDuration = 0.35f;

    private bool _isTransitioning = false;
    private float _screenWidth = 2600f;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        EnsureWipePanel();
    }

    private void EnsureWipePanel()
    {
        if (wipePanel != null) return;

        GameObject canvasObj = new GameObject("TransitionCanvas");
        canvasObj.transform.SetParent(transform);
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 9999;

        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        GameObject panelObj = new GameObject("RightFlowWipePanel");
        panelObj.transform.SetParent(canvasObj.transform, false);

        Image img = panelObj.AddComponent<Image>();
        img.color = wipeColor;
        img.raycastTarget = true;

        wipePanel = panelObj.GetComponent<RectTransform>();
        wipePanel.anchorMin = new Vector2(0.5f, 0.5f);
        wipePanel.anchorMax = new Vector2(0.5f, 0.5f);
        wipePanel.pivot = new Vector2(0.5f, 0.5f);
        wipePanel.sizeDelta = new Vector2(2600f, 1600f);
        wipePanel.localRotation = Quaternion.Euler(0f, 0f, -12f);

        _screenWidth = 2600f;
        wipePanel.anchoredPosition = new Vector2(-_screenWidth, 0f);
        wipePanel.gameObject.SetActive(false);
    }

    public static void TransitionTo(string sceneName)
    {
        GetOrCreateInstance().LoadSceneWithSlide(sceneName);
    }

    public static void TransitionTo(int sceneIndex)
    {
        GetOrCreateInstance().LoadSceneWithSlide(sceneIndex);
    }

    private static SceneTransitionManager GetOrCreateInstance()
    {
        if (Instance != null) return Instance;
        var go = new GameObject("SceneTransitionManager");
        return go.AddComponent<SceneTransitionManager>();
    }

    public void LoadSceneWithSlide(string sceneName)
    {
        if (_isTransitioning) return;
        StartCoroutine(TransitionRoutine(sceneName, -1));
    }

    public void LoadSceneWithSlide(int sceneIndex)
    {
        if (_isTransitioning) return;
        StartCoroutine(TransitionRoutine(null, sceneIndex));
    }

    private IEnumerator TransitionRoutine(string sceneName, int sceneIndex)
    {
        _isTransitioning = true;
        EnsureWipePanel();

        wipePanel.gameObject.SetActive(true);
        wipePanel.DOKill();

        // 1. 左端から中央へ（右方向に向かって）画面を覆う
        wipePanel.anchoredPosition = new Vector2(-_screenWidth, 0f);
        yield return wipePanel.DOAnchorPosX(0f, slideInDuration)
            .SetEase(Ease.OutQuart)
            .SetUpdate(true)
            .WaitForCompletion();

        Time.timeScale = 1f;

        // 2. シーン読み込み
        AsyncOperation op = !string.IsNullOrEmpty(sceneName)
            ? SceneManager.LoadSceneAsync(sceneName)
            : SceneManager.LoadSceneAsync(sceneIndex);

        while (op != null && !op.isDone)
        {
            yield return null;
        }

        // 3. 中央から右端へ抜けていく
        yield return wipePanel.DOAnchorPosX(_screenWidth, slideOutDuration)
            .SetEase(Ease.InQuart)
            .SetUpdate(true)
            .WaitForCompletion();

        wipePanel.gameObject.SetActive(false);
        _isTransitioning = false;
    }
}