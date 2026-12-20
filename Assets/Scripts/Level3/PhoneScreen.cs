using UnityEngine;

public class PhoneScreen : MonoBehaviour
{
    [Header("Screen")]
    public Renderer screenRenderer;

    // 更換手機螢幕材質
    public void SetScreen(Material material)
    {
        if (screenRenderer == null || material == null)
            return;

        screenRenderer.sharedMaterial = material;
    }

    // 顯示或隱藏螢幕
    public void SetScreenVisible(bool visible)
    {
        if (screenRenderer != null)
            screenRenderer.enabled = visible;
    }
}