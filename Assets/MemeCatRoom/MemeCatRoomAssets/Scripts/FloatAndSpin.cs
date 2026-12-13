using UnityEngine;

// 掛在 CatMarker（星星）上：上下飄 + 自轉，標示可收集的迷因貓
public class FloatAndSpin : MonoBehaviour
{
    public float spinSpeed = 90f;     // 每秒旋轉角度
    public float floatHeight = 0.1f;  // 上下飄的幅度
    public float floatSpeed = 2f;     // 上下飄的速度

    private Vector3 startPos;

    void Start()
    {
        startPos = transform.localPosition;
    }

    void Update()
    {
        transform.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);
        transform.localPosition = startPos + Vector3.up * Mathf.Sin(Time.time * floatSpeed) * floatHeight;
    }
}
