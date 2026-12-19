using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

public class GameFlowManager : MonoBehaviour
{
    public static GameFlowManager Instance { get; private set; }

    // 目前迷宮的劇情進度
    public int MazeStage { get; private set; } = 1;

    public bool IsLoading { get; private set; }

    public string PreviousScene { get; private set; }
    public string NextScene { get; private set; }

    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Initialize()
    {
        if (Instance == null)
        {
            GameObject obj = new GameObject("GameFlowManager");
            obj.AddComponent<GameFlowManager>();
        }
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    // 從主選單開始遊戲
    public void StartGame()
    {
        LoadScene("Opening", 1);
    }

    // 完成目前關卡或劇情
    public void CompleteLevel()
    {
        if (IsLoading) return;

        string current =
            SceneManager.GetActiveScene().name;

        switch (current)
        {
            case "Opening":
                LoadScene("Level3", 1);
                break;

            case "Level3":

                switch (MazeStage)
                {
                    case 1:
                        LoadScene("Level1");
                        break;

                    case 2:
                        LoadScene("Level2");
                        break;

                    case 3:
                        LoadScene("Ending");
                        break;
                }

                break;

            case "Level1_Treasure":
                LoadScene("Level3", 2);
                break;

            case "Level2_Forest":
                LoadScene("Level3", 3);
                break;

            case "Ending":
                ReturnToMenu();
                break;

            default:
                Debug.LogWarning(
                    "Unknown scene: " + current);
                break;
        }
    }

    // 重新挑戰目前關卡，保留劇情進度
    public void RestartLevel()
    {
        LoadScene(SceneManager.GetActiveScene().name);
    }

    // 回主選單並重設進度
    public void ReturnToMenu()
    {
        LoadScene("MainMenu", 1);
    }

    // 供迷宮獨立測試使用
    public void SetMazeStageForTest(int stage)
    {
        if (!IsLoading)
            MazeStage = Mathf.Clamp(stage, 1, 3);
    }

    // 暫時保留舊版 API，避免舊腳本編譯失敗
    public void FinishTransition()
    {
        if (SceneManager.GetActiveScene().name == "Transition"
            && !string.IsNullOrEmpty(NextScene)
            && NextScene != "Transition")
        {
            LoadScene(NextScene);
        }
    }

    void LoadScene(string sceneName, int mazeStage = 0)
    {
        if (IsLoading) return;

        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogError("Scene not found: " + sceneName);
            return;
        }

        if (mazeStage != 0)
            MazeStage = mazeStage;

        PreviousScene =
            SceneManager.GetActiveScene().name;

        NextScene = sceneName;

        IsLoading = true;

        // 避免上一關暫停狀態影響下一關
        Time.timeScale = 1f;

        StartCoroutine(LoadSceneRoutine(sceneName));
    }

    IEnumerator LoadSceneRoutine(string sceneName)
    {
        AsyncOperation operation =
            SceneManager.LoadSceneAsync(sceneName);

        yield return operation;

        IsLoading = false;
    }
}
