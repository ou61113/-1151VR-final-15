using System;
using UnityEngine;

// 題目面板上的答案按鈕（由 MemeCatEscapeFlow 在遊戲中自動產生，不用手動掛）
public class MemeCatGazeButton : MonoBehaviour, IMemeCatGazeTarget
{
    public Action onSelect;
    public bool interactable = true;
    public Color normalColor = new Color(0.24f, 0.2f, 0.34f);
    public Color hoverColor = new Color(0.95f, 0.55f, 0.75f);

    Renderer rend;
    MaterialPropertyBlock mpb;

    public bool CanGaze => interactable && isActiveAndEnabled;
    public float GazeTime => 1.2f;   // 選答案比收集貓快一點

    void Awake()
    {
        rend = GetComponent<Renderer>();
        mpb = new MaterialPropertyBlock();
        SetColor(normalColor);
    }

    // 盯著的時候按鈕會從深紫慢慢變成粉紅，變滿就選定
    public void SetGazeProgress(float t) => SetColor(Color.Lerp(normalColor, hoverColor, t));

    public void OnGazeSelect()
    {
        SetColor(normalColor);
        onSelect?.Invoke();
    }

    public void SetColor(Color c)
    {
        if (rend == null) return;
        rend.GetPropertyBlock(mpb);
        mpb.SetColor("_BaseColor", c);
        mpb.SetColor("_Color", c);
        rend.SetPropertyBlock(mpb);
    }
}
