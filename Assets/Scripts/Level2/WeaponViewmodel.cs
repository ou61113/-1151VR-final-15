using System.Collections;
using UnityEngine;

// 掛在 Main Camera 底下的空物件 "WeaponHand" 上
// 負責「手上拿著的武器」的外觀與揮動動畫
public class WeaponViewmodel : MonoBehaviour
{
    public Transform stickPivot;     // 木棍的旋轉軸（在木棍握把位置的空物件）
    public GameObject stoneObject;   // 手上的石頭
    public Vector3 restEuler = new Vector3(-15f, 0f, 0f); // 木棍待機角度（舉起）
    public Vector3 endEuler  = new Vector3(80f, 0f, 0f);  // 揮到底的角度（往前下劈）
    public float swingTime = 0.2f;

    bool swinging, lastStick = true, lastHasStone;

    void Start()
    {
        stickPivot.localRotation = Quaternion.Euler(restEuler);
    }

    // 由 CombatController 呼叫：目前拿木棍還是石頭
    public void Refresh(bool stick, bool hasStone)
    {
        lastStick = stick;
        lastHasStone = hasStone;
        stickPivot.gameObject.SetActive(stick);
        stoneObject.SetActive(!stick && hasStone);
    }

    public void Swing()
    {
        if (!swinging) StartCoroutine(SwingRoutine());
    }

    public void Throw()
    {
        StartCoroutine(ThrowRoutine());
    }

    IEnumerator SwingRoutine()
    {
        swinging = true;
        float t = 0f;
        while (t < swingTime)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / swingTime);
            // 前半段揮出去，後半段收回來
            Quaternion rest = Quaternion.Euler(restEuler);
            Quaternion end = Quaternion.Euler(endEuler);
            stickPivot.localRotation = k < 0.5f
                ? Quaternion.Slerp(rest, end, k * 2f)
                : Quaternion.Slerp(end, rest, (k - 0.5f) * 2f);
            yield return null;
        }
        stickPivot.localRotation = Quaternion.Euler(restEuler);
        swinging = false;
    }

    IEnumerator ThrowRoutine()
    {
        stoneObject.SetActive(false);           // 石頭離手
        yield return new WaitForSeconds(0.25f);
        Refresh(lastStick, lastHasStone);       // 還有石頭就再拿一顆
    }
}