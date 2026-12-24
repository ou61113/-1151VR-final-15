using UnityEngine;

public class PhonePortalTrigger : MonoBehaviour
{
    [Header("Portal Settings")]
    [Range(1, 2)]
    public int requiredMazeStage = 1;

    [Header("Audio")]
    public AudioSource audioSource;
    public AudioClip portalSound;

    private bool triggered = false;

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player"))
            return;

        TryEnterPortal();
    }

    void OnTriggerStay(Collider other)
    {
        if (!other.CompareTag("Player"))
            return;

        if (!triggered)
            TryEnterPortal();
    }

    void TryEnterPortal()
    {
        if (triggered) return;

        GameFlowManager flow =
            GameFlowManager.Instance;

        if (flow == null || flow.IsLoading)
            return;

        // 確認目前迷宮進度
        if (flow.MazeStage != requiredMazeStage)
            return;

        // 對話尚未結束時暫時禁止穿越
        if (DialogueManager.Instance != null &&
            DialogueManager.Instance.IsPlaying)
            return;

        triggered = true;

        // 播放穿越音效
        if (audioSource != null && portalSound != null)
        {
            audioSource.PlayOneShot(portalSound);
        }

        // 開始轉場
        flow.CompleteLevel();

        // 若場景設定錯誤，允許再次嘗試
        if (!flow.IsLoading)
            triggered = false;
    }
}
