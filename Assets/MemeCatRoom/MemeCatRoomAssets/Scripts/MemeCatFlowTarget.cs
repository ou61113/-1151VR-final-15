using UnityEngine;

// 掛在寶箱（Chest）和出口光門（Exit）上，盯著看就會通知 MemeCatEscapeFlow
public class MemeCatFlowTarget : MonoBehaviour, IMemeCatGazeTarget
{
    public enum Kind { Chest, Exit }
    public Kind kind;

    Vector3 baseScale;

    public bool CanGaze => MemeCatEscapeFlow.Instance != null && MemeCatEscapeFlow.Instance.CanUse(kind);
    public float GazeTime => -1f;

    void Awake()
    {
        baseScale = transform.localScale;
    }

    public void SetGazeProgress(float t)
    {
        transform.localScale = baseScale * (1f + 0.06f * t);
    }

    public void OnGazeSelect()
    {
        transform.localScale = baseScale;
        if (MemeCatEscapeFlow.Instance != null) MemeCatEscapeFlow.Instance.OnTargetSelected(kind);
    }
}
