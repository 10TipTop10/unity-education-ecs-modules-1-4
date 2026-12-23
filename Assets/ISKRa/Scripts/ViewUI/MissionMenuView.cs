using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Displays the title and mission result; game decisions stay in MissionFlowController.</summary>
public sealed class MissionMenuView : MonoBehaviour
{
    private static readonly string[] DifficultyIds = { "easy", "normal", "hard", "veryHard" };
    private static readonly string[] DifficultyNames = { "ЛЕГКО", "НОРМА", "СЛОЖНО", "ОЧЕНЬ СЛОЖНО" };
    private static readonly Color32 Surface = new Color32(14, 29, 38, 255);
    private static readonly Color32 SurfaceSelected = new Color32(34, 64, 73, 255);
    private static readonly Color32 Primary = new Color32(236, 107, 71, 255);
    [SerializeField] private MissionFlowController _flow;
    [SerializeField] private GameObject _titleScreen;
    [SerializeField] private GameObject _difficultyScreen;
    [SerializeField] private GameObject _resultScreen;
    [SerializeField] private CanvasGroup _resultCanvasGroup;
    [SerializeField] private Button _startButton;
    [SerializeField] private TMP_Text _selectedDifficulty;
    [SerializeField] private TMP_Text _configurationStatus;
    [SerializeField] private Image[] _difficultyBackgrounds = new Image[4];
    [SerializeField] private TMP_Text _resultEyebrow;
    [SerializeField] private TMP_Text _resultTitle;
    [SerializeField] private TMP_Text _resultDescription;
    [SerializeField] private TMP_Text _resultWave;

    public void ShowMainMenu() { ShowTitle(MissionFlowController.SelectedDifficultyId); }
    public void ShowTitle(string selectedId)
    {
        transform.SetAsLastSibling();
        _difficultyScreen.SetActive(false);
        _resultScreen.SetActive(false);
        _titleScreen.SetActive(true);
        _titleScreen.transform.SetAsLastSibling();
        ShowSelectedDifficulty(selectedId);
    }

    public void ShowDifficultySettings()
    {
        _titleScreen.SetActive(false);
        _resultScreen.SetActive(false);
        _difficultyScreen.SetActive(true);
        _difficultyScreen.transform.SetAsLastSibling();
    }

    public void ShowSelectedDifficulty(string selectedId)
    {
        for (int i = 0; i < _difficultyBackgrounds.Length; i++)
        {
            _difficultyBackgrounds[i].color = DifficultyIds[i] == selectedId ? SurfaceSelected : Surface;
            if (DifficultyIds[i] == selectedId)
                _selectedDifficulty.text = $"ТЕКУЩАЯ СЛОЖНОСТЬ: {DifficultyNames[i]}";
        }
    }

    public void SetConfigurationStatus(string message, bool canStart)
    {
        _configurationStatus.text = message;
        _startButton.interactable = canStart;
    }

    public void ShowResult(MissionState state, int currentWave, int totalWaves)
    {
        transform.SetAsLastSibling();
        bool victory = state == MissionState.Victory;
        _titleScreen.SetActive(false);
        _difficultyScreen.SetActive(false);
        _resultEyebrow.text = victory ? "ПРОТОКОЛ ОБОРОНЫ ВЫПОЛНЕН" : "ПРОТОКОЛ ОБОРОНЫ ПРЕРВАН";
        _resultTitle.text = victory ? "КОМПЛЕКС СОХРАНЁН" : "КОМПЛЕКС ПОТЕРЯН";
        _resultTitle.color = victory ? new Color32(139, 218, 204, 255) : Primary;
        _resultDescription.text = victory
            ? "Все волны отражены. Системы комплекса продолжают работу."
            : "Защищаемый модуль уничтожен. Требуется повторный запуск.";
        _resultWave.text = totalWaves > 0
            ? $"ВОЛНА  {currentWave:00} / {totalWaves:00}"
            : "МИССИЯ ЗАВЕРШЕНА";
        _resultScreen.SetActive(true);
        _resultScreen.transform.SetAsLastSibling();
        _resultCanvasGroup.alpha = 0f;
        _resultCanvasGroup.interactable = false;
        _resultCanvasGroup.blocksRaycasts = true;
    }

    public void SetResultOpacity(float opacity)
    {
        _resultCanvasGroup.alpha = opacity;
        _resultCanvasGroup.interactable = opacity >= 1f;
    }

    public void Hide()
    {
        _titleScreen.SetActive(false);
        _difficultyScreen.SetActive(false);
        _resultScreen.SetActive(false);
    }

}
