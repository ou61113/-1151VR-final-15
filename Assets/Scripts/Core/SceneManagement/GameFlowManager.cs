using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

public class GameFlowManager : MonoBehaviour
{
    public static GameFlowManager Instance { get; private set; }

    public int MazeStage { get; private set; } = 1;

    public bool IsLoading { get; private set; }
    public bool IsFinalEnding { get; private set; }
    public string PreviousScene { get; private set; }
    public string NextScene { get; private set; }

    public Color FadeColor { get; private set; } = Color.black;
    // 從密室尋寶開始
    public void StartTreasure()
    {
        LoadScene("Level1", 1);
    }

// 從森林打怪開始
    public void StartForest()
    {
        LoadScene("Level2", 2);
    }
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
        LoadScene("Level3", 1);
    }

    // 完成關卡
    public void CompleteLevel()
    {
        if (IsLoading) return;

        string current =
            SceneManager.GetActiveScene().name;

        switch (current)
        {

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
                        FinishGame();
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

    // 最終白光結局
    public void FinishGame()
    {
        if (IsLoading || IsFinalEnding)
            return;

        if (!Application.CanStreamedLevelBeLoaded("MainMenu"))
        {
            Debug.LogError("MainMenu 尚未加入場景清單");
            return;
        }

        IsFinalEnding = true;
        IsLoading = true;

        FadeColor = Color.white;

        PreviousScene =
            SceneManager.GetActiveScene().name;

        NextScene = "MainMenu";

        StartCoroutine(FinalEndingRoutine());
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

    IEnumerator FinalEndingRoutine()
    {
    VRScreenFade fade = VRScreenFade.Instance;

    // 確保目前畫面完全變白
    if (fade != null)
    {
        fade.SetImmediate(1f, Color.white);
    }

    // 重設遊戲進度
    MazeStage = 1;

    Time.timeScale = 1f;

    // 直接載入主選單
    AsyncOperation operation =
        SceneManager.LoadSceneAsync("MainMenu");

    yield return operation;

    yield return null;

    // 取得主選單的白幕
    fade = VRScreenFade.Instance;

    // 從白光逐漸顯示主選單
    if (fade != null)
    {
        float originalTime = fade.fadeInTime;

        fade.fadeInTime = 2f;

        yield return fade.FadeIn();

        fade.fadeInTime = originalTime;
    }

    IsFinalEnding = false;
    IsLoading = false;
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