using TMPro;
using UnityEngine;

// 任何「可以用視線選取」的東西都實作這個介面：迷因貓、題目按鈕、寶箱、出口
public interface IMemeCatGazeTarget
{
    bool CanGaze { get; }              // 現在能不能被選
    float GazeTime { get; }            // 要盯幾秒；<= 0 代表用 MemeCatGaze 的預設值
    void SetGazeProgress(float t);     // 0~1，盯著的進度（拿來做變大、變色）
    void OnGazeSelect();               // 盯滿了或按了 Cardboard 按鈕
}

// 掛在玩家的攝影機（VRPlayer 裡的 Main Camera）上
// 從視線正中間射出一條線，盯著目標 gazeTime 秒，或按 Cardboard 按鈕，就會選取
public class MemeCatGaze : MonoBehaviour
{
    public float gazeTime = 1.5f;      // 預設要盯多久
    public float maxDistance = 30f;    // 視線最遠多遠
    public TextMeshPro hudText;        // 眼前的提示文字（選單自動建立）

    IMemeCatGazeTarget current;
    float timer;
    float yaw, pitch;

    void Start()
    {
        Vector3 e = transform.eulerAngles;
        yaw = e.y;
        pitch = e.x > 180f ? e.x - 360f : e.x;
        if (MemeCatEscapeFlow.Instance == null) UpdateCountHud();
    }

    void Update()
    {
#if UNITY_EDITOR
        EditorMouseLook();
#endif
        IMemeCatGazeTarget target = null;
        if (Physics.Raycast(transform.position, transform.forward, out RaycastHit hit,
                            maxDistance, ~0, QueryTriggerInteraction.Collide))
        {
            var t = hit.collider.GetComponentInParent<IMemeCatGazeTarget>();
            if (IsAlive(t) && t.CanGaze) target = t;
        }

        if (!ReferenceEquals(target, current))
        {
            if (IsAlive(current)) current.SetGazeProgress(0f);
            current = target;
            timer = 0f;
        }

        if (current == null) return;

        float need = current.GazeTime > 0f ? current.GazeTime : gazeTime;
        timer += Time.deltaTime;
        current.SetGazeProgress(Mathf.Clamp01(timer / need));

        if (timer >= need || TapPressed())
        {
            var selected = current;
            current = null;
            timer = 0f;
            selected.OnGazeSelect();
            if (MemeCatEscapeFlow.Instance == null) UpdateCountHud();
        }
    }

    static bool IsAlive(IMemeCatGazeTarget t)
    {
        if (t is Object o) return o != null;
        return t != null;
    }

    // 沒有 MemeCatEscapeFlow 時，自己顯示收集進度
    void UpdateCountHud()
    {
        if (hudText == null) return;
        int got = MemeCatCollectible.Collected;
        int total = MemeCatCollectible.Total;
        hudText.text = (total > 0 && got >= total) ? "ALL CATS FOUND!" : $"MEME CATS {got}/{total}";
    }

    // Cardboard 的按鈕 = 點一下手機螢幕
    static bool TapPressed()
    {
#if ENABLE_INPUT_SYSTEM
        var p = UnityEngine.InputSystem.Pointer.current;
        if (p != null && p.press.wasPressedThisFrame) return true;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetMouseButtonDown(0)) return true;
#endif
        return false;
    }

#if UNITY_EDITOR
    // 只在電腦上測試用：按住滑鼠右鍵拖曳就能轉頭看（手機上不會執行）
    void EditorMouseLook()
    {
        if (UnityEngine.XR.XRSettings.isDeviceActive) return;

        bool held = false;
        Vector2 d = Vector2.zero;
#if ENABLE_INPUT_SYSTEM
        var m = UnityEngine.InputSystem.Mouse.current;
        if (m != null && m.rightButton.isPressed) { held = true; d = m.delta.ReadValue() * 0.15f; }
#elif ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetMouseButton(1)) { held = true; d = new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y")) * 3f; }
#endif
        if (!held) return;

        yaw += d.x;
        pitch = Mathf.Clamp(pitch - d.y, -80f, 80f);
        transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
    }
#endif
}
