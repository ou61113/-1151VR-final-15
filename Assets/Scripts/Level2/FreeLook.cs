using UnityEngine;
using UnityEngine.InputSystem;

// 掛在 VRPlayer 上：手把右搖桿可以自由上下左右轉視角（連續轉動，不是一次轉幾度）
// 滑鼠視角在電腦（編輯器和電腦版）有效；手機上只剩搖桿加頭部追蹤
public class FreeLook : MonoBehaviour
{
    public Transform cameraOffset;          // 拖入 VRPlayer 底下的 CameraOffset（上下看用）

    [Header("手把右搖桿")]
    public float stickSpeed = 120f;         // 搖桿推到底時，每秒轉幾度
    public float deadZone = 0.15f;          // 搖桿死區，避免漂移
    public bool invertY = false;            // 勾選後上下反向
    public bool enablePitch = true;         // 關閉後搖桿只能左右轉

    [Header("滑鼠（只在電腦上）")]
    public float mouseSensitivity = 0.1f;

    InputAction stickLook, mouseLook;
    float pitch;

    void Awake()
    {
        stickLook = new InputAction("StickLook", binding: "<Gamepad>/rightStick");

        if (!Application.isMobilePlatform) // 手機上不用滑鼠，避免和頭部追蹤打架
            mouseLook = new InputAction("MouseLook", binding: "<Mouse>/delta");
    }

    void OnEnable()
    {
        stickLook.Enable();
        if (mouseLook != null)
        {
            mouseLook.Enable();
            Cursor.lockState = CursorLockMode.Locked;
        }
    }

    void OnDisable()
    {
        stickLook.Disable();
        if (mouseLook != null)
        {
            mouseLook.Disable();
            Cursor.lockState = CursorLockMode.None;
        }
    }

    void Update()
    {
        Vector2 delta = Vector2.zero;

        // 滑鼠（電腦）：Esc 釋放，在遊戲視窗按左鍵重新鎖定
        if (mouseLook != null)
        {
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                Cursor.lockState = CursorLockMode.None;

            if (Cursor.lockState == CursorLockMode.Locked)
                delta += mouseLook.ReadValue<Vector2>() * mouseSensitivity;
            else if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
                Cursor.lockState = CursorLockMode.Locked;
        }

        // 右搖桿：去掉死區後，輕推轉得慢、推到底轉得快
        Vector2 stick = stickLook.ReadValue<Vector2>();
        float mag = stick.magnitude;
        if (mag > deadZone)
        {
            float t = (mag - deadZone) / (1f - deadZone);   // 0 ~ 1
            stick = stick / mag * (t * t);                   // 平方曲線，微調比較精準
            delta += stick * stickSpeed * Time.deltaTime;
        }

        // 左右轉：轉整個玩家
        transform.Rotate(0f, delta.x, 0f);

        // 上下看：轉 CameraOffset
        if (enablePitch)
        {
            pitch = Mathf.Clamp(pitch + (invertY ? delta.y : -delta.y), -80f, 80f);
            cameraOffset.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }
    }
}