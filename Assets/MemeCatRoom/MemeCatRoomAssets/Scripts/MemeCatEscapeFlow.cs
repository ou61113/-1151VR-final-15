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
        new MemeCatQuestion("What color is the meme cat in the cooking pot?", 0, "Orange & white", "Black & white", "Gray"),
        new MemeCatQuestion("Which meme cat turned itself into a fruit?", 1, "Bagel cat", "Apple cat", "Muscle cat"),
        new MemeCatQuestion("What does the cat do in the OIIA OIIA meme?", 2, "Sleeps", "Eats snacks", "Keeps spinning"),
    };

    [Header("寶箱裡的最終題目：答對就能逃出")]
    public List<MemeCatQuestion> finalQuestions = new List<MemeCatQuestion>
    {
        new MemeCatQuestion("What appeared on the head of the cat on the computer chair?", 1, "A heart", "A loading icon", "A question mark"),
    };

    [Header("提示")]
    [Tooltip("遊戲開始幾秒後，迷因貓頭上才出現星星提示（180 = 3 分鐘）")]
    public float catHintDelay = 180f;

    [Header("場景物件（MemeCat 選單會自動填好）")]
    public Transform chest;
    public Transform door;
    public GameObject chestMarker;
    public TMP_FontAsset font;          // 留空 = TextMeshPro 預設字型（英文沒問題）
    public Material uiMaterial;

    [Header("音效（可留空）")]
    public AudioClip correctSound;
    public AudioClip wrongSound;
    public AudioClip unlockSound;
    public AudioClip escapeSound;

    [Header("逃脫之後")]
    [Tooltip("逃脫後要切換的場景名稱（要先加進 Build Profiles 的場景清單），留空就停在原地")]
    public string nextSceneName = "";
    public float nextSceneDelay = 3f;

    MemeCatGaze gaze;
    GameObject panel;
    TextMeshPro titleText, questionText, feedbackText;
    readonly List<MemeCatGazeButton> buttons = new List<MemeCatGazeButton>();
    readonly List<TextMeshPro> buttonTexts = new List<TextMeshPro>();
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

        if (string.IsNullOrEmpty(nextSceneName)) yield break;
        if (!Application.CanStreamedLevelBeLoaded(nextSceneName))
        {
            Debug.LogWarning($"[MemeCat] 找不到場景 {nextSceneName}，請確認它有加進 Build Profiles 的場景清單。");
            yield break;
        }
        yield return new WaitForSeconds(nextSceneDelay);
        //SceneManager.LoadScene(nextSceneName);
        GameFlowManager.Instance.CompleteLevel();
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

        MakeQuad(panel.transform, "Background", new Vector3(0f, 0f, 0.02f), new Vector2(1.7f, 1.32f), new Color(0.12f, 0.1f, 0.18f), false);
        titleText    = MakeText(panel.transform, "Title",    new Vector3(0f, 0.52f, -0.01f), new Vector2(1.5f, 0.14f), 0.6f, Gold);
        questionText = MakeText(panel.transform, "Question", new Vector3(0f, 0.3f, -0.01f),  new Vector2(1.5f, 0.32f), 0.85f, Color.white);
        feedbackText = MakeText(panel.transform, "Feedback", new Vector3(0f, -0.56f, -0.01f), new Vector2(1.5f, 0.14f), 0.6f, Color.white);

        for (int i = 0; i < 3; i++)
        {
            float y = 0.04f - i * 0.2f;
            var q = MakeQuad(panel.transform, $"Option{i}", new Vector3(0f, y, 0f), new Vector2(1.3f, 0.16f), Color.white, true);
            buttons.Add(q.AddComponent<MemeCatGazeButton>());
            buttonTexts.Add(MakeText(panel.transform, $"OptionText{i}", new Vector3(0f, y, -0.01f), new Vector2(1.25f, 0.16f), 0.7f, Color.white));
        }
    }

    void ShowCurrent()
    {
        if (panel == null) return;
        var q = currentList[qIndex];
        string title = stage == Stage.FinalQuiz ? "FINAL QUESTION" : "MEME CAT QUIZ";
        titleText.text = $"{title}  {qIndex + 1}/{currentList.Count}";
        questionText.text = q.question;
        feedbackText.text = "Look at an answer to choose it";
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
            buttons[i].interactable = true;
        }
        busy = false;
    }

    void Choose(int i)
    {
        if (busy) return;
        var q = currentList[qIndex];
        if (i == q.answer)
        {
            busy = true;
            feedbackText.text = "Correct!";
            feedbackText.color = Good;
            Play(correctSound);
            StartCoroutine(NextQuestion());
        }
        else
        {
            feedbackText.text = "Nope, try again~";
            feedbackText.color = Bad;
            Play(wrongSound);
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
                case Stage.FindChest:  s = "FIND THE TREASURE CHEST"; break;
                case Stage.Escape:     s = "LOOK AT THE LIGHT TO ESCAPE"; break;
                case Stage.Done:       s = "YOU ESCAPED!"; break;
                default:               s = ""; break;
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
