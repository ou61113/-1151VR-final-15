using UnityEngine;
using UnityEngine.UI;

// 掛在 Player 上；hearts 拖入 Canvas 上的三個愛心 Image
public class PlayerHealth : MonoBehaviour
{
    public Image[] hearts;
    public Sprite fullHeart, halfHeart, emptyHeart;
    public float invincibleTime = 1f; // 受傷後的無敵時間
    public DeathScreen deathScreen;   // 死亡畫面（留空的話，死亡後會直接重新開始）

    [Header("音效（可留空）")]
    public AudioClip hurtSound;       // 被打到時播放
    [Range(0f, 1f)] public float hurtVolume = 1f;

    int hp; // 以半顆心為單位，3 顆心 = 6
    float nextHurtTime;
    AudioSource sfx;

    void Awake()
    {
        sfx = gameObject.AddComponent<AudioSource>();
        sfx.spatialBlend = 0f; // 2D 音效，不管貓在哪裡都聽得到
        sfx.playOnAwake = false;
    }

    void Start()
    {
        hp = hearts.Length * 2;
        UpdateHearts();
    }

    public void TakeDamage()
    {
        if (hp <= 0 || Time.time < nextHurtTime) return;
        nextHurtTime = Time.time + invincibleTime;
        hp--;
        UpdateHearts();

        if (hurtSound != null)
            sfx.PlayOneShot(hurtSound, hurtVolume);

        if (hp == 0)
        {
            if (deathScreen != null)
                deathScreen.Show(); // 先播放死亡畫面，時間到才重新開始
            else if (GameFlowManager.Instance != null)
                GameFlowManager.Instance.RestartLevel(); // 組員的共用流程：重新挑戰關卡
            else
                Debug.LogWarning("找不到 GameFlowManager：請從主選單場景開始測試，或先把它放進場景");
        }
    }

    // 給補血道具用；滿血時回傳 false
    public bool Heal()
    {
        if (hp <= 0 || hp >= hearts.Length * 2) return false; // 已經死亡或滿血時不能補血
        hp = Mathf.Min(hp + 2, hearts.Length * 2); // 補一顆心
        UpdateHearts();
        return true;
    }

    void UpdateHearts()
    {
        for (int i = 0; i < hearts.Length; i++)
        {
            int left = hp - i * 2; // 這顆心剩下幾個半格
            hearts[i].sprite = left >= 2 ? fullHeart : left == 1 ? halfHeart : emptyHeart;
        }
    }
}