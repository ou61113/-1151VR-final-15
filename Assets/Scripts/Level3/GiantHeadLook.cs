using UnityEngine;

public class GiantHeadLook : MonoBehaviour
{
    public Transform target;

    [Header("Look Settings")]
    public float lookSpeed = 2f;

    public float maxHorizontalAngle = 45f;
    public float maxUpAngle = 15f;
    public float maxDownAngle = 55f;

    private Quaternion originalRotation;

    void Awake()
    {
        originalRotation = transform.localRotation;
    }

    void LateUpdate()
    {
        if (target == null || transform.parent == null)
            return;

        Vector3 direction =
            target.position - transform.position;

        if (direction.sqrMagnitude < 0.001f)
            return;

        // 轉換成父物件的區域方向
        Vector3 localDirection =
            transform.parent.InverseTransformDirection(
                direction.normalized
            );

        // 以原本頭部方向作為基準
        localDirection =
            Quaternion.Inverse(originalRotation)
            * localDirection;

        float yaw = Mathf.Atan2(
            localDirection.x,
            localDirection.z
        ) * Mathf.Rad2Deg;

        float pitch = -Mathf.Atan2(
            localDirection.y,
            new Vector2(
                localDirection.x,
                localDirection.z
            ).magnitude
        ) * Mathf.Rad2Deg;

        // 限制左右轉頭角度
        yaw = Mathf.Clamp(
            yaw,
            -maxHorizontalAngle,
            maxHorizontalAngle
        );

        // 限制上下轉頭角度
        pitch = Mathf.Clamp(
            pitch,
            -maxUpAngle,
            maxDownAngle
        );

        Quaternion targetRotation =
            originalRotation *
            Quaternion.Euler(pitch, yaw, 0f);

        transform.localRotation =
            Quaternion.Slerp(
                transform.localRotation,
                targetRotation,
                lookSpeed * Time.deltaTime
            );
    }
}