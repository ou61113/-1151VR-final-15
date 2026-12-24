using TMPro;
using UnityEngine;

// 放在場景的一個空物件 "GameManager" 上
public class FragmentCounter : MonoBehaviour
{
    public static FragmentCounter Instance { get; private set; }

    public int required = 10;
    public TMP_Text countText;
    public string labelFormat = "Oiia貓 {0}/{1}"; // {0}=目前數量 {1}=需要數量
    public FragmentViewmodel handView; // 手上的碎片外觀（可留空）

    [Header("音效（可留空）")]
    public AudioClip pickupSound;                    // 撿到碎片的瞬間播一次
    public AudioClip carryLoop;                      // 身上有碎片時持續循環播放
    [Range(0f, 1f)] public float pickupVolume = 1f;
    [Range(0f, 1f)] public float carryVolume = 0.4f;
    public float pitchAtFull = 1.4f;                 // 集滿時循環音效的音調（1 = 不變）

    public int Count { get; private set; }
    public bool Complete => Count >= required;

    AudioSource oneShot, loop;

    void Awake()
    {
        Instance = this;

        oneShot = gameObject.AddComponent<AudioSource>();
        oneShot.spatialBlend = 0f; // 2D 音效，不受距離影響

        loop = gameObject.AddComponent<AudioSource>();
        loop.spatialBlend = 0f;
        loop.loop = true;
        loop.clip = carryLoop;
        loop.volume = carryVolume;
    }

    void Start()
    {
        UpdateText();
    }

    public void Add(int n = 1)
    {
        Count += n;
        UpdateText();
        if (handView != null) handView.OnCollected(Count);

        if (pickupSound != null)
            oneShot.PlayOneShot(pickupSound, pickupVolume);

        // 身上有碎片後開始循環播放，碎片越多音調越高
        if (carryLoop != null)
        {
            loop.pitch = Mathf.Lerp(1f, pitchAtFull, Mathf.Clamp01((float)Count / required));
            if (!loop.isPlaying) loop.Play();
        }
    }

    void UpdateText()
    {
        if (countText != null)
            countText.text = string.Format(labelFormat, Mathf.Min(Count, required), required);
    }
}