using UnityEngine;
using UnityEngine.Events;
using System.Collections;

public class DialogueTrigger : MonoBehaviour
{
    public enum TriggerMode
    {
        OnSceneStart,
        OnPlayerEnter,
        Manual
    }

    [Header("Trigger Settings")]
    public TriggerMode triggerMode;
    public bool playOnce = true;
    public bool disableMovement = true;
    public float delay = 0f;

    [Header("Auto Dialogue")]
    public bool autoPlay = false;

    [Min(0f)]
    public float autoDelay = 2f;

    [Header("Dialogue")]
    public DialogueLine[] dialogueLines;

    [Header("Events")]
    public UnityEvent onDialogueFinished;

    private bool played;
    private bool pending;

    void Start()
    {
        if (triggerMode == TriggerMode.OnSceneStart)
            TriggerDialogue();
    }

    void OnTriggerEnter(Collider other)
    {
        if (triggerMode == TriggerMode.OnPlayerEnter &&
            other.CompareTag("Player"))
        {
            TriggerDialogue();
        }
    }

    public void TriggerDialogue()
    {
        if (pending || (playOnce && played))
            return;

        if (DialogueManager.Instance == null ||
            DialogueManager.Instance.IsPlaying)
            return;

        if (dialogueLines == null ||
            dialogueLines.Length == 0)
            return;

        pending = true;

        StartCoroutine(PlayRoutine());
    }

    IEnumerator PlayRoutine()
    {
        // 等待轉場全部結束
        while (GameFlowManager.Instance != null &&
               GameFlowManager.Instance.IsLoading)
        {
            yield return null;
        }
        if (delay > 0)
            yield return new WaitForSecondsRealtime(delay);

        pending = false;

        DialogueManager manager = DialogueManager.Instance;

        if (manager == null || manager.IsPlaying)
            yield break;

        played = true;

        manager.PlayDialogue(
            dialogueLines,
            disableMovement,
            () => onDialogueFinished?.Invoke(),
            autoPlay,
            autoDelay
        );
    }

    // 對話結束後進入下一關
    public void CompleteLevel()
    {
        GameFlowManager.Instance.CompleteLevel();
    }
}

