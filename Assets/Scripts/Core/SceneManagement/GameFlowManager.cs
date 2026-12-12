
using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

public class GameFlowManager : MonoBehaviour
{
    public static GameFlowManager Instance { get; private set; }

    public string PreviousScene { get; private set; }
    public string NextScene { get; private set; }

    public bool IsLoading { get; private set; }

    // 即使直接從任意關卡開始，也會建立管理器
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

    // 開始遊戲
    public void StartGame()
    {
        if (IsLoading) return;

        PreviousScene = null;
        NextScene = null;

        LoadScene("Opening");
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
                BeginTransition("Level1");
                break;

            case "Level1":
                BeginTransition("Level2");
                break;

            case "Level2":
                BeginTransition("Level3");
                break;

            case "Level3":
                BeginTransition("Ending");
                break;

            case "Ending":
                ReturnToMenu();
                break;

            default:
                Debug.LogWarning(
                    "No next level for: " + current);
                break;
        }
    }

    // 進入共用轉場
    void BeginTransition(string target)
    {
        PreviousScene =
            SceneManager.GetActiveScene().name;

        NextScene = target;

        LoadScene("Transition");
    }

    // 轉場結束，進入下一關
    public void FinishTransition()
    {
        if (IsLoading) return;

        if (SceneManager.GetActiveScene().name
            != "Transition")
            return;

        if (string.IsNullOrEmpty(NextScene))
        {
            Debug.LogWarning("No target scene.");
            return;
        }

        LoadScene(NextScene);
    }

    // 重新挑戰目前關卡
    public void RestartLevel()
    {
        if (IsLoading) return;

        string current =
            SceneManager.GetActiveScene().name;

        LoadScene(current);
    }

    // 返回主選單
    public void ReturnToMenu()
    {
        if (IsLoading) return;

        PreviousScene = null;
        NextScene = null;

        LoadScene("MainMenu");
    }

    // 統一處理場景載入
    void LoadScene(string sceneName)
    {
        if (IsLoading) return;

        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogError(
                "Scene not found: " + sceneName);
            return;
        }

        IsLoading = true;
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

