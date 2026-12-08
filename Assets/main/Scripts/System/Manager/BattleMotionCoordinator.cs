using UnityEngine;

public class BattleMotionCoordinator : MonoBehaviour
{
    public static BattleMotionCoordinator Instance { get; private set; }

    [Header("キャラクターの VideoMotionController 参照")]
    [SerializeField] private VideoMotionController playerMotion;
    [SerializeField] private VideoMotionController enemyMotion;

    [Header("プレイヤー側モーション名")]
    [SerializeField] private string playerIdleMotion = "Idle";
    [SerializeField] private string playerAttackMotion = "Attack";
    [SerializeField] private string playerDamageMotion = "Damage";

    [Header("敵側モーション名")]
    [SerializeField] private string enemyIdleMotion = "Idle";
    [SerializeField] private string enemyAttackMotion = "Attack";
    [SerializeField] private string enemyDamageMotion = "Damage";

    [Header("着弾連動設定")]
    [Tooltip("オンにすると、ヒット瞬間にプレイヤーが攻撃し、弾が敵に届いた瞬間に敵が被弾モーションを取ります")]
    [SerializeField] private bool syncEnemyDamageWithBulletImpact = true;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    private void Start()
    {
        ResetToIdle();
    }

    /// <summary>
    /// 両キャラを待機モーションに戻す
    /// </summary>
    public void ResetToIdle()
    {
        if (playerMotion != null) playerMotion.PlayMotion(playerIdleMotion, true);
        if (enemyMotion != null) enemyMotion.PlayMotion(enemyIdleMotion, true);
    }

    /// <summary>
    /// ノーツヒット時：プレイヤーが「攻撃」、（弾連動オフなら即座に）敵が「被弾」
    /// </summary>
    public void OnNoteHit()
    {
        if (playerMotion != null)
        {
            playerMotion.PlayMotion(playerAttackMotion, true);
        }

        if (!syncEnemyDamageWithBulletImpact && enemyMotion != null)
        {
            enemyMotion.PlayMotion(enemyDamageMotion, true);
        }
    }

    /// <summary>
    /// 弾が敵に着弾した瞬間：敵が「被弾」モーションを再生
    /// </summary>
    public void OnBulletHitEnemy()
    {
        if (enemyMotion != null)
        {
            enemyMotion.PlayMotion(enemyDamageMotion, true);
        }
    }

    /// <summary>
    /// ノーツミス時：敵が「攻撃」、プレイヤーが「被弾」
    /// </summary>
    public void OnNoteMiss()
    {
        if (enemyMotion != null)
        {
            enemyMotion.PlayMotion(enemyAttackMotion, true);
        }

        if (playerMotion != null)
        {
            playerMotion.PlayMotion(playerDamageMotion, true);
        }
    }
}