using UnityEngine;

public class Charactor : MonoBehaviour
{
    [Header("参照")]
    [SerializeField] private Define _defineSO;
    [Tooltip("5レーン分の移動先ポイント (Element 0: Lane1 〜 Element 4: Lane5)")]
    [SerializeField] private Transform[] laneTargets = new Transform[5];

    [Header("移動設定")]
    [SerializeField, Min(0.01f)] private float moveDuration = 0.12f;
    [SerializeField, Min(0f)] private float moveSpeedMultiplier = 1.6f;

    private Vector3 _startPosition;
    private Vector3 _targetPosition;
    private float _moveElapsed;
    private bool _isMoving;

    private void Start()
    {
        if (_defineSO != null)
        {
            _defineSO.OnLaneChanged += OnLaneChanged;
            // 初期レーン位置へ配置
            int initIdx = _defineSO.CurrentLaneIndex;
            if (laneTargets != null && initIdx < laneTargets.Length && laneTargets[initIdx] != null)
            {
                transform.position = laneTargets[initIdx].position;
            }
        }

        _startPosition = transform.position;
        _targetPosition = transform.position;
        _moveElapsed = moveDuration;
    }

    private void OnDestroy()
    {
        if (_defineSO != null)
        {
            _defineSO.OnLaneChanged -= OnLaneChanged;
        }
    }

    private void Update()
    {
        if (!_isMoving) return;

        _moveElapsed += Time.deltaTime * moveSpeedMultiplier;
        float t = Mathf.Clamp01(_moveElapsed / moveDuration);
        transform.position = Vector3.Lerp(_startPosition, _targetPosition, t);

        if (t >= 1f)
        {
            _isMoving = false;
            _startPosition = _targetPosition;
        }
    }

    private void OnLaneChanged(Define.LaneTyoe newLane)
    {
        int index = Mathf.Clamp((int)newLane - 1, 0, 4);
        if (laneTargets != null && index < laneTargets.Length && laneTargets[index] != null)
        {
            StartMove(laneTargets[index].position);
        }
    }

    public void MoveToPoint(Vector3 destination)
    {
        StartMove(destination);
    }

    private void StartMove(Vector3 destination)
    {
        if (_isMoving && Vector3.Distance(destination, _targetPosition) < 0.01f) return;

        _startPosition = transform.position;
        _targetPosition = destination;
        _moveElapsed = 0f;
        _isMoving = true;
    }
}