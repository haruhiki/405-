using System.Collections.Generic;
using System.IO;
using UnityEngine;

public class NotsSpawn : MonoBehaviour
{
    public AudioDataSO audioDataSO;
    [SerializeField] private Define defineSO;

    [Header("JSON読み込み設定（デバッグ直接起動用）")]
    [SerializeField] private string fallbackSongFolderName = "";

    [Header("設定")]
    [SerializeField] public float notesSpeed = 5.0f;
    [SerializeField] public float preSpawnTime = 2.0f;
    [Tooltip("フリックノーツのYスケールを広げて2レーン分をまたぐ見た目にする倍率")]
    [SerializeField] private float flickSpanScaleMultiplier = 1.6f;

    [Header("プレハブアセット")]
    public GameObject shortNotes;
    public GameObject LongNotes;
    public GameObject RushNotes;
    [SerializeField] private GameObject bothNotes;
    [SerializeField] private GameObject flickNotes;
    [SerializeField] private GameObject flickUpNotes;
    [SerializeField] private GameObject flickDownNotes;
    [SerializeField] private GameObject damageNotes;

    [Header("5レーン生成・判定ポイント (Element 0: Lane1 ? Element 4: Lane5)")]
    public Transform[] spawnPoints = new Transform[5];
    public Transform[] targetCircles = new Transform[5];

    [Header("エディタ同期設定")]
    [SerializeField] private bool autoSpawnEnabled = true;

    private List<NoteDate.Notes> runtimeNotes = new List<NoteDate.Notes>();
    private int spawnIndex = 0;
    private NotesCon[] activeNoteCon = new NotesCon[5];

    private float GetEffectivePreSpawnTime()
    {
        float mult = (defineSO != null && defineSO.userNoteSpeedMultiplier > 0.01f)
            ? defineSO.userNoteSpeedMultiplier
            : PlayerPrefs.GetFloat("NOTE_SPEED_MULT", 1.0f);
        mult = Mathf.Clamp(mult, 0.25f, 4.0f);
        return preSpawnTime / mult;
    }

    void Start()
    {
        RefreshChartData();
    }

    public void RefreshChartData()
    {
        spawnIndex = 0;
        runtimeNotes.Clear();
        System.Array.Clear(activeNoteCon, 0, activeNoteCon.Length);

        if (StageFlowManager.Instance != null &&
            StageFlowManager.Instance.SelectedStage != null &&
            StageFlowManager.Instance.SelectedStage.musicData != null)
        {
            audioDataSO = StageFlowManager.Instance.SelectedStage.musicData;
        }

        if (audioDataSO != null)
        {
            if (!string.IsNullOrEmpty(audioDataSO.JsonPath))
            {
                string fullJsonPath = ResolveJsonFullPath(audioDataSO.JsonPath);
                if (File.Exists(fullJsonPath))
                {
                    LoadChartFromJsonPath(fullJsonPath);
                    Debug.Log($"<color=lime>【NotsSpawn 選曲JSON同期】</color> {fullJsonPath} を読み込みました！ 合計: {runtimeNotes.Count} 件");
                    return;
                }
            }

            if (!string.IsNullOrEmpty(audioDataSO.musicTitle))
            {
                string songsJsonPath = Path.Combine(GetSongsRootPath(), audioDataSO.musicTitle, "chart.json");
                if (File.Exists(songsJsonPath))
                {
                    LoadChartFromJsonPath(songsJsonPath);
                    Debug.Log($"<color=lime>【NotsSpawn Songsフォルダ同期】</color> {songsJsonPath} を読み込みました！ 合計: {runtimeNotes.Count} 件");
                    return;
                }
            }

            if (audioDataSO.notesobjSO != null && audioDataSO.notesobjSO.notes != null)
            {
                runtimeNotes = new List<NoteDate.Notes>(audioDataSO.notesobjSO.notes);
                return;
            }
        }

        if (!string.IsNullOrEmpty(fallbackSongFolderName))
        {
            string fallbackPath = Path.Combine(GetSongsRootPath(), fallbackSongFolderName, "chart.json");
            if (File.Exists(fallbackPath))
            {
                LoadChartFromJsonPath(fallbackPath);
                return;
            }
        }

        Debug.LogWarning("NotsSpawn: 読み込める譜面データが見つかりません！");
    }

    private string ResolveJsonFullPath(string path)
    {
        if (File.Exists(path)) return path;

        if (path.StartsWith("Assets/") || path.StartsWith("Assets\\"))
        {
            string relative = path.Substring("Assets/".Length);
            return Path.Combine(Application.dataPath, relative);
        }
        return path;
    }

    private string GetSongsRootPath()
    {
#if UNITY_EDITOR
        return Path.Combine(Application.dataPath, "Songs");
#else
        return Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Songs");
#endif
    }

    public void LoadChartFromJsonPath(string jsonPath)
    {
        spawnIndex = 0;
        runtimeNotes.Clear();
        System.Array.Clear(activeNoteCon, 0, activeNoteCon.Length);

        if (File.Exists(jsonPath))
        {
            ChartData data = ChartInputOutPut_Json.LoadChartData(jsonPath);
            if (data != null && data.notes != null)
            {
                runtimeNotes = new List<NoteDate.Notes>(data.notes);
            }
        }
    }

    void Update()
    {
        if (!autoSpawnEnabled || runtimeNotes.Count == 0 || AudioManager.Instance == null || !AudioManager.Instance.IsBGMPlaying()) return;

        float currentTime = AudioManager.Instance.GetCurrentTime();
        float effectivePreSpawn = GetEffectivePreSpawnTime();

        while (spawnIndex < runtimeNotes.Count)
        {
            float target = runtimeNotes[spawnIndex].targetTime;
            float spawnAt = target - effectivePreSpawn;

            if (spawnAt <= currentTime)
            {
                Spawn(runtimeNotes[spawnIndex]);
                spawnIndex++;
            }
            else
            {
                break;
            }
        }
    }

    public void ResetSpawnIndexToTime(float time)
    {
        if (runtimeNotes.Count == 0) return;

        float effectivePreSpawn = GetEffectivePreSpawnTime();
        spawnIndex = 0;
        while (spawnIndex < runtimeNotes.Count)
        {
            float target = runtimeNotes[spawnIndex].targetTime;
            float spawnAt = target - effectivePreSpawn;

            if (spawnAt > time) break;
            spawnIndex++;
        }

        NotesCon[] activeInScene = FindObjectsByType<NotesCon>(FindObjectsSortMode.None);
        foreach (var note in activeInScene)
        {
            if (note.enabled) Destroy(note.gameObject);
        }

        System.Array.Clear(activeNoteCon, 0, activeNoteCon.Length);
    }

    void Spawn(NoteDate.Notes noteDate)
    {
        int lane = Mathf.Clamp(noteDate.lane, 0, 4);

        if (noteDate.noteType == NoteDate.NotesType.Long_End)
        {
            if (activeNoteCon[lane] != null)
            {
                activeNoteCon[lane].SetEndTime(noteDate.targetTime);
                activeNoteCon[lane] = null;
            }
            return;
        }

        GameObject prefab = shortNotes;
        switch (noteDate.noteType)
        {
            case NoteDate.NotesType.Long_Start:
                prefab = LongNotes != null ? LongNotes : shortNotes;
                break;
            case NoteDate.NotesType.Rush:
                prefab = RushNotes != null ? RushNotes : shortNotes;
                break;
            case NoteDate.NotesType.Both:
                prefab = bothNotes != null ? bothNotes : shortNotes;
                break;
            case NoteDate.NotesType.Flick:
                prefab = flickNotes != null ? flickNotes : shortNotes;
                break;
            case NoteDate.NotesType.Flick_Up:
                prefab = flickUpNotes != null ? flickUpNotes : (flickNotes != null ? flickNotes : shortNotes);
                break;
            case NoteDate.NotesType.Flick_Down:
                prefab = flickDownNotes != null ? flickDownNotes : (flickNotes != null ? flickNotes : shortNotes);
                break;
            case NoteDate.NotesType.Damage:
                prefab = damageNotes != null ? damageNotes : shortNotes;
                break;
        }

        if (prefab == null) return;

        Vector3 spawnPos = (spawnPoints != null && lane < spawnPoints.Length && spawnPoints[lane] != null)
            ? spawnPoints[lane].position
            : Vector3.zero;

        Vector3 targetPos = (targetCircles != null && lane < targetCircles.Length && targetCircles[lane] != null)
            ? targetCircles[lane].position
            : Vector3.zero;

        // フリック系ノーツは1レーン分ずれた中間座標（2レーンにまたがる位置）に生成・進行させる
        if (NoteDate.IsFlickType(noteDate.noteType))
        {
            int dir = NoteDate.GetFlickDirection(noteDate.noteType);
            if (dir == 0) dir = (lane > 0) ? -1 : 1;

            int secondLane = Mathf.Clamp(lane + dir, 0, 4);
            if (secondLane != lane)
            {
                Vector3 spawnPos2 = (spawnPoints != null && secondLane < spawnPoints.Length && spawnPoints[secondLane] != null)
                    ? spawnPoints[secondLane].position
                    : spawnPos;
                Vector3 targetPos2 = (targetCircles != null && secondLane < targetCircles.Length && targetCircles[secondLane] != null)
                    ? targetCircles[secondLane].position
                    : targetPos;

                spawnPos = (spawnPos + spawnPos2) * 0.5f;
                targetPos = (targetPos + targetPos2) * 0.5f;
            }
        }

        GameObject noteObj = Instantiate(prefab, spawnPos, Quaternion.identity);

        if (NoteDate.IsFlickType(noteDate.noteType))
        {
            Vector3 s = noteObj.transform.localScale;
            s.y *= flickSpanScaleMultiplier;
            noteObj.transform.localScale = s;
        }

        NotesCon controller = noteObj.GetComponent<NotesCon>();
        if (controller != null)
        {
            controller.Init(noteDate, preSpawnTime, targetPos);

            float mult = (defineSO != null && defineSO.userNoteSpeedMultiplier > 0.01f)
                ? defineSO.userNoteSpeedMultiplier
                : PlayerPrefs.GetFloat("NOTE_SPEED_MULT", 1.0f);
            controller.SetNoteSpeedMultiplier(mult);

            if (noteDate.noteType == NoteDate.NotesType.Long_Start)
            {
                activeNoteCon[lane] = controller;
            }
        }
    }
}