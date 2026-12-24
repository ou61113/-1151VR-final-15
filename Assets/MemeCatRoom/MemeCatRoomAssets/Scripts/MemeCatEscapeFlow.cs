using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

// 一道選擇題：題目、選項、正確答案是第幾個（從 0 開始數）
[Serializable]
public class MemeCatQuestion
{
    [TextArea(2, 4)] public string question;
    public string[] options;
    [Tooltip("正確答案是第幾個選項：0 = 第一個、1 = 第二個、2 = 第三個")]
    public int answer;

    public MemeCatQuestion() { }
    public MemeCatQuestion(string q, int a, params string[] opts) { question = q; answer = a; options = opts; }
}

// 掛在 MemeCatRoom 上，負責整個逃脫流程：
// 找齊貓 → 迷因問答 → 拿到鑰匙 → 打開寶箱 → 最終題 → 出口打開 → 逃脫
public class MemeCatEscapeFlow : MonoBehaviour
{
    public static MemeCatEscapeFlow Instance { get; private set; }

    public enum Stage { Collecting, KeyQuiz, FindChest, FinalQuiz, Escape, Done }

    [Header("目前進度（遊戲中自動變化，不用改）")]
    public Stage stage = Stage.Collecting;

    [Header("貓咪全找到後的題目：全部答對拿到鑰匙")]
    public List<MemeCatQuestion> keyQuestions = new List<MemeCatQuestion>
    {
        new MemeCatQuestion("鍋子裡的迷因貓是什麼顏色？", 0, "橘白色", "黑白色", "灰色"),
        new MemeCatQuestion("哪一隻迷因貓把自己變成了水果？", 1, "貝果貓", "蘋果貓", "肌肉貓"),
        new MemeCatQuestion("OIIA OIIA 迷因裡的貓咪在做什麼？", 2, "睡覺", "吃罐罐", "一直旋轉"),
    };

    [Header("寶箱裡的最終題目：答對就能逃出")]
    public List<MemeCatQuestion> finalQuestions = new List<MemeCatQuestion>
    {
        new MemeCatQuestion("電腦椅上的那隻貓，頭上出現了什麼？", 1, "一顆愛心", "讀取中的轉圈圖示", "一個問號"),
    };

    [Header("提示")]
    [Tooltip("遊戲開始幾秒後，迷因貓頭上才出現星星提示（180 = 3 分鐘）")]
    public float catHintDelay = 180f;

    [Header("作答方式")]
    [Tooltip("上下選答案、確定鍵送出。鍵盤：↑↓ 或 W／S 選擇，Enter 或空白鍵確定。手把：十字鍵或左搖桿上下選擇，A 鍵（PS 是 ✕）確定")]
    public bool answerByDirection = true;
    [Tooltip("也可以用視線盯著答案作答")]
    public bool answerByGaze = false;

    [Header("答題時暫停走路")]
    [Tooltip("答題時把 VRPlayer 固定在原地，不管隊友用哪種方式讓角色移動都有效")]
    public bool lockPlayerDuringQuiz = true;
    [Tooltip("（選填）答題時要暫時關掉的走路腳本。不要放負責轉頭看的腳本")]
    public Behaviour[] pauseDuringQuiz;

    [Header("場景物件（MemeCat 選單會自動填好）")]
    public Transform chest;
    public Transform door;
    public GameObject chestMarker;
    public TMP_FontAsset font;          // 中文題目要放中文字型，例如 GenSenRounded2TW-B SDF
    public Material uiMaterial;

    [Header("音效（可留空）")]
    public AudioClip correctSound;
    public AudioClip wrongSound;
    public AudioClip unlockSound;
    public AudioClip escapeSound;

    [Header("逃脫之後")]
    [Tooltip("備用：專案裡沒有 GameFlowManager 時才會用到。有 GameFlowManager 就留空")]
    public string nextSceneName = "";
    public float nextSceneDelay = 3f;

    MemeCatGaze gaze;
    GameObject panel;
    TextMeshPro titleText, questionText, feedbackText;
    readonly List<MemeCatGazeButton> buttons = new List<MemeCatGazeButton>();
    readonly List<TextMeshPro> buttonTexts = new List<TextMeshPro>();
    GameObject selector;                // 指著目前選項的小箭頭
    int selected;                       // 目前選到第幾個選項
    float inputCooldownUntil;
    bool stickHeld;
    static Mesh arrowMesh;
    bool[] pausedWasEnabled;
    readonly List<Transform> lockedBodies = new List<Transform>();
    readonly List<Vector3> lockedPositions = new List<Vector3>();

    const float OptionWidth = 1.3f, OptionHeight = 0.16f, OptionTop = 0.08f, OptionGap = 0.19f;
    List<MemeCatQuestion> currentList;
    int qIndex;
    Action onQuizDone;
    bool busy;
    string flashMsg;
    float flashUntil;
    bool hintAnnounced;

    static readonly Color Gold = new Color(1f, 0.85f, 0.4f);
    static readonly Color Good = new Color(0.5f, 1f, 0.55f);
    static readonly Color Bad = new Color(1f, 0.45f, 0.45f);

    // ───────────────────────── 生命週期 ─────────────────────────
    void Awake() { Instance = this; }
    void OnDestroy() { if (Instance == this) Instance = null; }
    void OnEnable() { MemeCatCollectible.OnAllCollected += HandleAllCats; }
    void OnDisable() { MemeCatCollectible.OnAllCollected -= HandleAllCats; }

    void Start()
    {
        gaze = FindAnyObjectByType<MemeCatGaze>();
        if (chestMarker != null) chestMarker.SetActive(false);
    }

    void Update()
    {
        if (chestMarker != null && chestMarker.activeSelf)
            chestMarker.transform.Rotate(0f, 90f * Time.deltaTime, 0f, Space.World);

        // 時間到、貓還沒找齊：提醒玩家星星提示出現了
        if (!hintAnnounced && stage == Stage.Collecting && Time.timeSinceLevelLoad >= catHintDelay)
        {
            hintAnnounced = true;
            Flash("HINT: FOLLOW THE STARS!", 3f);
        }
        UpdateHud();

        if (panel != null && answerByDirection && !busy && Time.time >= inputCooldownUntil)
        {
            var q = currentList[qIndex];
            int n = q.options != null ? Mathf.Min(q.options.Length, buttons.Count) : 0;
            if (n > 0)
            {
                int move = ReadUpDown();
                if (move != 0)
                {
                    selected = (selected + move + n) % n;
                    Highlight();
                }
                if (ReadConfirm()) Choose(selected);
            }
        }
    }

    // 答題期間把玩家固定在原地（在隊友的移動腳本之後執行，把位置拉回來）
    void LateUpdate()
    {
        for (int i = 0; i < lockedBodies.Count; i++)
        {
            var t = lockedBodies[i];
            if (t == null || (t.position - lockedPositions[i]).sqrMagnitude < 0.000001f) continue;

            var cc = t.GetComponent<CharacterController>();
            if (cc != null && cc.enabled)
            {
                cc.enabled = false;
                t.position = lockedPositions[i];
                cc.enabled = true;
            }
            else t.position = lockedPositions[i];

            var rb = t.GetComponent<Rigidbody>();
            if (rb != null && !rb.isKinematic)
            {
                rb.position = lockedPositions[i];
                rb.linearVelocity = Vector3.zero;
            }
        }
    }

    // 讀取上下：鍵盤 ↑↓／W S、手把十字鍵、左搖桿。往上回傳 -1、往下回傳 +1、沒按回傳 0
    int ReadUpDown()
    {
        int d = 0;
        float stickY = 0f;
#if ENABLE_INPUT_SYSTEM
        var kb = UnityEngine.InputSystem.Keyboard.current;
        if (kb != null)
        {
            if (kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame) d = -1;
            else if (kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame) d = 1;
        }
        var gp = UnityEngine.InputSystem.Gamepad.current;
        if (gp != null)
        {
            if (d == 0)
            {
                if (gp.dpad.up.wasPressedThisFrame) d = -1;
                else if (gp.dpad.down.wasPressedThisFrame) d = 1;
            }
            stickY = gp.leftStick.ReadValue().y;
        }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
        if (d == 0)
        {
            if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W)) d = -1;
            else if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S)) d = 1;
        }
        if (Mathf.Abs(stickY) < 0.1f) stickY = Input.GetAxisRaw("Vertical");
#endif
        // 搖桿要先回到中間，才能再移動一格
        if (Mathf.Abs(stickY) < 0.3f) stickHeld = false;
        if (d == 0 && !stickHeld && Mathf.Abs(stickY) >= 0.6f) d = stickY > 0f ? -1 : 1;
        if (d != 0) stickHeld = true;
        return d;
    }

    // 確定鍵：Enter／空白鍵、手把 A 鍵（PS 的 ✕）
    static bool ReadConfirm()
    {
#if ENABLE_INPUT_SYSTEM
        var kb = UnityEngine.InputSystem.Keyboard.current;
        if (kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame)) return true;
        var gp = UnityEngine.InputSystem.Gamepad.current;
        if (gp != null && gp.buttonSouth.wasPressedThisFrame) return true;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) ||
            Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.JoystickButton0)) return true;
#endif
        return false;
    }

    // ───────────────────────── 流程 ─────────────────────────
    void HandleAllCats()
    {
        if (stage != Stage.Collecting) return;
        StartCoroutine(BeginKeyQuiz());
    }

    IEnumerator BeginKeyQuiz()
    {
        Flash("ALL CATS FOUND!", 1.5f);
        yield return new WaitForSeconds(1.5f);
        stage = Stage.KeyQuiz;
        StartQuiz(keyQuestions, OnKeyQuizDone);
    }

    void OnKeyQuizDone()
    {
        stage = Stage.FindChest;
        Play(unlockSound);
        Flash("YOU GOT THE KEY!", 2.5f);
        if (chestMarker != null) chestMarker.SetActive(true);
    }

    public bool CanUse(MemeCatFlowTarget.Kind kind)
    {
        if (kind == MemeCatFlowTarget.Kind.Chest) return stage == Stage.Collecting || stage == Stage.FindChest;
        return stage == Stage.Escape;
    }

    public void OnTargetSelected(MemeCatFlowTarget.Kind kind)
    {
        if (kind == MemeCatFlowTarget.Kind.Chest)
        {
            if (stage == Stage.Collecting) { Flash("LOCKED! FIND ALL THE CATS FIRST", 2.5f); return; }
            if (stage == Stage.FindChest) StartCoroutine(OpenChest());
        }
        else if (kind == MemeCatFlowTarget.Kind.Exit && stage == Stage.Escape)
        {
            StartCoroutine(EscapeRoutine());
        }
    }

    IEnumerator OpenChest()
    {
        stage = Stage.FinalQuiz;
        if (chestMarker != null) chestMarker.SetActive(false);
        Play(unlockSound);

        if (chest != null)
        {
            float s = chest.lossyScale.y;
            var glow = new GameObject("ChestGlow").AddComponent<Light>();
            glow.transform.position = chest.position + Vector3.up * 1.0f * s;
            glow.type = LightType.Point;
            glow.color = Gold;
            glow.range = 5f * s;

            Quaternion baseRot = chest.rotation;
            for (float t = 0; t < 1f; t += Time.deltaTime)
            {
                chest.rotation = baseRot * Quaternion.Euler(0f, 0f, Mathf.Sin(t * 40f) * 4f * (1f - t));
                glow.intensity = Mathf.Lerp(0f, 4f, t);
                yield return null;
            }
            chest.rotation = baseRot;
        }
        yield return new WaitForSeconds(0.3f);
        StartQuiz(finalQuestions, OnFinalDone);
    }

    void OnFinalDone()
    {
        stage = Stage.Escape;
        StartCoroutine(OpenDoor());
    }

    IEnumerator OpenDoor()
    {
        Play(unlockSound);
        if (door == null) yield break;

        float s = door.lossyScale.y;

        // 門後面的白色光門：盯著它就能逃脫
        var portal = GameObject.CreatePrimitive(PrimitiveType.Quad);
        portal.name = "ExitPortal";
        Destroy(portal.GetComponent<MeshCollider>());
        var col = portal.AddComponent<BoxCollider>();
        col.isTrigger = true;
        col.size = new Vector3(1f, 1f, 0.2f);
        portal.transform.position = door.position + door.forward * 0.03f * s + Vector3.up * 1.05f * s;
        portal.transform.rotation = Quaternion.LookRotation(-door.forward);
        portal.transform.localScale = new Vector3(1.0f * s, 2.0f * s, 1f);
        var pr = portal.GetComponent<Renderer>();
        if (uiMaterial != null) pr.sharedMaterial = uiMaterial;
        SetColor(pr, new Color(1f, 0.97f, 0.85f));
        portal.AddComponent<MemeCatFlowTarget>().kind = MemeCatFlowTarget.Kind.Exit;

        var light = new GameObject("PortalLight").AddComponent<Light>();
        light.transform.position = portal.transform.position + door.forward * 0.6f * s;
        light.type = LightType.Point;
        light.color = new Color(1f, 0.95f, 0.8f);
        light.range = 6f * s;
        light.intensity = 3f;

        // 門慢慢沉進地板
        Vector3 start = door.position;
        Vector3 end = start - Vector3.up * 2.4f * s;
        for (float t = 0; t < 1f; t += Time.deltaTime / 2f)
        {
            door.position = Vector3.Lerp(start, end, Mathf.SmoothStep(0f, 1f, t));
            yield return null;
        }
        door.position = end;
    }

    IEnumerator EscapeRoutine()
    {
        stage = Stage.Done;
        Play(escapeSound);
        Debug.Log("[MemeCat] 逃脫成功！");

        // 先讓玩家看幾秒「YOU ESCAPED!」
        yield return new WaitForSeconds(nextSceneDelay);

        // 交給團隊的 GameFlowManager：Level1 → Transition → Level2
        if (GameFlowManager.Instance != null)
        {
            GameFlowManager.Instance.CompleteLevel();
            yield break;
        }

        // 備用：專案裡沒有 GameFlowManager 時，才用 Next Scene Name 直接切場景
        if (string.IsNullOrEmpty(nextSceneName)) yield break;
        if (!Application.CanStreamedLevelBeLoaded(nextSceneName))
        {
            Debug.LogWarning($"[MemeCat] 找不到場景 {nextSceneName}，請確認它有加進 Build Profiles 的場景清單。");
            yield break;
        }
        SceneManager.LoadScene(nextSceneName);
    }

    // ───────────────────────── 題目面板 ─────────────────────────
    void StartQuiz(List<MemeCatQuestion> list, Action done)
    {
        if (list == null || list.Count == 0) { done?.Invoke(); return; }
        currentList = list;
        qIndex = 0;
        onQuizDone = done;
        BuildPanel();
        ShowCurrent();
        PauseMovement(true);
        LockPlayer(true);
    }

    void LockPlayer(bool on)
    {
        lockedBodies.Clear();
        lockedPositions.Clear();
        if (!on || !lockPlayerDuringQuiz) return;

        var vr = GameObject.Find("VRPlayer");
        if (vr == null) return;
        AddLock(vr.transform);
        foreach (var cc in vr.GetComponentsInChildren<CharacterController>()) AddLock(cc.transform);
        foreach (var rb in vr.GetComponentsInChildren<Rigidbody>()) AddLock(rb.transform);
    }

    void AddLock(Transform t)
    {
        if (lockedBodies.Contains(t)) return;
        lockedBodies.Add(t);
        lockedPositions.Add(t.position);
    }

    // 答題期間關掉走路腳本，答完恢復原本的開關狀態
    void PauseMovement(bool pause)
    {
        if (pauseDuringQuiz == null) return;
        if (pause)
        {
            pausedWasEnabled = new bool[pauseDuringQuiz.Length];
            for (int i = 0; i < pauseDuringQuiz.Length; i++)
            {
                var b = pauseDuringQuiz[i];
                if (b == null) continue;
                pausedWasEnabled[i] = b.enabled;
                b.enabled = false;

                // 有剛體的話順便停住，避免暫停時還在滑動
                var rb = b.GetComponentInParent<Rigidbody>();
                if (rb != null && !rb.isKinematic)
                {
                    rb.linearVelocity = Vector3.zero;
                    rb.angularVelocity = Vector3.zero;
                }
            }
        }
        else if (pausedWasEnabled != null)
        {
            for (int i = 0; i < pauseDuringQuiz.Length && i < pausedWasEnabled.Length; i++)
                if (pauseDuringQuiz[i] != null) pauseDuringQuiz[i].enabled = pausedWasEnabled[i];
            pausedWasEnabled = null;
        }
    }

    void BuildPanel()
    {
        if (panel != null) Destroy(panel);
        buttons.Clear();
        buttonTexts.Clear();

        Transform cam = Camera.main != null ? Camera.main.transform : (gaze != null ? gaze.transform : null);
        if (cam == null) { Debug.LogWarning("[MemeCat] 找不到攝影機，無法顯示題目。"); return; }

        Vector3 fwd = cam.forward;
        fwd.y = 0f;
        if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward;
        fwd.Normalize();

        panel = new GameObject("MemeCatQuizPanel");
        panel.transform.position = cam.position + fwd * 1.8f;
        panel.transform.rotation = Quaternion.LookRotation(fwd);

        MakeQuad(panel.transform, "Background", new Vector3(0f, -0.06f, 0.02f), new Vector2(1.75f, 1.5f), new Color(0.12f, 0.1f, 0.18f), false);
        titleText = MakeText(panel.transform, "Title", new Vector3(0f, 0.6f, -0.01f), new Vector2(1.5f, 0.12f), 0.6f, Gold);
        questionText = MakeText(panel.transform, "Question", new Vector3(0f, 0.37f, -0.01f), new Vector2(1.55f, 0.28f), 0.85f, Color.white);
        feedbackText = MakeText(panel.transform, "Feedback", new Vector3(0f, -0.68f, -0.01f), new Vector2(1.5f, 0.12f), 0.6f, Color.white);

        for (int i = 0; i < 4; i++)
        {
            float y = OptionTop - i * OptionGap;
            var q = MakeQuad(panel.transform, $"Option{i}", new Vector3(0f, y, 0f), new Vector2(OptionWidth, OptionHeight), Color.white, true);
            buttons.Add(q.AddComponent<MemeCatGazeButton>());
            buttonTexts.Add(MakeText(panel.transform, $"OptionText{i}", new Vector3(0f, y, -0.01f), new Vector2(OptionWidth - 0.08f, OptionHeight), 0.7f, Color.white));
        }

        // 指著目前選項的箭頭（朝右）
        selector = MakeArrow(panel.transform, new Vector3(-OptionWidth / 2f - 0.07f, OptionTop, -0.012f), -90f);
    }

    // 把目前選到的選項變亮，箭頭移過去
    void Highlight()
    {
        for (int i = 0; i < buttons.Count; i++)
            buttons[i].SetColor(i == selected ? buttons[i].hoverColor : buttons[i].normalColor);
        if (selector != null)
        {
            var p = selector.transform.localPosition;
            selector.transform.localPosition = new Vector3(p.x, OptionTop - selected * OptionGap, p.z);
            selector.SetActive(answerByDirection);
        }
    }

    // 按鈕左邊的小三角形箭頭（用網格畫，不靠字型，所以不會變成方塊）
    GameObject MakeArrow(Transform parent, Vector3 localPos, float angle)
    {
        if (arrowMesh == null)
        {
            arrowMesh = new Mesh { name = "MemeCatArrow" };
            arrowMesh.vertices = new[] { new Vector3(0f, 0.5f, 0f), new Vector3(0.45f, -0.35f, 0f), new Vector3(-0.45f, -0.35f, 0f) };
            arrowMesh.triangles = new[] { 0, 1, 2, 0, 2, 1 };   // 正反兩面都畫
            arrowMesh.RecalculateNormals();
            arrowMesh.RecalculateBounds();
        }
        var go = new GameObject("Arrow");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
        go.transform.localScale = Vector3.one * 0.08f;
        go.AddComponent<MeshFilter>().sharedMesh = arrowMesh;
        var r = go.AddComponent<MeshRenderer>();
        if (uiMaterial != null) r.sharedMaterial = uiMaterial;
        SetColor(r, Gold);
        return go;
    }

    void ShowCurrent()
    {
        if (panel == null) return;
        var q = currentList[qIndex];
        string title = stage == Stage.FinalQuiz ? "最終題" : "迷因貓問答";
        titleText.text = $"{title}  {qIndex + 1}/{currentList.Count}";
        questionText.text = q.question;
        feedbackText.text = answerByDirection
            ? (answerByGaze ? "上下鍵選擇、Enter 或 A 鍵確定，也可以盯著答案" : "上下鍵選擇，Enter 或手把 A 鍵確定")
            : "盯著答案就能選擇";
        feedbackText.color = Color.white;

        for (int i = 0; i < buttons.Count; i++)
        {
            bool on = q.options != null && i < q.options.Length;
            buttons[i].gameObject.SetActive(on);
            buttonTexts[i].gameObject.SetActive(on);
            if (!on) continue;
            buttonTexts[i].text = $"{(char)('A' + i)}. {q.options[i]}";
            int idx = i;
            buttons[i].onSelect = () => Choose(idx);
            buttons[i].interactable = answerByGaze;
        }
        selected = 0;
        Highlight();
        busy = false;
    }

    void Choose(int i)
    {
        if (busy) return;
        var q = currentList[qIndex];
        if (i == q.answer)
        {
            busy = true;
            feedbackText.text = "答對了！";
            feedbackText.color = Good;
            Play(correctSound);
            StartCoroutine(NextQuestion());
        }
        else
        {
            feedbackText.text = "不對喔，再想想看～";
            feedbackText.color = Bad;
            Play(wrongSound);
            inputCooldownUntil = Time.time + 0.4f;
        }
    }

    IEnumerator NextQuestion()
    {
        foreach (var b in buttons) b.interactable = false;
        yield return new WaitForSeconds(1.2f);
        qIndex++;
        if (qIndex < currentList.Count)
        {
            ShowCurrent();
        }
        else
        {
            Destroy(panel);
            panel = null;
            PauseMovement(false);
            LockPlayer(false);
            onQuizDone?.Invoke();
        }
    }

    // ───────────────────────── 小工具 ─────────────────────────
    void UpdateHud()
    {
        if (gaze == null || gaze.hudText == null) return;
        string s;
        if (Time.time < flashUntil) s = flashMsg;
        else
        {
            switch (stage)
            {
                case Stage.Collecting: s = $"MEME CATS {MemeCatCollectible.Collected}/{MemeCatCollectible.Total}"; break;
                case Stage.FindChest: s = "FIND THE TREASURE CHEST"; break;
                case Stage.Escape: s = "LOOK AT THE LIGHT TO ESCAPE"; break;
                case Stage.Done: s = "YOU ESCAPED!"; break;
                default: s = ""; break;
            }
        }
        if (gaze.hudText.text != s) gaze.hudText.text = s;
    }

    void Flash(string msg, float seconds)
    {
        flashMsg = msg;
        flashUntil = Time.time + seconds;
    }

    void Play(AudioClip clip)
    {
        if (clip == null) return;
        Vector3 pos = Camera.main != null ? Camera.main.transform.position : transform.position;
        AudioSource.PlayClipAtPoint(clip, pos);
    }

    GameObject MakeQuad(Transform parent, string name, Vector3 localPos, Vector2 size, Color color, bool clickable)
    {
        var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
        q.name = name;
        Destroy(q.GetComponent<MeshCollider>());
        if (clickable)
        {
            var c = q.AddComponent<BoxCollider>();
            c.isTrigger = true;
            c.size = new Vector3(1f, 1f, 0.05f);
        }
        q.transform.SetParent(parent, false);
        q.transform.localPosition = localPos;
        q.transform.localScale = new Vector3(size.x, size.y, 1f);
        var r = q.GetComponent<Renderer>();
        if (uiMaterial != null) r.sharedMaterial = uiMaterial;
        SetColor(r, color);
        return q;
    }

    TextMeshPro MakeText(Transform parent, string name, Vector3 localPos, Vector2 size, float fontSize, Color color)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        var t = go.AddComponent<TextMeshPro>();
        if (font != null) t.font = font;
        t.fontSize = fontSize;
        t.color = color;
        t.alignment = TextAlignmentOptions.Center;
        t.rectTransform.sizeDelta = size;
        return t;
    }

    static void SetColor(Renderer r, Color c)
    {
        var mpb = new MaterialPropertyBlock();
        r.GetPropertyBlock(mpb);
        mpb.SetColor("_BaseColor", c);
        mpb.SetColor("_Color", c);
        r.SetPropertyBlock(mpb);
    }
}