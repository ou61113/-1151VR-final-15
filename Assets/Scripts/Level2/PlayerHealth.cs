using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 掛在 Player 上；hearts 拖入 Canvas 上的三個愛心 Image
public class PlayerHealth : MonoBehaviour
{
    public Image[] hearts;
    public Sprite fullHeart, halfHeart, emptyHeart;
    public float invincibleTime = 1f; // 受傷後的無敵時間

    int hp; // 以半顆心為單位，3 顆心 = 6
    float nextHurtTime;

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

        if (hp == 0)
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    // 給補血道具用；滿血時回傳 false
    public bool Heal()
    {
        if (hp >= hearts.Length * 2) return false;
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