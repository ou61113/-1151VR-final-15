using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class VRScreenFade : MonoBehaviour
{
    public static VRScreenFade Instance { get; private set; }

    [Header("UI")]
    public CanvasGroup canvasGroup;
    public Image fadeImage;

    [Header("Fade Settings")]
    public float fadeOutTime = 0.8f;
    public float fadeInTime = 1f;

    public bool IsFading { get; private set; }
    // 控制結局白光的透明度
    public void SetEndingWhite(float alpha)
    {
        fadeImage.color = Color.white;

        canvasGroup.alpha = Mathf.Clamp01(alpha);
    }

// 取得目前白光透明度
    public float GetFadeAlpha()
    {
        return canvasGroup.alpha;
    }

    void Awake()
    {
        Instance = this;

        // 若正在切換場景，新場景一開始保持遮蔽
        GameFlowManager flow = GameFlowManager.Instance;

        if (flow != null && flow.IsLoading)
        {
            SetImmediate(1f, flow.FadeColor);
        }
        else
        {
            SetImmediate(0f, Color.black);
        }
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    // 直接設定黑幕透明度與顏色
    public void SetImmediate(float alpha, Color color)
    {
        color.a = 1f;
        fadeImage.color = color;
        canvasGroup.alpha = alpha;
    }

    // 淡出遊戲畫面
    public IEnumerator FadeOut(Color color)
    {
        color.a = 1f;
        fadeImage.color = color;

        yield return FadeTo(1f, fadeOutTime);
    }

    // 淡入遊戲畫面
    public IEnumerator FadeIn()
    {
        yield return FadeTo(0f, fadeInTime);
    }

    IEnumerator FadeTo(float target, float duration)
    {
        IsFading = true;

        float start = canvasGroup.alpha;
        float timer = 0f;

        while (timer < duration)
        {
            timer += Time.unscaledDeltaTime;

            float t = timer / duration;

            canvasGroup.alpha =
                Mathf.SmoothStep(start, target, t);

            yield return null;
        }

        canvasGroup.alpha = target;

        IsFading = false;
    }
}