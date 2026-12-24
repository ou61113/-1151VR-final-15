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
    public DialogueLine[] farewellDialogue;

    [Header("Timing")]
    public float startDelay = 1f;
    public float dialogueDelay = 1.8f;
    public float breakDialogueDelay = 1.5f;
    public float attackDelay = 0.22f;
    public float pauseBetweenParts = 1f;

    private bool started = false;

    IEnumerator Start()
    {
        // 確認是第三次迷宮
        if (GameFlowManager.Instance == null ||
            GameFlowManager.Instance.MazeStage != 3)
        {
            yield break;
        }

        if (started)
            yield break;

        started = true;

        if (player == null ||
            DialogueManager.Instance == null)
        {
            Debug.LogError(
                "FinalStoryManager 缺少玩家或字幕系統", this);

            yield break;
        }

        // 禁止玩家移動，但保留頭部追蹤
        player.SetControlEnabled(false);

        if (whiteBackground != null)
            whiteBackground.SetActive(false);

        // 等待進場黑幕消失
        while (GameFlowManager.Instance.IsLoading)
            yield return null;

        yield return new WaitForSecondsRealtime(
            startDelay);

        // 第一幕：崩潰
        yield return PlayDialogue(
            despairDialogue,
            dialogueDelay);

        yield return new WaitForSecondsRealtime(
            pauseBetweenParts);

        // 第二幕：反省
        yield return PlayDialogue(
            reflectionDialogue,
            dialogueDelay);

        yield return new WaitForSecondsRealtime(
            pauseBetweenParts);

        // 切換明朗 BGM
        if (audioManager != null)
            audioManager.PlayHopeBGM();

        // 第三幕：振作
        yield return PlayDialogue(
            hopeDialogue,
            dialogueDelay);

        yield return new WaitForSecondsRealtime(
            pauseBetweenParts);

        // 第四幕：共同破牆
        yield return BreakAllWalls();

        // 第五幕：告別
        yield return PlayDialogue(
            farewellDialogue,
            dialogueDelay);

        yield return new WaitForSecondsRealtime(1f);

        // 最後白光並回到主選單
        GameFlowManager.Instance.FinishGame();
    }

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

        // 等待其他對話結束
        while (manager.IsPlaying)
            yield return null;

        // 使用自動播放字幕
        manager.PlayDialogue(
            lines,
            false,
            null,
            true,
            delay
        );

        // 等待整段對話完成
        while (manager.IsPlaying)
            yield return null;
    }

    IEnumerator BreakAllWalls()
    {
        if (walls == null)
            yield break;

        for (int i = 0; i < walls.Length; i++)
        {
            if (walls[i] == null)
                continue;

            // 崴寶及孟寶共同攻擊
            if (waiBao != null)
                waiBao.Attack();

            if (mengBao != null)
                mengBao.Attack();

            // 等待角色接近攻擊動作最高點
            yield return new WaitForSecondsRealtime(
                attackDelay);

            // 播放破牆音效
            if (effectSource != null &&
                wallBreakSound != null)
            {
                effectSource.PlayOneShot(
                    wallBreakSound);
            }

            // 最後一層破碎時顯示白光出口
            if (i == walls.Length - 1 &&
                whiteBackground != null)
            {
                whiteBackground.SetActive(true);
            }

            // 破壞手機牆
            walls[i].BreakWall();

            // 破牆同時播放對應字幕
            if (breakDialogue != null &&
                i < breakDialogue.Length)
            {
                DialogueLine[] oneLine =
                {
                    breakDialogue[i]
                };

                yield return PlayDialogue(
                    oneLine,
                    breakDialogueDelay);
            }

            // 保證上一面牆的動畫有時間完成
            while (walls[i] != null &&
                   walls[i].gameObject.activeInHierarchy &&
                   !AllPhonesHidden(walls[i]))
            {
                yield return null;
            }

            yield return new WaitForSecondsRealtime(0.4f);
        }
    }

    bool AllPhonesHidden(BreakablePhoneWall wall)
    {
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