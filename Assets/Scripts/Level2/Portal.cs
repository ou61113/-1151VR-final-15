using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

// 掛在門的物件上（需要 Collider，勾 Is Trigger，範圍包住門前的區域）
public class Portal : MonoBehaviour
{
    public GameObject closedDoor;   // 一開始顯示的門
    public GameObject openPortal;   // 集滿碎片後顯示的傳送門
    public TMP_Text messageText;    // 顯示「無法開啟」的提示文字
    public string nextSceneName;    // 要前往的場景名稱（需加入 Build Settings）

    bool isOpen;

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
        if (isOpen && other.CompareTag("Player"))
            SceneManager.LoadScene(nextSceneName);
    }

    void OnTriggerStay(Collider other)
    {
        if (isOpen || !other.CompareTag("Player") || messageText == null) return;
        var fc = FragmentCounter.Instance;
        messageText.text = "Locked: need " + fc.required + " fragments (" + fc.Count + "/" + fc.required + ")";
    }

    void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player") && messageText != null)
            messageText.text = "";
    }
}