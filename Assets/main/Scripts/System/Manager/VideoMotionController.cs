using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Video;

[RequireComponent(typeof(VideoPlayer))]
public class VideoMotionController : MonoBehaviour
{
    [System.Serializable]
    public class MotionClipData
    {
        public string motionName;     // 例: "Idle", "Attack", "Damage"
        public VideoClip videoClip;   // MP4ファイルをドラッグ＆ドロップ
        public bool isLoop = true;    // 待機モーションならtrue、攻撃など1回きりならfalse
    }

    [Header("RenderTexture（出力先）")]
    [SerializeField] private RenderTexture targetRenderTexture;

    [Header("MP4モーション一覧")]
    [SerializeField] private List<MotionClipData> motions = new List<MotionClipData>();

    [Header("初期再生モーション名")]
    [SerializeField] private string defaultMotionName = "Idle";

    private VideoPlayer _videoPlayer;
    private Dictionary<string, MotionClipData> _motionDict = new Dictionary<string, MotionClipData>();
    private string _currentMotionName = "";

    private void Awake()
    {
        _videoPlayer = GetComponent<VideoPlayer>();
        _videoPlayer.playOnAwake = false;
        _videoPlayer.renderMode = VideoRenderMode.RenderTexture;
        _videoPlayer.targetTexture = targetRenderTexture;
        _videoPlayer.audioOutputMode = VideoAudioOutputMode.None; // 動画内の無音トラック干渉を防ぐ

        foreach (var m in motions)
        {
            if (!string.IsNullOrEmpty(m.motionName) && m.videoClip != null)
            {
                _motionDict[m.motionName] = m;
            }
        }

        _videoPlayer.loopPointReached += OnVideoFinished;
    }

    private void Start()
    {
        if (!string.IsNullOrEmpty(defaultMotionName))
        {
            PlayMotion(defaultMotionName, true);
        }
    }

    private void OnDestroy()
    {
        if (_videoPlayer != null)
        {
            _videoPlayer.loopPointReached -= OnVideoFinished;
        }
    }

    /// <summary>
    /// 指定した名前のMP4モーションに切り替える
    /// </summary>
    public void PlayMotion(string motionName, bool forceRestart = false)
    {
        if (!_motionDict.TryGetValue(motionName, out MotionClipData data))
        {
            Debug.LogWarning($"[VideoMotionController] モーションが見つかりません: {motionName}");
            return;
        }

        if (!forceRestart && _currentMotionName == motionName && _videoPlayer.isPlaying)
        {
            return;
        }

        _currentMotionName = motionName;
        StartCoroutine(SwitchVideoRoutine(data));
    }

    private IEnumerator SwitchVideoRoutine(MotionClipData data)
    {
        _videoPlayer.isLooping = data.isLoop;
        _videoPlayer.clip = data.videoClip;
        _videoPlayer.Prepare();

        // デコード準備完了まで待機（黒画面チラつき防止）
        while (!_videoPlayer.isPrepared)
        {
            yield return null;
        }

        _videoPlayer.Play();
    }

    // ループしないモーション（攻撃・被弾など）が終わったら自動で待機モーションに戻す
    private void OnVideoFinished(VideoPlayer vp)
    {
        if (!_videoPlayer.isLooping && !string.IsNullOrEmpty(defaultMotionName) && _currentMotionName != defaultMotionName)
        {
            PlayMotion(defaultMotionName, true);
        }
    }
}