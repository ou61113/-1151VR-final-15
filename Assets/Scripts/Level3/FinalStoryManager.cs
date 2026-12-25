using UnityEngine;
using System.Collections;

public class FinalStoryManager : MonoBehaviour
{
    [Header("References")]
    public VRPlayerController player;
    public MazeAudioManager audioManager;

    [Header("Giant Characters")]
    public GiantAttack waiBao;
    public GiantAttack mengBao;

    [Header("Walls")]
    public BreakablePhoneWall[] walls;

    [Header("White Background")]
    public GameObject whiteBackground;

    [Header("Sound Effects")]
    public AudioSource effectSource;
    public AudioClip wallBreakSound;

    [Header("Story Dialogue")]
    public DialogueLine[] despairDialogue;
    public DialogueLine[] reflectionDialogue;
    public DialogueLine[] hopeDialogue;
    public DialogueLine[] breakDialogue;

    [Header("Timing")]
    public float startDelay = 1f;
    public float dialogueDelay = 1.8f;
    public float breakDialogueDelay = 1.2f;
    public float attackDelay = 0.22f;
    public float pauseBetweenParts = 1f;
    public float wallInterval = 0.25f;

    [Header("Ending White Light")]
    public Canvas dialogueCanvas;

    [Min(1)]
    public int whiteStartWall = 4;

    [Range(0f, 0.95f)]
    public float beforeLastWhiteAlpha = 0.75f;

    [Min(0.1f)]
    public float finalWhiteDuration = 0.85f;

    [Min(0f)]
    public float whiteHoldTime = 8f;

    [Min(0f)]
    public float bgmFadeOutTime = 6f;

    [Header("Optional")]
    public GameObject reticle;

    private bool started = false;

    private VRScreenFade screenFade;

    private int originalSortingOrder;

    IEnumerator Start()
    {
        if (GameFlowManager.Instance == null ||
            GameFlowManager.Instance.MazeStage != 3)
        {
            yield break;
        }

        if (started)
            yield break;

        started = true;

        if (player == null ||
            DialogueManager.Instance == null ||
            VRScreenFade.Instance == null)
        {
            Debug.LogError(
                "缺少玩家、字幕或白幕系統！", this);

            yield break;
        }

        if (walls == null || walls.Length == 0)
        {
            Debug.LogError(
                "尚未指定手機牆壁！", this);

            yield break;
        }

        foreach (BreakablePhoneWall wall in walls)
        {
            if (wall == null)
            {
                Debug.LogError(
                    "Walls 陣列有未指定的牆壁！", this);

                yield break;
            }
        }

        screenFade = VRScreenFade.Instance;

        // 禁止移動
        player.SetControlEnabled(false);

        // 隱藏準心
        if (reticle != null)
            reticle.SetActive(false);

        if (whiteBackground != null)
            whiteBackground.SetActive(false);

        // 等待進場轉場結束
        while (GameFlowManager.Instance.IsLoading)
            yield return null;

        yield return new WaitForSecondsRealtime(
            startDelay);

        // 第一幕：主角崩潰
        yield return PlayDialogue(
            despairDialogue,
            dialogueDelay);

        yield return new WaitForSecondsRealtime(
            pauseBetweenParts);

        // 第二幕：主角反省
        yield return PlayDialogue(
            reflectionDialogue,
            dialogueDelay);

        yield return new WaitForSecondsRealtime(
            pauseBetweenParts);

        // 切換明朗 BGM
        if (audioManager != null)
            audioManager.PlayHopeBGM();

        // 第三幕：重新振作
        yield return PlayDialogue(
            hopeDialogue,
            dialogueDelay);

        yield return new WaitForSecondsRealtime(
            pauseBetweenParts);

        // 讓字幕顯示在白幕上方
        if (dialogueCanvas != null)
        {
            originalSortingOrder =
                dialogueCanvas.sortingOrder;

            dialogueCanvas.sortingOrder = 600;
        }

        // 第四幕：破牆與白光同時進行
        yield return BreakAllWalls();

        // 確保完全白色
        screenFade.SetEndingWhite(1f);

        // 恢復字幕排序
        if (dialogueCanvas != null)
        {
            dialogueCanvas.sortingOrder =
                originalSortingOrder;
        }

        // 開始 BGM 淡出
        if (audioManager != null)
        {
            audioManager.FadeOutBGM(
                Mathf.Min(
                    bgmFadeOutTime,
                    whiteHoldTime
                )
            );
        }

        // 維持全白畫面
        yield return new WaitForSecondsRealtime(
            whiteHoldTime);

        // 回到主選單
        GameFlowManager.Instance.FinishGame();
    }

    // 播放自動字幕
    IEnumerator PlayDialogue(
        DialogueLine[] lines,
        float delay)
    {
        if (lines == null || lines.Length == 0)
            yield break;

        DialogueManager manager =
            DialogueManager.Instance;

        if (manager == null)
            yield break;

        while (manager.IsPlaying)
            yield return null;

        manager.PlayDialogue(
            lines,
            false,
            null,
            true,
            delay
        );

        while (manager.IsPlaying)
            yield return null;
    }

    // 逐層破壞手機牆
    IEnumerator BreakAllWalls()
    {
        int count = walls.Length;

        // Inspector 使用第幾層，陣列使用 0 開始
        int startIndex = Mathf.Clamp(
            whiteStartWall - 1,
            0,
            count - 1
        );

        for (int i = 0; i < count; i++)
        {
            bool isLastWall = i == count - 1;

            DialogueLine line = null;

            if (breakDialogue != null &&
                i < breakDialogue.Length)
            {
                line = breakDialogue[i];
            }

            // 最後一層先播放告別字幕
            // 讓玩家有時間閱讀最後一句
            if (isLastWall && line != null)
            {
                DialogueLine[] finalLine = { line };

                yield return PlayDialogue(
                    finalLine,
                    breakDialogueDelay);
            }

            // 兩位角色共同攻擊
            if (waiBao != null)
                waiBao.Attack();

            if (mengBao != null)
                mengBao.Attack();

            yield return new WaitForSecondsRealtime(
                attackDelay);

            // 播放破碎音效
            if (effectSource != null &&
                wallBreakSound != null)
            {
                effectSource.PlayOneShot(
                    wallBreakSound);
            }

            // 最終出口白光
            if (isLastWall && whiteBackground != null)
            {
                whiteBackground.SetActive(true);
            }

            // 開始破牆
            walls[i].BreakWall();

            if (isLastWall)
            {
                // 最後一層破碎期間完全變白
                float duration = Mathf.Min(
                    finalWhiteDuration,
                    Mathf.Max(0.1f, walls[i].duration)
                );

                yield return FadeWhiteTo(
                    1f,
                    duration);

                yield break;
            }

            // 非最後一層：開始增加白光
            Coroutine whiteRoutine = null;

            if (i >= startIndex)
            {
                int fadeWalls =
                    count - 1 - startIndex;

                float progress =
                    (float)(i - startIndex + 1)
                    / Mathf.Max(1, fadeWalls);

                float targetAlpha =
                    progress * beforeLastWhiteAlpha;

                // 依字幕長度估算白光變化時間
                float typingTime = 0f;

                if (line != null &&
                    !string.IsNullOrEmpty(line.content))
                {
                    typingTime =
                        line.content.Length *
                        DialogueManager.Instance.typingSpeed;
                }

                float fadeDuration =
                    Mathf.Max(
                        walls[i].duration,
                        typingTime + breakDialogueDelay
                    );

                whiteRoutine = StartCoroutine(
                    FadeWhiteTo(
                        targetAlpha,
                        fadeDuration
                    )
                );
            }

            // 破牆同時播放字幕
            if (line != null)
            {
                DialogueLine[] oneLine = { line };

                yield return PlayDialogue(
                    oneLine,
                    breakDialogueDelay);
            }

            // 等待本層白光變化完成
            if (whiteRoutine != null)
                yield return whiteRoutine;

            // 等待手機破碎完成
            while (!AllPhonesHidden(walls[i]))
                yield return null;

            yield return new WaitForSecondsRealtime(
                wallInterval);
        }
    }

    // 白光漸強
    IEnumerator FadeWhiteTo(
        float targetAlpha,
        float duration)
    {
        float startAlpha =
            screenFade.GetFadeAlpha();

        float timer = 0f;

        while (timer < duration)
        {
            timer += Time.unscaledDeltaTime;

            float t = Mathf.Clamp01(
                timer / duration);

            float alpha = Mathf.Lerp(
                startAlpha,
                targetAlpha,
                t
            );

            screenFade.SetEndingWhite(alpha);

            yield return null;
        }

        screenFade.SetEndingWhite(targetAlpha);
    }

    // 檢查手機是否已經破碎消失
    bool AllPhonesHidden(BreakablePhoneWall wall)
    {
        if (wall == null || wall.phones == null)
            return true;

        foreach (Transform phone in wall.phones)
        {
            if (phone != null &&
                phone.gameObject.activeSelf)
            {
                return false;
            }
        }

        return true;
    }
}