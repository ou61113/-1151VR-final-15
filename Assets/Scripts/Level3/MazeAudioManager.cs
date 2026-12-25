using UnityEngine;
using System.Collections;

public class MazeAudioManager : MonoBehaviour
{
    [Header("Audio Sources")]
    public AudioSource sourceA;
    public AudioSource sourceB;

    [Header("Music")]
    public AudioClip mazeBGM;
    public AudioClip despairBGM;
    public AudioClip hopeBGM;

    [Header("Settings")]
    [Range(0f, 1f)]
    public float musicVolume = 0.45f;

    public float crossFadeTime = 2f;

    private AudioSource currentSource;
    private AudioSource nextSource;

    private Coroutine fadeCoroutine;

    void Start()
    {
        currentSource = sourceA;
        nextSource = sourceB;

        sourceA.loop = true;
        sourceB.loop = true;

        sourceA.volume = 0f;
        sourceB.volume = 0f;

        int stage =
            GameFlowManager.Instance.MazeStage;

        // 根據目前迷宮進度決定音樂
        if (stage == 1 || stage == 2)
        {
            PlayImmediately(mazeBGM);
        }
        else if (stage == 3)
        {
            PlayImmediately(despairBGM);
        }
    }

    void PlayImmediately(AudioClip clip)
    {
        if (clip == null)
            return;

        currentSource.clip = clip;
        currentSource.volume = musicVolume;
        currentSource.Play();
    }

    // 切換至明朗音樂
    public void PlayHopeBGM()
    {
        if (hopeBGM == null)
            return;

        if (currentSource.clip == hopeBGM)
            return;

        if (fadeCoroutine != null)
            StopCoroutine(fadeCoroutine);

        fadeCoroutine = StartCoroutine(
            CrossFade(hopeBGM));
    }

    IEnumerator CrossFade(AudioClip newClip)
    {
        nextSource.clip = newClip;
        nextSource.volume = 0f;
        nextSource.Play();

        float timer = 0f;
        float startVolume = currentSource.volume;

        while (timer < crossFadeTime)
        {
            timer += Time.unscaledDeltaTime;

            float t = Mathf.Clamp01(
                timer / crossFadeTime);

            currentSource.volume =
                Mathf.Lerp(startVolume, 0f, t);

            nextSource.volume =
                Mathf.Lerp(0f, musicVolume, t);

            yield return null;
        }

        currentSource.Stop();
        currentSource.volume = 0f;

        nextSource.volume = musicVolume;

        // 交換目前使用的音源
        AudioSource temp = currentSource;

        currentSource = nextSource;
        nextSource = temp;

        fadeCoroutine = null;
    }
    // BGM 淡出
public void FadeOutBGM(float duration = 6f)
{
    // 停止執行中的交叉淡入淡出
    if (fadeCoroutine != null)
    {
        StopCoroutine(fadeCoroutine);
        fadeCoroutine = null;
    }

    fadeCoroutine = StartCoroutine(
        FadeOutRoutine(duration));
}

IEnumerator FadeOutRoutine(float duration)
{
    float startVolumeA = sourceA.volume;
    float startVolumeB = sourceB.volume;

    float timer = 0f;

    while (timer < duration)
    {
        timer += Time.unscaledDeltaTime;

        float t = Mathf.Clamp01(
            timer / duration);

        // 平滑降低音量
        float smoothT =
            Mathf.SmoothStep(0f, 1f, t);

        sourceA.volume = Mathf.Lerp(
            startVolumeA,
            0f,
            smoothT
        );

        sourceB.volume = Mathf.Lerp(
            startVolumeB,
            0f,
            smoothT
        );

        yield return null;
    }

    sourceA.volume = 0f;
    sourceB.volume = 0f;

    sourceA.Stop();
    sourceB.Stop();

        fadeCoroutine = null;
    }
}