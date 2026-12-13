using UnityEngine;
using UnityEngine.Events;

// 掛在每一隻迷因貓身上
// 被 MemeCatGaze 盯著看夠久，或被點擊，就會被收集
public class MemeCatCollectible : MonoBehaviour, IMemeCatGazeTarget
{
    [Header("由 MemeCat 選單自動填好")]
    public Transform picture;          // 貓咪圖片（Quad）
    public Transform marker;           // 頭上飄的星星

    [Header("可自行設定")]
    public AudioClip collectSound;     // 收集時的迷因音效（可留空）
    public UnityEvent onCollected;     // 收集時要額外觸發的事情（可留空）

    // 全場景共用的計數
    public static int Collected { get; private set; }
    public static int Total { get; private set; }
    public static event System.Action OnAllCollected;   // 全部找到時觸發

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        Collected = 0;
        Total = 0;
        OnAllCollected = null;
    }

    Vector3 pictureBaseScale;
    Vector3 markerBasePos;
    bool done;

    public bool CanGaze => !done;
    public float GazeTime => -1f;
    public void OnGazeSelect() => Collect();

    // 星星提示要等幾秒才出現：有 MemeCatEscapeFlow 就用它的設定，沒有就用 180 秒
    static float HintDelay => MemeCatEscapeFlow.Instance != null ? MemeCatEscapeFlow.Instance.catHintDelay : 180f;

    void Awake()
    {
        Total++;
        if (picture != null) pictureBaseScale = picture.localScale;
        if (marker != null)
        {
            markerBasePos = marker.localPosition;
            marker.gameObject.SetActive(false);   // 一開始先藏起來
        }
    }

    void OnDestroy()
    {
        // 換場景時把計數扣回來，重玩關卡才不會算錯
        Total--;
        if (done) Collected--;
    }

    void Update()
    {
        if (marker == null) return;
        if (!marker.gameObject.activeSelf)
        {
            if (Time.timeSinceLevelLoad < HintDelay) return;
            marker.gameObject.SetActive(true);    // 時間到，星星出現
        }
        marker.Rotate(0f, 90f * Time.deltaTime, 0f, Space.World);
        marker.localPosition = markerBasePos + Vector3.up * Mathf.Sin(Time.time * 2f) * 0.06f;
    }

    // 被盯著看時，貓咪會慢慢變大，讓玩家知道「快收集到了」
    public void SetGazeProgress(float t)
    {
        if (done || picture == null) return;
        picture.localScale = pictureBaseScale * (1f + 0.25f * t);
    }

    public void Collect()
    {
        if (done) return;
        done = true;
        Collected++;

        if (collectSound != null)
            AudioSource.PlayClipAtPoint(collectSound, transform.position);

        onCollected?.Invoke();
        Debug.Log($"[MemeCat] 收集到 {name}！進度 {Collected}/{Total}");

        gameObject.SetActive(false);

        if (Collected >= Total)
        {
            Debug.Log($"[MemeCat] {Total} 隻迷因貓全部找到了！");
            OnAllCollected?.Invoke();
        }
    }
}
