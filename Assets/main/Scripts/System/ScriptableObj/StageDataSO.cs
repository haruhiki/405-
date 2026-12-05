using UnityEngine;

[CreateAssetMenu(fileName = "StageDataSO", menuName = "Scriptable Objects/StageData")]
public class StageDataSO : ScriptableObject
{
    [Header("Stage Identity")]
    public string stageName = "New Stage";
    [TextArea(2, 4)]
    public string description = "Stage description";

    [Header("Music & Jacket Info (選曲画面用)")]
    public Sprite jacketSprite;          // 選曲画面のジャケット画像（未設定なら backgroundSprite を使用）
    public string artistName = "";       // 作曲者・アーティスト名
    public int difficultyLevel = 1;      // 楽曲Lv（例: 1?10）
    public float bpm = 120f;             // BPM表示用

    [Header("Music Data")]
    public AudioDataSO musicData;

    [Header("Stage Visual (インゲーム背景用)")]
    public Sprite backgroundSprite;
    public Color backgroundColor = Color.white;

    [Header("Gameplay Rules")]
    [Min(0f)] public float initialHP = 200f;
    [Min(0f)] public float missDamage = 10f;
    [Min(0.1f)] public float noteSpeedMultiplier = 1f;

    [Header("Result Settings")]
    public string clearMessage = "Clear!";
    public string failMessage = "Try Again";

    public string DisplayName => string.IsNullOrEmpty(stageName)
        ? (musicData != null ? musicData.musicTitle : "Stage")
        : stageName;

    public string DisplayMusicTitle => musicData != null ? musicData.musicTitle : stageName;

    // ジャケット画像取得（jacketSpriteが未設定なら従来のbackgroundSpriteに自動フォールバック）
    public Sprite DisplayJacket => jacketSprite != null ? jacketSprite : backgroundSprite;
}