using System;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Starts the mission after the title screen and routes its final states to the result screen.</summary>
public sealed class MissionFlowController : MonoBehaviour
{
    private static bool _restartIntoMission;

    public static string SelectedDifficultyId { get; private set; } = "normal";

    private EnemySpawner _spawner;
    private MissionController _mission;
    private MissionMenuView _menu;
    private DifficultyConfig _difficultyConfig;
    private bool _started;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSession()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        _restartIntoMission = false;
        SelectedDifficultyId = "normal";
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void SubscribeToSceneLoads()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (!Application.isPlaying || scene.name != "ISKRaPrototype") return;

        MissionController mission = FindFirstObjectByType<MissionController>();
        EnemySpawner spawner = FindFirstObjectByType<EnemySpawner>();
        GameObject canvasObject = GameObject.Find("Canvas");
        Transform menuScreens = canvasObject != null ? canvasObject.transform.Find("MenuScreens") : null;
        if (mission == null || spawner == null || canvasObject == null ||
            canvasObject.GetComponent<Canvas>() == null || menuScreens == null)
        {
            Debug.LogError("Не удалось создать меню ISKRa: проверьте MissionController, EnemySpawner и Canvas/MenuScreens в сцене.");
            return;
        }

        GameObject controllerObject = new GameObject("Mission Flow Controller");
        MissionFlowController controller = controllerObject.AddComponent<MissionFlowController>();
        controller.Initialize(mission, spawner, menuScreens.gameObject);
    }

    private void Initialize(MissionController mission, EnemySpawner spawner, GameObject menuScreensObject)
    {
        _mission = mission;
        _spawner = spawner;
        _menu = menuScreensObject.AddComponent<MissionMenuView>();
        _menu.Initialize(this);
        _mission.StateChanged += OnMissionStateChanged;

        bool startAfterLoad = _restartIntoMission;
        _restartIntoMission = false;
        OpenMainMenu();
        _ = LoadDifficultyAsync(startAfterLoad);
    }

    private async Task LoadDifficultyAsync(bool startAfterLoad)
    {
        _menu.SetConfigurationStatus("ЗАГРУЗКА ПРОФИЛЕЙ...", false);

        try
        {
            DifficultyConfig config = await DifficultyConfigLoader.LoadAsync();
            if (this == null) return;

            _difficultyConfig = config;
            _menu.SetConfigurationStatus("ПРОФИЛИ ЗАГРУЖЕНЫ", true);
            if (startAfterLoad) StartMission();
        }
        catch (Exception exception)
        {
            if (this == null) return;
            Debug.LogError($"Ошибка загрузки профилей сложности: {exception}");
            _menu.SetConfigurationStatus("ОШИБКА ЗАГРУЗКИ • СМ. CONSOLE", false);
        }
    }

    public void SelectDifficulty(string id)
    {
        if (_started) return;
        if (id != "easy" && id != "normal" && id != "hard" && id != "veryHard") return;

        SelectedDifficultyId = id;
        _menu.ShowSelectedDifficulty(id);
    }

    public void StartMission()
    {
        if (_started || _difficultyConfig == null) return;
        DifficultyProfile profile = _difficultyConfig.GetProfile(SelectedDifficultyId);
        if (profile == null) return;

        _spawner.SetDifficulty(profile);
        _started = true;
        Time.timeScale = 1f;
        _menu.Hide();
        _spawner.StartMission();
        Debug.Log($"Профиль сложности: {profile.id}, прочность врагов x{profile.enemyHealthMultiplier}, урон x{profile.enemyDamageMultiplier}");
    }

    private void OpenMainMenu()
    {
        Time.timeScale = 0f;
        _menu.ShowTitle(SelectedDifficultyId);
    }

    private void OnMissionStateChanged(MissionState state)
    {
        if (state != MissionState.Victory && state != MissionState.Defeat) return;

        Time.timeScale = 0f;
        _menu.ShowResult(state, _mission.CurrentWave, _mission.TotalWaves);
    }

    public void RetryMission()
    {
        _restartIntoMission = true;
        ReloadScene();
    }

    public void ReturnToMainMenu()
    {
        _restartIntoMission = false;
        ReloadScene();
    }

    private static void ReloadScene()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void OnDestroy()
    {
        if (_mission != null) _mission.StateChanged -= OnMissionStateChanged;
        Time.timeScale = 1f;
    }
}
