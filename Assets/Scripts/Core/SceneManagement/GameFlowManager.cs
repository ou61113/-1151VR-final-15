using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

public class GameFlowManager : MonoBehaviour
{
    public static GameFlowManager Instance { get; private set; }

    public int MazeStage { get; private set; } = 1;

    public bool IsLoading { get; private set; }

    public string PreviousScene { get; private set; }
    public string NextScene { get; private set; }

    public Color FadeColor { get; private set; } = Color.black;

    private const float holdTime = 0.3f;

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
        LoadScene("Opening", 1);
    }

    // 完成關卡
    public void CompleteLevel()
    {
        if (IsLoading) return;

        string current =
            SceneManager.GetActiveScene().name;

        switch (current)
        {
            case "Opening":

                // 被吸入手機世界
                LoadScene("Level3", 1, true);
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

                        // 突破手機世界回到現實
                        LoadScene("Ending", 0, true);
                        break;
                }

                break;

            case "Level1":
                LoadScene("Level3", 2);
                break;

            case "Level2":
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

    // 重新挑戰
    public void RestartLevel()
    {
        LoadScene(SceneManager.GetActiveScene().name);
    }

    // 返回主選單
    public void ReturnToMenu()
    {
        LoadScene("MainMenu", 1);
    }

    // 迷宮獨立測試
    public void SetMazeStageForTest(int stage)
    {
        if (!IsLoading)
            MazeStage = Mathf.Clamp(stage, 1, 3);
    }

    // 保留舊版方法，避免舊腳本編譯錯誤
    public void FinishTransition()
    {
        if (SceneManager.GetActiveScene().name == "Transition"
            && !string.IsNullOrEmpty(NextScene)
            && NextScene != "Transition")
        {
            LoadScene(NextScene);
        }
    }

    void LoadScene(
        string sceneName,
        int mazeStage = 0,
        bool whiteFade = false)
    {
        if (IsLoading) return;

        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogError("Scene not found: " + sceneName);
            return;
        }

        PreviousScene =
            SceneManager.GetActiveScene().name;

        NextScene = sceneName;

        FadeColor = whiteFade ? Color.white : Color.black;

        IsLoading = true;

        StartCoroutine(
            LoadSceneRoutine(sceneName, mazeStage));
    }

    IEnumerator LoadSceneRoutine(
        string sceneName,
        int mazeStage)
    {
        // 取得舊場景的黑幕
        VRScreenFade fade = VRScreenFade.Instance;

        // 1. 淡出
        if (fade != null)
        {
            yield return fade.FadeOut(FadeColor);

            // 2. 保持遮蔽
            yield return new WaitForSecondsRealtime(holdTime);
        }

        // 3. 更新劇情進度
        if (mazeStage != 0)
            MazeStage = mazeStage;

        Time.timeScale = 1f;

        // 4. 載入新場景
        AsyncOperation operation =
            SceneManager.LoadSceneAsync(sceneName);

        yield return operation;

        // 等待新場景初始化
        yield return null;

        // 5. 取得新場景的黑幕
        fade = VRScreenFade.Instance;

        // 6. 淡入
        if (fade != null)
        {
            yield return fade.FadeIn();
        }

        // 7. 允許正常遊戲操作
        IsLoading = false;
    }
}