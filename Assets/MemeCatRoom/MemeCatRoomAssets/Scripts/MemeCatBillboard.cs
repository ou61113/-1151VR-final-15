using UnityEngine;

// 掛在貼了迷因貓圖片的 Quad 上：圖片永遠面向玩家鏡頭
// （改名為 MemeCatBillboard，避免和隊友 Level2 的 Billboard 撞名）
public class MemeCatBillboard : MonoBehaviour
{
    public bool lockY = true;   // true = 只左右轉，不會往上下歪

    void LateUpdate()
    {
        if (Camera.main == null) return;
        Vector3 dir = transform.position - Camera.main.transform.position;
        if (lockY) dir.y = 0f;
        if (dir.sqrMagnitude > 0.0001f)
            transform.rotation = Quaternion.LookRotation(dir);
    }
}
