using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

// 掛在 HUD 的說明面板上（面板需要 CanvasGroup）
// 遊戲開始時顯示操作說明，幾秒後淡出；按 Select／H 可隨時再叫出來
public class ControlsGuide : MonoBehaviour
{
    public CanvasGroup panel;
    public TMP_Text guideText;
    public float showSeconds = 10f;
    public float fadeTime = 0.5f;

    [TextArea(5, 10)]
    public string gamepadText = "左搖桿  移動\n右搖桿  轉視角\nRT  攻擊\nLB / RB  切換武器\nX  拾取";
    [TextArea(5, 10)]
    public string keyboardText = "W A S D  移動\n滑鼠  轉視角\n空白鍵 / 左鍵  攻擊\nQ / E  切換武器\nF  拾取";

    public string footerText = "[Select / H]  顯示或隱藏說明";

    InputAction toggle;
    bool visible;
    Coroutine fading;

    void Awake()
    {
        toggle = new InputAction("Help");
        toggle.AddBinding("<Gamepad>/select");
        toggle.AddBinding("<Keyboard>/h");
    }

    void OnEnable()  { toggle.Enable(); }
    void OnDisable() { toggle.Disable(); }

    void Start()
    {
        Show();
        Invoke(nameof(Hide), showSeconds);
    }

    void Update()
    {
        if (!toggle.WasPressedThisFrame()) return;
        CancelInvoke();
        if (visible) Hide(); else Show();
    }

    void Show()
    {
        // 有接手把就顯示手把的按鍵，否則顯示鍵盤
        string keys = Gamepad.current != null ? gamepadText : keyboardText;
        guideText.text = keys + "\n\n" + footerText;
        SetVisible(true);
    }

    void Hide() { SetVisible(false); }

    void SetVisible(bool v)
    {
        visible = v;
        if (fading != null) StopCoroutine(fading);
        fading = StartCoroutine(Fade(v ? 1f : 0f));
    }

    IEnumerator Fade(float target)
    {
        float start = panel.alpha, t = 0f;
        while (t < fadeTime)
        {
            t += Time.deltaTime;
            panel.alpha = Mathf.Lerp(start, target, t / fadeTime);
            yield return null;
        }
        panel.alpha = target;
    }
}