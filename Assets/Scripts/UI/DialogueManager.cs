
using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;
using System;
using System.Collections;

[Serializable]
public class DialogueLine
{
    public string speaker;

    [TextArea(2, 5)]
    public string content;
}

[Serializable]
public class SpeakerAudio
{
    public string speakerName;
    public AudioClip audioClip;

    [Range(0f, 1f)]
    public float volume = 1f;
}

[DefaultExecutionOrder(100)]
public class DialogueManager : MonoBehaviour
{
    public static DialogueManager Instance
    { get; private set; }

    [Header("UI")]
    public GameObject dialoguePanel;
    public TMP_Text speakerText;
    public TMP_Text contentText;
    public TMP_Text continueText;

    [Header("Player")]
    public VRPlayerController playerController;

    [Header("Settings")]
    public float typingSpeed = 0.05f;

    [Header("Speaker Audio")]
    public AudioSource speakerAudioSource;

    public SpeakerAudio[] speakerAudios;

    private bool previousControlState;

    public bool IsPlaying { get; private set; }
    // 目前正在說話的角色
    public string CurrentSpeaker { get; private set; } = "";

// 目前文字是否正在逐字顯示
    public bool IsTyping => isTyping;

// 每次開始新的一句話時增加
    public int LineVersion { get; private set; }

    private DialogueLine[] lines;
    private int index;
    private bool isTyping;
    private bool lockPlayer;
    private int startFrame;

    private Coroutine typingCoroutine;
    // 自動播放功能
    private bool autoPlay;
    private float autoDelay;
    private float autoTimer;
    private Action onFinished;

    void Awake()
    {
        Instance = this;
        dialoguePanel.SetActive(false);
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    void Update()
    {
    // 場景轉換期間不處理字幕
    if (GameFlowManager.Instance != null &&
        GameFlowManager.Instance.IsLoading)
    {
        return;
    }

    if (!IsPlaying)
        return;

    // 避免觸發對話的按鍵同時跳過字幕
    if (Time.frameCount == startFrame)
        return;

    Gamepad pad = Gamepad.current;

    bool pressed = pad != null &&
        pad.buttonSouth.wasPressedThisFrame;

    // 電腦測試使用 Space
    if (Application.isEditor &&
        Keyboard.current != null)
    {
        pressed |= Keyboard.current.spaceKey
            .wasPressedThisFrame;
    }

    // 保留手動快速顯示及切換功能
    if (pressed)
    {
        Next();
        return;
    }

    // 自動播放模式
    if (autoPlay && !isTyping)
    {
        autoTimer += Time.unscaledDeltaTime;

        if (autoTimer >= autoDelay)
        {
            autoTimer = 0f;
            Next();
        }
    }
    }

    void PlaySpeakerAudio(string speaker)
    {
        if (speakerAudioSource == null)
            return;

    // 停止上一句音效，避免重疊
        speakerAudioSource.Stop();

        if (speakerAudios == null ||
            string.IsNullOrWhiteSpace(speaker))
            return;

    // 移除名稱前後空白
        speaker = speaker.Trim();

        foreach (SpeakerAudio data in speakerAudios)
        {
            if (data == null ||
                data.audioClip == null)
                continue;

            if (data.speakerName?.Trim() == speaker)
            {
                speakerAudioSource.PlayOneShot(
                    data.audioClip,
                    data.volume
                );

                return;
            }
        }
    }
    public void PlayDialogue(
        DialogueLine[] newLines,
        bool disableMovement = true,
        Action finished = null,
        bool automatic = false,
        float delayTime = 2f)
    {
        if (IsPlaying ||
        newLines == null ||
        newLines.Length == 0)
            return;

        lines = newLines;
        index = 0;

        IsPlaying = true;

        lockPlayer = disableMovement;
        onFinished = finished;

        startFrame = Time.frameCount;

    // 設定自動播放
        autoPlay = automatic;
        autoDelay = Mathf.Max(0f, delayTime);
        autoTimer = 0f;

    // 記錄玩家原本的操作狀態
        if (lockPlayer && playerController != null)
        {
            previousControlState =
                playerController.controlEnabled;

            playerController.SetControlEnabled(false);
        }

        dialoguePanel.SetActive(true);

        ShowLine();
    }

    void ShowLine()
    {
    // 每句開始時重新計時
    autoTimer = 0f;

    CurrentSpeaker =
        lines[index].speaker?.Trim() ?? "";

    LineVersion++;

    speakerText.text = CurrentSpeaker;

    // 播放角色專屬音效
    PlaySpeakerAudio(CurrentSpeaker);

    // 開始逐字顯示
        typingCoroutine = StartCoroutine(
            TypeText(lines[index].content));
    }

    IEnumerator TypeText(string sentence)
    {
    isTyping = true;

    // 自動字幕不顯示按鍵提示
    continueText.text =
        autoPlay ? "" : "× 快速顯示";

    contentText.text = sentence;
    contentText.maxVisibleCharacters = 0;

    contentText.ForceMeshUpdate();

    int count =
        contentText.textInfo.characterCount;

    for (int i = 1; i <= count; i++)
    {
        contentText.maxVisibleCharacters = i;

        yield return new WaitForSecondsRealtime(
            typingSpeed);
    }

    isTyping = false;

    // 完整顯示後才開始計時
    autoTimer = 0f;

    continueText.text =
        autoPlay ? "" : "× 繼續";
    }

    public void Next()
    {
    if (!IsPlaying)
        return;

    // 尚未打完，立即顯示整句
    if (isTyping)
    {
        if (typingCoroutine != null)
            StopCoroutine(typingCoroutine);

        contentText.maxVisibleCharacters =
            int.MaxValue;

        isTyping = false;
        autoTimer = 0f;

        continueText.text =
            autoPlay ? "" : "× 繼續";

        return;
    }

    // 進入下一句
    index++;

    if (index < lines.Length)
    {
        ShowLine();
    }
    else
    {
        EndDialogue();
    }
    }

    void EndDialogue()
    {
        IsPlaying = false;
        isTyping = false;
        CurrentSpeaker = "";
        if (speakerAudioSource != null)
        speakerAudioSource.Stop();
        dialoguePanel.SetActive(false);

        if (lockPlayer && playerController != null)
        {
            playerController.SetControlEnabled(
                previousControlState
            );
        }

        Action callback = onFinished;
        onFinished = null;

        callback?.Invoke();
    }
}
