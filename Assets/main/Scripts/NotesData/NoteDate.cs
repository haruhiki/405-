using UnityEngine;

public class NoteDate
{
    /// <summary> ノーツの種類 </summary>
    public enum NotesType
    {
        Short = 0,       // 短押し
        Long_Start = 1,  // 長押し_開始
        Long_End = 2,    // 長押し_終了
        Rush = 3,        // 連打
        Both = 4,        // 同時押し
        Flick = 5,       // フリック（汎用・互換用）
        Damage = 6,      // ダメージノーツ
        Flick_Up = 7,    // 上移動フリック（1つ上のレーンへまたぐ）
        Flick_Down = 8,  // 下移動フリック（1つ下のレーンへまたぐ）
    }

    /// <summary> ノーツ構造体 </summary>
    [System.Serializable]
    public struct Notes
    {
        public int id;            // ノーツID
        public float targetTime;  // 判定ライン到達時間
        public int lane;          // 基準ノーツレーン(0,1,2,3,4)
        public Vector3 targetPosition;
        public NotesType noteType;// ノーツ種類
        public float Length;      // ロングノーツの長さ
    }

    public Notes notesData;

    public Notes CloneNote()
    {
        return this.notesData;
    }

    /// <summary>
    /// フリック系ノーツかどうかを判定するヘルパー
    /// </summary>
    public static bool IsFlickType(NotesType type)
    {
        return type == NotesType.Flick || type == NotesType.Flick_Up || type == NotesType.Flick_Down;
    }

    /// <summary>
    /// フリックノーツの移動方向（上=-1, 下=+1, 指定なし=0）を取得
    /// </summary>
    public static int GetFlickDirection(NotesType type)
    {
        if (type == NotesType.Flick_Up) return -1;
        if (type == NotesType.Flick_Down) return 1;
        return 0;
    }
}