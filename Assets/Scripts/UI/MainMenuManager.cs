using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;
using System.Collections;

public class MainMenuManager : MonoBehaviour
{
    [Header("Menu Panels")]
    public GameObject mainPanel;
    public GameObject levelPanel;

    [Header("Main Menu Buttons")]
    public Button[] mainButtons;

    [Header("Level Menu Buttons")]
    public Button[] levelButtons;

    [Header("Button Appearance")]
    public Color selectedColor =
        new Color32(255, 210, 75, 255);

    public Color normalColor =
        new Color32(45, 50, 75, 220);

    public Color selectedTextColor = Color.black;
    public Color normalTextColor = Color.white;

    public float selectedScale = 1.12f;
    public float animationSpeed = 12f;

    [Header("BGM")]
    public AudioSource sourceA;
    public AudioSource sourceB;

    public AudioClip bgm1;
    public AudioClip bgm2;

    [Range(0f, 1f)]
    public float bgmVolume = 0.5f;
    [Range(0f, 1f)]
    public float bgm2Volume = 0.2f;

    public float crossFadeTime = 0.6f;

    [Header("Input")]
    public float stickThreshold = 0.65f;

    private int selectedIndex = 0;

    private bool isLevelMenu = false;
    private bool stickReady = true;
    private bool isStarting = false;

    private Coroutine musicCoroutine;

    private Button[] CurrentButtons
    {
        get
        {
            return isLevelMenu
                ? levelButtons
                : mainButtons;
        }
    }

    void Start()
    {
        // 初始顯示主選單
        mainPanel.SetActive(true);
        levelPanel.SetActive(false);

        selectedIndex = 0;
        isLevelMenu = false;

        // 初始化 BGM
        sourceA.clip = bgm1;
        sourceB.clip = bgm2;

        sourceA.loop = true;
        sourceB.loop = true;

        sourceA.volume = bgmVolume;
        sourceB.volume = 0f;

        if (bgm1 != null)
            sourceA.Play();

        if (bgm2 != null)
            sourceB.Play();

        PrepareButtons(mainButtons);
        PrepareButtons(levelButtons);

        RefreshSelection(true);
    }

    void PrepareButtons(Button[] buttons)
    {
        foreach (Button button in buttons)
        {
            if (button == null)
                continue;

            button.transition =
                Selectable.Transition.None;

            Navigation navigation =
                button.navigation;

            navigation.mode =
                Navigation.Mode.None;

            button.navigation = navigation;

            button.transform.localScale =
                Vector3.one;
        }
    }

    void Update()
    {
        UpdateButtonAnimation();

        if (isStarting)
            return;

        // 場景切換期間禁止操作
        if (GameFlowManager.Instance != null &&
            GameFlowManager.Instance.IsLoading)
        {
            return;
        }

        HandleInput();
    }

    void HandleInput()
    {
        bool up = false;
        bool down = false;
        bool confirm = false;
        bool cancel = false;

        // 鍵盤操作
        Keyboard kb = Keyboard.current;

        if (kb != null)
        {
            up =
                kb.upArrowKey.wasPressedThisFrame ||
                kb.wKey.wasPressedThisFrame;

            down =
                kb.downArrowKey.wasPressedThisFrame ||
                kb.sKey.wasPressedThisFrame;

            confirm =
                kb.enterKey.wasPressedThisFrame ||
                kb.spaceKey.wasPressedThisFrame;

            cancel =
                kb.escapeKey.wasPressedThisFrame;
        }

        // P201BK 手把操作
        Gamepad pad = Gamepad.current;

        if (pad != null)
        {
            up |= pad.dpad.up.wasPressedThisFrame;
            down |= pad.dpad.down.wasPressedThisFrame;

            confirm |=
                pad.buttonSouth.wasPressedThisFrame;

            cancel |=
                pad.buttonEast.wasPressedThisFrame;

            float stickY =
                pad.leftStick.ReadValue().y;

            // 搖桿回到中央才能再次切換
            if (Mathf.Abs(stickY) < 0.3f)
                stickReady = true;

            if (stickReady)
            {
                if (stickY > stickThreshold)
                {
                    up = true;
                    stickReady = false;
                }
                else if (stickY < -stickThreshold)
                {
                    down = true;
                    stickReady = false;
                }
            }
        }

        if (cancel)
        {
            if (isLevelMenu)
                ReturnToMainMenu();

            return;
        }

        if (up)
        {
            MoveSelection(-1);
        }
        else if (down)
        {
            MoveSelection(1);
        }
        else if (confirm)
        {
            ConfirmSelection();
        }
    }

    // 上下切換選項
    void MoveSelection(int direction)
    {
        int count = CurrentButtons.Length;

        if (count == 0)
            return;

        selectedIndex =
            (selectedIndex + direction + count)
            % count;

        RefreshSelection(false);

        // 只有第一頁切換音樂
        if (!isLevelMenu)
        {
            ChangeBGM(selectedIndex == 0);
        }
    }

    // 更新按鈕顏色及文字
    void RefreshSelection(bool immediate)
    {
        Button[] buttons = CurrentButtons;

        for (int i = 0; i < buttons.Length; i++)
        {
            Button button = buttons[i];

            if (button == null)
                continue;

            bool selected = i == selectedIndex;

            if (button.image != null)
            {
                button.image.color =
                    selected
                    ? selectedColor
                    : normalColor;
            }

            TMP_Text text =
                button.GetComponentInChildren<TMP_Text>(
                    true);

            if (text != null)
            {
                text.color =
                    selected
                    ? selectedTextColor
                    : normalTextColor;
            }

            if (immediate)
            {
                button.transform.localScale =
                    Vector3.one *
                    (selected ? selectedScale : 1f);
            }
        }
    }

    // 平滑縮放按鈕
    void UpdateButtonAnimation()
    {
        Button[] buttons = CurrentButtons;

        for (int i = 0; i < buttons.Length; i++)
        {
            if (buttons[i] == null)
                continue;

            float scale =
                i == selectedIndex
                ? selectedScale
                : 1f;

            Vector3 targetScale =
                Vector3.one * scale;

            Transform button =
                buttons[i].transform;

            button.localScale = Vector3.Lerp(
                button.localScale,
                targetScale,
                animationSpeed *
                Time.unscaledDeltaTime
            );
        }
    }

    // 確認目前選項
    void ConfirmSelection()
    {
        if (!isLevelMenu)
        {
            switch (selectedIndex)
            {
                case 0:
                    BeginGame(0);
                    break;

                case 1:
                    OpenLevelMenu();
                    break;
            }
        }
        else
        {
            switch (selectedIndex)
            {
                case 0:
                    BeginGame(1);
                    break;

                case 1:
                    BeginGame(2);
                    break;

                case 2:
                    ReturnToMainMenu();
                    break;
            }
        }
    }

    // 開啟關卡選擇
    void OpenLevelMenu()
    {
        isLevelMenu = true;
        selectedIndex = 0;

        mainPanel.SetActive(false);
        levelPanel.SetActive(true);

        RefreshSelection(true);
    }

    // 返回第一頁
    void ReturnToMainMenu()
    {
        isLevelMenu = false;

        // 保持選取「選擇關卡遊玩」
        selectedIndex = 1;

        mainPanel.SetActive(true);
        levelPanel.SetActive(false);

        RefreshSelection(true);
    }

    // 開始指定關卡
    void BeginGame(int level)
    {
        if (isStarting)
            return;

        GameFlowManager flow =
            GameFlowManager.Instance;

        if (flow == null)
        {
            Debug.LogError(
                "找不到 GameFlowManager！");

            return;
        }

        isStarting = true;

        switch (level)
        {
            case 0:
                flow.StartGame();
                break;

            case 1:
                flow.StartTreasure();
                break;

            case 2:
                flow.StartForest();
                break;
        }

        // 成功啟動切換才淡出音樂
        if (flow.IsLoading)
        {
            FadeMusic(0f, 0f);
        }
        else
        {
            isStarting = false;
        }
    }

    // 根據目前選項切換 BGM
    void ChangeBGM(bool playFirst)
    {
        float targetA =
            playFirst ? bgmVolume : 0f;

        float targetB =
            playFirst ? 0f : bgm2Volume;

        FadeMusic(targetA, targetB);
    }

    // 開始音量漸變
    void FadeMusic(float targetA, float targetB)
    {
        if (musicCoroutine != null)
            StopCoroutine(musicCoroutine);

        musicCoroutine = StartCoroutine(
            CrossFade(targetA, targetB));
    }

    // 平滑交叉淡入淡出
    IEnumerator CrossFade(
        float targetA,
        float targetB)
    {
        float startA = sourceA.volume;
        float startB = sourceB.volume;

        float timer = 0f;

        while (timer < crossFadeTime)
        {
            timer += Time.unscaledDeltaTime;

            float t = Mathf.Clamp01(
                timer / crossFadeTime);

            t = Mathf.SmoothStep(0f, 1f, t);

            sourceA.volume =
                Mathf.Lerp(startA, targetA, t);

            sourceB.volume =
                Mathf.Lerp(startB, targetB, t);

            yield return null;
        }

        sourceA.volume = targetA;
        sourceB.volume = targetB;

        musicCoroutine = null;
    }
}