using UnityEngine;

public class GiantCharacter : MonoBehaviour
{
    [Header("Character")]
    public string characterName;
    public Transform player;

    [Header("Idle Floating")]
    public float idleHeight = 0.15f;
    public float idleFrequency = 0.4f;
    public float phaseOffset = 0f;

    [Header("Talking Animation")]
    public float talkHeight = 0.6f;
    public float talkFrequency = 2.5f;
    public float blendSpeed = 6f;

    [Header("Talking Mode")]
    public bool onlyWhileTyping = true;

    [Header("Look At Player")]
    public bool enableLookAt = true;
    public float rotationSpeed = 2f;
    public float rotationOffset = 0f;

    private Vector3 startPosition;

    private float talkWeight = 0f;
    private float talkTimer = 0f;

    private int lastLineVersion = -1;

    void Awake()
    {
        // 記錄角色原始世界座標
        startPosition = transform.position;
    }

    void Update()
    {
        bool speaking = CheckSpeaking();

        UpdateFloating(speaking);

        if (enableLookAt && player != null)
        {
            LookAtPlayer();
        }
    }

    // 判斷目前說話者是否為自己
    bool CheckSpeaking()
    {
        DialogueManager dialogue =
            DialogueManager.Instance;

        if (dialogue == null ||
            !dialogue.IsPlaying)
        {
            return false;
        }

        if (dialogue.CurrentSpeaker !=
            characterName?.Trim())
        {
            return false;
        }

        // 開始新句子時重新計算跳動時間
        if (lastLineVersion != dialogue.LineVersion)
        {
            lastLineVersion = dialogue.LineVersion;
            talkTimer = 0f;
        }

        // 是否只在逐字顯示期間跳動
        if (onlyWhileTyping)
            return dialogue.IsTyping;

        return true;
    }

    // 控制待機漂浮及說話跳動
    void UpdateFloating(bool speaking)
    {
        float targetWeight = speaking ? 1f : 0f;

        // 平滑切換待機與說話動畫
        talkWeight = Mathf.MoveTowards(
            talkWeight,
            targetWeight,
            blendSpeed * Time.deltaTime
        );

        talkTimer += Time.deltaTime;

        // 待機漂浮
        float idleOffset = Mathf.Sin(
            Time.time * idleFrequency *
            2f * Mathf.PI +
            phaseOffset * Mathf.Deg2Rad
        ) * idleHeight;

        // 說話時向上跳動
        float talkOffset =
            Mathf.Abs(
                Mathf.Sin(
                    talkTimer *
                    talkFrequency *
                    Mathf.PI
                )
            ) * talkHeight;

        // 綜合兩種動畫效果
        float finalHeight =
            idleOffset + talkOffset * talkWeight;

        transform.position =
            startPosition +
            Vector3.up * finalHeight;
    }

    // 緩慢轉向玩家
    void LookAtPlayer()
    {
        Vector3 direction =
            player.position - transform.position;

        // 只進行水平旋轉
        direction.y = 0f;

        if (direction.sqrMagnitude < 0.001f)
            return;

        Quaternion targetRotation =
            Quaternion.LookRotation(direction);

        targetRotation *= Quaternion.Euler(
            0f,
            rotationOffset,
            0f
        );

        transform.rotation = Quaternion.Slerp(
            transform.rotation,
            targetRotation,
            rotationSpeed * Time.deltaTime
        );
    }
}