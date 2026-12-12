using UnityEngine;

// 掛在 Main Camera 底下的空物件 "FragmentHand"（放在左手邊）上
// 身上有碎片時，手上會顯示碎片並輕輕上下浮動
public class FragmentViewmodel : MonoBehaviour
{
    public GameObject fragmentObject;   // 手上的碎片（Sprite 或 3D 模型）
    public float bobHeight = 0.02f;     // 浮動高度
    public float bobSpeed = 2f;         // 浮動速度
    public float popScale = 1.5f;       // 撿到時放大的倍率
    public float popTime = 0.25f;

    Vector3 basePos, baseScale;
    float popTimer;
    bool holding;

    void Awake()
    {
        basePos = fragmentObject.transform.localPosition;
        baseScale = fragmentObject.transform.localScale;
        fragmentObject.SetActive(false);
    }

    // 由 FragmentCounter 呼叫
    public void OnCollected(int count)
    {
        holding = count > 0;
        fragmentObject.SetActive(holding);
        popTimer = popTime; // 撿到的瞬間放大一下再縮回來
    }

    void Update()
    {
        if (!holding) return;

        float bob = Mathf.Sin(Time.time * bobSpeed) * bobHeight;
        fragmentObject.transform.localPosition = basePos + new Vector3(0f, bob, 0f);

        popTimer = Mathf.Max(0f, popTimer - Time.deltaTime);
        float k = popTimer / popTime;
        fragmentObject.transform.localScale = baseScale * Mathf.Lerp(1f, popScale, k);
    }
}