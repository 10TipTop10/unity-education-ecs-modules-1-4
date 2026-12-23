using System;
using System.Collections;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Starts the mission after the title screen and routes its final states to the result screen.</summary>
public sealed class MissionFlowController : MonoBehaviour
{
    private static bool _restartIntoMission;

    public static string SelectedDifficultyId { get; private set; } = "normal";

    [SerializeField] private EnemySpawner _spawner;
    [SerializeField] private MissionController _mission;
    [SerializeField] private MissionMenuView _menu;
    [SerializeField, Min(0.1f)] private float _defeatSlowMotionDuration = 1.1f;
    [SerializeField, Range(0.05f, 1f)] private float _defeatTimeScale = 0.2f;
    [SerializeField, Min(0.1f)] private float _resultFadeDuration = 0.45f;
    private DifficultyConfig _difficultyConfig;
    private bool _started;
    private bool _resultOpening;
    private float _normalFixedDeltaTime;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSession()
    {
        _restartIntoMission = false;
        SelectedDifficultyId = "normal";
    }
    private void Start()
    {
        _normalFixedDeltaTime = Time.fixedDeltaTime;
        if (_mission == null || _spawner == null || _menu == null)
        {
            Debug.LogError("Не назначены ссылки MissionFlowController в Inspector.", this);
            return;
        }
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
            _menu.SetConfigurationStatus("ОШИБКА ЗАГРУЗКИ. СМ. CONSOLE", false);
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
        SetTimeScale(1f);
        _menu.Hide();
        _spawner.StartMission();
        Debug.Log($"Профиль сложности: {profile.id}, прочность врагов x{profile.enemyHealthMultiplier}, урон x{profile.enemyDamageMultiplier}");
    }

    private void OpenMainMenu()
    {
        SetTimeScale(0f);
        _menu.ShowTitle(SelectedDifficultyId);
    }

    private void OnMissionStateChanged(MissionState state)
    {
        if (state != MissionState.Defeat || _resultOpening) return;
        StartCoroutine(ShowDefeatResult());
    }

    public void CompleteMission()
    {
        if (_mission.CurrentState != MissionState.Victory || _resultOpening) return;
        StartCoroutine(ShowResult(MissionState.Victory));
    }

    private IEnumerator ShowDefeatResult()
    {
        _resultOpening = true;
        float elapsed = 0f;
        while (elapsed < 0.25f)
        {
            elapsed += Time.unscaledDeltaTime;
            SetTimeScale(Mathf.Lerp(1f, _defeatTimeScale, Mathf.Clamp01(elapsed / 0.25f)));
            yield return null;
        }

        yield return new WaitForSecondsRealtime(Mathf.Max(0f, _defeatSlowMotionDuration - 0.25f));
        yield return ShowResult(MissionState.Defeat);
    }

    private IEnumerator ShowResult(MissionState state)
    {
        _resultOpening = true;

        SetTimeScale(0f);
        _menu.ShowResult(state, _mission.CurrentWave, _mission.TotalWaves);
        float elapsed = 0f;
        while (elapsed < _resultFadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float progress = Mathf.Clamp01(elapsed / _resultFadeDuration);
            _menu.SetResultOpacity(Mathf.SmoothStep(0f, 1f, progress));
            yield return null;
        }
        _menu.SetResultOpacity(1f);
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

    private void ReloadScene()
    {
        SetTimeScale(1f);
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    private void SetTimeScale(float scale)
    {
        Time.timeScale = scale;
        Time.fixedDeltaTime = scale > 0f ? _normalFixedDeltaTime * scale : _normalFixedDeltaTime;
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
        SetTimeScale(1f);
    }
}
