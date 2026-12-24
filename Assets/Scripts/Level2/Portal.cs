using TMPro;
using UnityEngine;

// 掛在門的物件上（需要 Collider，勾 Is Trigger，範圍包住門前的區域）
public class Portal : MonoBehaviour
{
    public GameObject closedDoor;   // 一開始顯示的門
    public GameObject openPortal;   // 集滿碎片後顯示的傳送門
    public TMP_Text messageText;    // 顯示「無法開啟」的提示文字
    public string lockedFormat = "需要 {0} 片Oiia貓才能開啟（{1}/{0}）"; // {0}=需要數量 {1}=目前數量

    bool isOpen, triggered;

    void Start()
    {
        SetOpen(false);
    }

    void Update()
    {
        if (!isOpen && FragmentCounter.Instance != null && FragmentCounter.Instance.Complete)
            SetOpen(true);
    }

    void SetOpen(bool open)
    {
        isOpen = open;
        if (closedDoor != null) closedDoor.SetActive(!open);
        if (openPortal != null) openPortal.SetActive(open);
    }

    void OnTriggerEnter(Collider other)
    {
        if (isOpen && !triggered && other.CompareTag("Player"))
        {
            triggered = true; // 只觸發一次，避免轉場期間重複呼叫
            if (GameFlowManager.Instance != null)
                GameFlowManager.Instance.CompleteLevel(); // 組員的共用流程：完成關卡、進入下一關
            else
                Debug.LogWarning("找不到 GameFlowManager：請從主選單場景開始測試，或先把它放進場景");
        }
    }

    void OnTriggerStay(Collider other)
    {
        if (isOpen || !other.CompareTag("Player") || messageText == null) return;
        var fc = FragmentCounter.Instance;
        messageText.text = string.Format(lockedFormat, fc.required, fc.Count);
    }

    void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player") && messageText != null)
            messageText.text = "";
    }
}