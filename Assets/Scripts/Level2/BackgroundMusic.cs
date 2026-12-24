using System.Collections;
using UnityEngine;

// 掛在場景裡一個空物件 "BackgroundMusic" 上（會自動加上 AudioSource）
// 關卡開始時淡入並循環播放背景音樂
[RequireComponent(typeof(AudioSource))]
public class BackgroundMusic : MonoBehaviour
{
    public static BackgroundMusic Instance { get; private set; }

    public AudioClip music;
    [Range(0f, 1f)] public float volume = 0.4f; // 建議壓低一點，才聽得到打擊音效
    public float fadeInTime = 2f;

    AudioSource src;
    Coroutine fade;

    void Awake()
    {
        Instance = this;

        src = GetComponent<AudioSource>();
        src.clip = music;
        src.loop = true;
        src.playOnAwake = false;
        src.spatialBlend = 0f; // 2D，不受距離影響
        src.volume = 0f;
    }

    void Start()
    {
        if (music == null) return;
        src.Play();
        FadeTo(volume, fadeInTime);
    }

    // 其他腳本可以呼叫：把音量漸變到 target（0 = 淡出）
    public void FadeTo(float target, float time)
    {
        if (fade != null) StopCoroutine(fade);
        fade = StartCoroutine(FadeRoutine(target, time));
    }

    IEnumerator FadeRoutine(float target, float time)
    {
        float start = src.volume, t = 0f;
        while (t < time)
        {
            t += Time.deltaTime;
            src.volume = Mathf.Lerp(start, target, t / time);
            yield return null;
        }
        src.volume = target;
    }
}