using UnityEngine;

// 掛在迷因貓上（物件也要有 Collider）
public class CatHealth : MonoBehaviour
{
    [Header("音效")]
    public AudioClip hitSound;
    [Range(0f, 1f)] public float volume = 1f;
    public bool spatialSound = false; // false = 2D 音效，不受距離影響

    [Header("粒子效果（Prefab，可留空）")]
    public GameObject hitEffectPrefab;     // 每次被打到時播放
    public GameObject deathEffectPrefab;   // 被打死時播放（通常比較大）

    [Header("掉落物（Prefab）")]
    public GameObject fragmentPrefab;   // 碎片（迷因貓圖片）
    public GameObject healPrefab;       // 補血膠囊
    [Range(0f, 1f)] public float fragmentChance = 0.35f;
    [Range(0f, 1f)] public float healChance = 0.25f;
    public bool alwaysDropFragment = false; // 勾選後這隻貓死亡一定掉碎片

    // 血量 6：近戰每下扣 3（打 2 下），石頭每下扣 2（打 3 下）
    int hp = 6;

    public void HitByStick() => TakeDamage(3);
    public void HitByStone() => TakeDamage(2);

    void TakeDamage(int damage)
    {
        if (hp <= 0) return;
        hp -= damage;

        PlayHitSound();
        SpawnEffect(hitEffectPrefab);

        var chase = GetComponent<CatChase>();
        if (chase != null) chase.Provoke();

        if (hp <= 0)
        {
            SpawnEffect(deathEffectPrefab);
            Drop();
            Destroy(gameObject);
        }
    }

    // 在貓的身體中心生成粒子效果，幾秒後自動清除
    void SpawnEffect(GameObject prefab)
    {
        if (prefab == null) return;
        var col = GetComponentInChildren<Collider>();
        Vector3 pos = col != null ? col.bounds.center : transform.position;
        var fx = Instantiate(prefab, pos, Quaternion.identity);
        Destroy(fx, 3f);
    }

    void Drop()
    {
        GameObject prefab = null;
        float r = Random.value;

        if (alwaysDropFragment || r < fragmentChance) prefab = fragmentPrefab;
        else if (r < fragmentChance + healChance) prefab = healPrefab;

        if (prefab == null) return;

        // 從貓身上往下找地面，讓掉落物落在地上
        Vector3 pos = transform.position;
        if (Physics.Raycast(pos + Vector3.up * 0.5f, Vector3.down, out RaycastHit hit, 10f))
            pos = hit.point + Vector3.up * 0.3f;

        Instantiate(prefab, pos, Quaternion.identity);
    }

    // 另外建立一個暫時的音源，貓被銷毀後音效仍會播完
    void PlayHitSound()
    {
        if (hitSound == null) return;
        var go = new GameObject("HitSound");
        go.transform.position = transform.position;
        var src = go.AddComponent<AudioSource>();
        src.clip = hitSound;
        src.volume = volume;
        src.spatialBlend = spatialSound ? 1f : 0f;
        src.Play();
        Destroy(go, hitSound.length + 0.1f);
    }
}