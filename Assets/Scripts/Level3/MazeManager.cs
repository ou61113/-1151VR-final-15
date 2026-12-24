using UnityEngine;

public class MazeManager : MonoBehaviour
{
    [Header("Player")]
    public VRPlayerController player;

    [Header("Maze Areas")]
    public GameObject area1;
    public GameObject area2;
    public GameObject area3;

    [Header("Spawn Points")]
    public Transform spawn1;
    public Transform spawn2;
    public Transform spawn3;

    [Header("Editor Test")]
    [Range(0, 3)]
    public int testStage = 0;

    void Awake()
    {
        GameFlowManager flow = GameFlowManager.Instance;

        if (flow == null || player == null ||
            area1 == null || area2 == null ||
            area3 == null || spawn1 == null ||
            spawn2 == null || spawn3 == null)
        {
            Debug.LogError("MazeManager references missing!");
            return;
        }

        // 僅供 Editor 獨立測試
#if UNITY_EDITOR
        if (testStage > 0 && !flow.IsLoading)
            flow.SetMazeStageForTest(testStage);
#endif

        int stage = flow.MazeStage;

        // 只啟用目前進度的區域
        area1.SetActive(stage == 1);
        area2.SetActive(stage == 2);
        area3.SetActive(stage == 3);

        Transform spawn = spawn1;

        switch (stage)
        {
            case 2:
                spawn = spawn2;
                break;

            case 3:
                spawn = spawn3;
                break;
        }

        MovePlayerToSpawn(spawn);

        Debug.Log("Current Maze Stage: " + stage);
    }

    void MovePlayerToSpawn(Transform spawn)
    {
        CharacterController controller =
            player.GetComponent<CharacterController>();

        // 暫時關閉碰撞控制器再移動玩家
        if (controller != null)
            controller.enabled = false;

        player.transform.SetPositionAndRotation(
            spawn.position,
            spawn.rotation
        );

        if (controller != null)
            controller.enabled = true;
    }
}