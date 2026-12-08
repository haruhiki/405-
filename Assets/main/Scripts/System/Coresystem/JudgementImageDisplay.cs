using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class JudgeImageDisplay : MonoBehaviour
{
    public static JudgeImageDisplay Instance { get; private set; }

    public enum JudgeType
    {
        Perfect,
        Great,
        Bad,
        Miss
    }

    [Header("判定表示用UI Image")]
    [SerializeField] private Image judgeImage;

    [Header("判定ごとの画像 (Sprite)")]
    [SerializeField] private Sprite perfectSprite;
    [SerializeField] private Sprite greatSprite;
    [SerializeField] private Sprite badSprite;
    [SerializeField] private Sprite missSprite;

    [Header("表示アニメーション設定")]
    [SerializeField] private float displayDuration = 0.45f;
    [SerializeField] private float popStartScale = 1.3f;
    [SerializeField] private float popEndScale = 1.0f;
    [SerializeField] private float popDuration = 0.08f;

    private Coroutine _displayCoroutine;
    private RectTransform _rectTransform;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else if (Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        if (judgeImage != null)
        {
            _rectTransform = judgeImage.GetComponent<RectTransform>();
            judgeImage.gameObject.SetActive(false);
        }
    }

    public void ShowJudge(JudgeType judge)
    {
        if (judgeImage == null) return;

        Sprite targetSprite = GetSprite(judge);
        if (targetSprite == null) return;

        judgeImage.sprite = targetSprite;
        judgeImage.SetNativeSize();

        if (_displayCoroutine != null)
        {
            StopCoroutine(_displayCoroutine);
        }
        _displayCoroutine = StartCoroutine(AnimateJudgeRoutine());
    }

    public void ShowJudge(string judgeName)
    {
        if (string.IsNullOrEmpty(judgeName)) return;

        switch (judgeName.Trim().ToLower())
        {
            case "perfect":
                ShowJudge(JudgeType.Perfect);
                break;
            case "great":
                ShowJudge(JudgeType.Great);
                break;
            case "bad":
            case "good":
                ShowJudge(JudgeType.Bad);
                break;
            case "miss":
                ShowJudge(JudgeType.Miss);
                break;
        }
    }

    private Sprite GetSprite(JudgeType judge)
    {
        switch (judge)
        {
            case JudgeType.Perfect: return perfectSprite;
            case JudgeType.Great:   return greatSprite;
            case JudgeType.Bad:     return badSprite;
            case JudgeType.Miss:    return missSprite;
            default:                return null;
        }
    }

    private IEnumerator AnimateJudgeRoutine()
    {
        judgeImage.gameObject.SetActive(true);

        Color c = judgeImage.color;
        c.a = 1f;
        judgeImage.color = c;

        if (_rectTransform != null)
        {
            _rectTransform.localScale = Vector3.one * popStartScale;
        }

        float elapsed = 0f;

        while (elapsed < popDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / popDuration);
            if (_rectTransform != null)
            {
                float s = Mathf.Lerp(popStartScale, popEndScale, t);
                _rectTransform.localScale = Vector3.one * s;
            }
            yield return null;
        }

        if (_rectTransform != null)
        {
            _rectTransform.localScale = Vector3.one * popEndScale;
        }

        float remain = Mathf.Max(0.05f, displayDuration - popDuration);
        float fadeStart = remain * 0.5f;
        float fadeTimer = 0f;

        while (fadeTimer < remain)
        {
            fadeTimer += Time.deltaTime;
            if (fadeTimer > fadeStart)
            {
                float fadeT = Mathf.Clamp01((fadeTimer - fadeStart) / (remain - fadeStart));
                c.a = 1f - fadeT;
                judgeImage.color = c;
            }
            yield return null;
        }

        judgeImage.gameObject.SetActive(false);
        _displayCoroutine = null;
    }
}