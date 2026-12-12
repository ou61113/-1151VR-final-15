using UnityEngine;

public class Billboard : MonoBehaviour
{
    void LateUpdate()
    {
        Vector3 dir = transform.position - Camera.main.transform.position;
        dir.y = 0; // 只水平旋轉，貓不會前後傾倒
        if (dir.sqrMagnitude > 0.001f)
            transform.rotation = Quaternion.LookRotation(dir);
    }
}