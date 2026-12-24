using System.Collections;
using TMPro;
using UnityEngine;

// 掛在 HUD 底下一個「一直開著」的空物件 "DeathScreen" 上
// 玩家死亡時：停用操作 -> 畫面淡成死亡畫面 -> 顯示字幕和倒數 -> 時間到才重新開始
public class DeathScreen : MonoBehaviour
{
    public CanvasGroup panel;           // 死亡畫面的面板（全黑／暗紅色的 Image，需要 CanvasGroup）
    public TMP_Text messageText;        // 主要字幕
    public TMP_Text countdownText;      // 倒數字幕（可留空）
    public AudioClip deathSound;        // 死亡音效（可留空）

    // 依死亡次數照順序顯示：第 1 次死亡顯示第 1 句，第 2 次顯示第 2 句...
    // 字幕裡可以寫 {n}，會換成目前是第幾次死亡
    public string[] messages =
    {
        "不是吧!真的會有人死喔",
        "你確定你有認真玩嗎?",
        "已經三次了!你是故意的吧!",
        "也許你該放棄了",
        "算了隨便你吧",
    };
    public bool loopMessages = false;   // 勾選：句子用完後從頭循環；不勾：之後一直顯示最後一句
    public string countdownFormat = "{0} 秒後重新開始";
    public float fadeInTime = 1f;       // 畫面淡入的時間
    public float showSeconds = 4f;      // 淡入完成後，字幕停留幾秒才重新開始

    bool shown;
    static int deathCount;   // 累計死亡次數，重新開始場景後不會歸零（關掉遊戲才會歸零）

    // 需要的時候可以呼叫，把死亡次數歸零（例如玩家回到主選單、重新開始遊戲）
    public static void ResetDeathCount() { deathCount = 0; }

    void Awake()
    {
        panel.alpha = 0f;
        panel.gameObject.SetActive(false);
    }

    // 由 PlayerHealth 在血量歸零時呼叫
    public void Show()
    {
        if (shown) return;
        shown = true;

        // 死亡後不能再移動、轉視角、攻擊
        var move = GetComponentInParent<VRPlayerController>();
        if (move != null) move.SetControlEnabled(false);
        var combat = GetComponentInParent<CombatController>();
        if (combat != null) combat.enabled = false;
        var look = GetComponentInParent<FreeLook>();
        if (look != null) look.enabled = false;

        if (deathSound != null && Camera.main != null)
            AudioSource.PlayClipAtPoint(deathSound, Camera.main.transform.position, 1f);

        // 背景音樂隨著畫面淡入一起淡出
        if (BackgroundMusic.Instance != null)
            BackgroundMusic.Instance.FadeTo(0f, fadeInTime);

        messageText.text = PickMessage();
        if (countdownText != null) countdownText.text = "";
        panel.gameObject.SetActive(true);
        StartCoroutine(Routine());
    }

    string PickMessage()
    {
        if (messages == null || messages.Length == 0) return "";

        int i = loopMessages
            ? deathCount % messages.Length
            : Mathf.Min(deathCount, messages.Length - 1);

        deathCount++;
        return messages[i].Replace("{n}", deathCount.ToString());
    }

    IEnumerator Routine()
    {
        // 淡入
        float t = 0f;
        while (t < fadeInTime)
        {
            t += Time.deltaTime;
            panel.alpha = Mathf.Clamp01(t / fadeInTime);
            yield return null;
        }
        panel.alpha = 1f;

        // 字幕停留並倒數
        float remaining = showSeconds;
        while (remaining > 0f)
        {
            if (countdownText != null)
                countdownText.text = string.Format(countdownFormat, Mathf.CeilToInt(remaining));
            remaining -= Time.deltaTime;
            yield return null;
        }

        // 時間到，交給組員的共用流程重新開始
        if (GameFlowManager.Instance != null)
            GameFlowManager.Instance.RestartLevel();
        else
            Debug.LogWarning("找不到 GameFlowManager：請從主選單場景開始測試，或先把它放進場景");
    }
}