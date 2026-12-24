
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
        if (GameFlowManager.Instance != null &&
            GameFlowManager.Instance.IsLoading)
        {
            return;
        }
        if (!IsPlaying) return;

        // 避免觸發對話的同一次按鍵跳過字幕
        if (Time.frameCount == startFrame)
            return;

        Gamepad pad = Gamepad.current;

        bool pressed = pad != null &&
            pad.buttonSouth.wasPressedThisFrame;

        if (Application.isEditor &&
            Keyboard.current != null)
        {
            pressed |= Keyboard.current.spaceKey
                .wasPressedThisFrame;
        }

        if (pressed)
            Next();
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
        Action finished = null)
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
    // 記錄目前說話者
    CurrentSpeaker =
        lines[index].speaker?.Trim() ?? "";

    // 記錄新的一句台詞
    LineVersion++;

    // 顯示角色名稱
    speakerText.text = CurrentSpeaker;

    // 播放角色專屬音效
    PlaySpeakerAudio(CurrentSpeaker);

    // 開始打字機效果
    typingCoroutine = StartCoroutine(
        TypeText(lines[index].content));
    }

    IEnumerator TypeText(string sentence)
    {
        isTyping = true;
        continueText.text = "× 快速顯示";

        contentText.text = sentence;
        contentText.maxVisibleCharacters = 0;
        contentText.ForceMeshUpdate();

        int count = contentText.textInfo.characterCount;

        for (int i = 1; i <= count; i++)
        {
            contentText.maxVisibleCharacters = i;

            yield return new WaitForSecondsRealtime(
                typingSpeed);
        }

        isTyping = false;
        continueText.text = "× 繼續";
    }

    public void Next()
    {
        if (!IsPlaying) return;

        // 文字尚未顯示完畢：直接顯示整句
        if (isTyping)
        {
            if (typingCoroutine != null)
                StopCoroutine(typingCoroutine);

            contentText.maxVisibleCharacters =
                int.MaxValue;

            isTyping = false;
            continueText.text = "× 繼續";

            return;
        }

        // 文字已顯示完畢：進入下一句
        index++;

        if (index < lines.Length)
            ShowLine();
        else
            EndDialogue();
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
