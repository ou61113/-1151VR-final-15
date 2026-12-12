using UnityEngine;

// 掛在石頭 Prefab 上（Prefab 需要 Rigidbody 和 Collider）
public class Stone : MonoBehaviour
{
    void Awake()
    {
        Destroy(gameObject, 5f); // 沒打中也會自動消失
    }

    void OnCollisionEnter(Collision collision)
    {
        var cat = collision.collider.GetComponentInParent<CatHealth>();
        if (cat != null) cat.HitByStone();
        Destroy(gameObject);
    }
}