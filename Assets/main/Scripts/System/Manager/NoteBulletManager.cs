using System.Collections;
using UnityEngine;

public class NoteBulletManager : MonoBehaviour
{
    public static NoteBulletManager Instance { get; private set; }

    [Header("敵キャラクター（着弾目標）")]
    [SerializeField] private Transform enemyTarget;

    [Header("弾道（弧）の設定")]
    [SerializeField] private float flightDuration = 0.35f;   // 着弾までの時間（秒）
    [SerializeField] private float arcHeight = 2.5f;         // 弧の膨らみ具合
    [SerializeField] private float randomArcSpread = 1.2f;   // レーンごとの軌道のバラつき
    [SerializeField] private float endScaleMultiplier = 0.6f;// 着弾時のサイズ倍率
    [SerializeField] private int sortingOrder = 50;          // 描画順（手前に表示）

    [Header("着弾エフェクト（任意）")]
    [SerializeField] private GameObject hitEffectPrefab;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    /// <summary>
    /// ヒットしたノーツの見た目をコピーして敵に向かって弧を描いて飛ばす
    /// </summary>
    public void SpawnNoteBullet(Vector3 startPos, Sprite noteSprite, Color noteColor, Vector3 startScale)
    {
        if (enemyTarget == null || noteSprite == null) return;

        GameObject bulletObj = new GameObject("NoteBullet");
        bulletObj.transform.position = startPos;
        bulletObj.transform.localScale = startScale;

        SpriteRenderer sr = bulletObj.AddComponent<SpriteRenderer>();
        sr.sprite = noteSprite;
        sr.color = noteColor;
        sr.sortingOrder = sortingOrder;

        StartCoroutine(FlyArcRoutine(bulletObj, startPos, startScale));
    }

    private IEnumerator FlyArcRoutine(GameObject bulletObj, Vector3 startPos, Vector3 startScale)
    {
        Vector3 targetPos = enemyTarget.position;

        // 始点と終点の中間に弧の制御点（膨らみ）を作る
        Vector3 midPoint = (startPos + targetPos) * 0.5f;
        float randomSide = Random.Range(-randomArcSpread, randomArcSpread);
        Vector3 controlPoint = midPoint + new Vector3(randomSide, arcHeight, 0f);

        float elapsed = 0f;
        Vector3 endScale = startScale * endScaleMultiplier;

        while (elapsed < flightDuration)
        {
            if (bulletObj == null) yield break;

            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / flightDuration);
            // 後半にかけて加速するイージング（気持ちよく着弾する）
            float easeT = t * t;

            // 最新の敵座標を追尾
            if (enemyTarget != null) targetPos = enemyTarget.position;

            // 2次ベジェ曲線による弧の座標計算
            Vector3 p0 = Vector3.Lerp(startPos, controlPoint, easeT);
            Vector3 p1 = Vector3.Lerp(controlPoint, targetPos, easeT);
            Vector3 currentPos = Vector3.Lerp(p0, p1, easeT);

            // 進行方向に弾の向きを回転させる
            Vector3 dir = currentPos - bulletObj.transform.position;
            if (dir.sqrMagnitude > 0.0001f)
            {
                float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f;
                bulletObj.transform.rotation = Quaternion.Euler(0f, 0f, angle);
            }

            bulletObj.transform.position = currentPos;
            bulletObj.transform.localScale = Vector3.Lerp(startScale, endScale, easeT);

            yield return null;
        }

        // 着弾時エフェクト
        if (hitEffectPrefab != null && enemyTarget != null)
        {
            Instantiate(hitEffectPrefab, enemyTarget.position, Quaternion.identity);
        }

        //球が敵に着弾した後、モーション
        BattleMotionCoordinator.Instance?.OnBulletHitEnemy();

        if (bulletObj != null)
        {
            Destroy(bulletObj);
        }
    }
}