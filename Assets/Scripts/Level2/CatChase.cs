using UnityEngine;

// 掛在迷因貓上；Player 需要設定 Tag 為 "Player"
public class CatChase : MonoBehaviour
{
    public float speed = 2f;
    public float attackRange = 1.5f;
    public float attackCooldown = 1.5f;

    [Header("偵測範圍")]
    public float chaseRange = 12f; // 玩家進入這個距離，貓才開始追
    public float loseRange = 18f;  // 玩家跑超過這個距離，貓就放棄

    Transform player;
    PlayerHealth playerHealth;
    float nextAttackTime;
    bool aggro;

    void Start()
    {
        var p = GameObject.FindWithTag("Player");
        player = p.transform;
        playerHealth = p.GetComponent<PlayerHealth>();
    }

    // 被攻擊時呼叫：就算玩家在偵測範圍外，貓也會開始追
    public void Provoke()
    {
        aggro = true;
    }

    void Update()
    {
        Vector3 dir = player.position - transform.position;
        dir.y = 0f;
        float dist = dir.magnitude;

        if (!aggro && dist <= chaseRange) aggro = true;
        else if (aggro && dist > loseRange) aggro = false;

        if (!aggro) return;

        if (dist > attackRange)
        {
            transform.position += dir.normalized * speed * Time.deltaTime;
        }
        else if (Time.time >= nextAttackTime)
        {
            nextAttackTime = Time.time + attackCooldown;
            playerHealth.TakeDamage();
        }
    }
}