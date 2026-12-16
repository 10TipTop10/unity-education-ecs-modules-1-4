using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Displays the title and mission result; game decisions stay in MissionFlowController.</summary>
public sealed class MissionMenuView : MonoBehaviour
{
    private static readonly string[] DifficultyIds = { "easy", "normal", "hard", "veryHard" };
    private static readonly string[] DifficultyNames = { "ЛЕГКО", "НОРМА", "СЛОЖНО", "ОЧЕНЬ СЛОЖНО" };
    private static readonly string[] DifficultyDescriptions =
    {
        "Низкая угроза", "Штатный протокол", "Высокая угроза", "Критическая угроза"
    };

    private static readonly Color32 Background = new Color32(5, 13, 19, 255);
    private static readonly Color32 Surface = new Color32(14, 29, 38, 255);
    private static readonly Color32 SurfaceSelected = new Color32(34, 64, 73, 255);
    private static readonly Color32 Primary = new Color32(236, 107, 71, 255);
    private static readonly Color32 TextMain = new Color32(236, 244, 241, 255);
    private static readonly Color32 TextMuted = new Color32(150, 178, 181, 255);

    private MissionFlowController _flow;
    private GameObject _titleScreen;
    private GameObject _difficultyScreen;
    private GameObject _resultScreen;
    private Button _startButton;
    private TMP_Text _selectedDifficulty;
    private TMP_Text _configurationStatus;
    private readonly Image[] _difficultyBackgrounds = new Image[4];
    private TMP_Text _resultEyebrow;
    private TMP_Text _resultTitle;
    private TMP_Text _resultDescription;
    private TMP_Text _resultWave;

    public void Initialize(MissionFlowController flow)
    {
        _flow = flow;
        BuildTitleScreen();
        BuildDifficultyScreen();
        BuildResultScreen();
        Hide();
    }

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
        _resultEyebrow.text = victory ? "ПРОТОКОЛ ОБОРОНЫ · ВЫПОЛНЕН" : "ПРОТОКОЛ ОБОРОНЫ · ПРЕРВАН";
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
    }

    public void Hide()
    {
        _titleScreen.SetActive(false);
        _difficultyScreen.SetActive(false);
        _resultScreen.SetActive(false);
    }

    private void BuildTitleScreen()
    {
        _titleScreen = CreateScreen("Title Screen");
        Transform root = _titleScreen.transform;
        CreateBar(root, new Vector2(0f, 505f), new Vector2(1470f, 2f), Primary);
        CreateText(root, "System Label", "РЭМ-4  /  ОБОРОННЫЙ КОМПЛЕКС", 19,
            new Vector2(0f, 440f), new Vector2(1200f, 35f), TextMuted, FontStyles.Normal);
        CreateText(root, "Game Title", "ИСКРА", 118,
            new Vector2(0f, 305f), new Vector2(1400f, 160f), TextMain, FontStyles.Bold);
        CreateText(root, "Game Subtitle", "Ремонтный робот на защите комплекса", 22,
            new Vector2(0f, 205f), new Vector2(1250f, 42f), TextMuted, FontStyles.Normal);

        CreateBar(root, new Vector2(0f, 140f), new Vector2(610f, 2f), new Color32(81, 117, 121, 255));
        _startButton = CreateButton(root, "Start Mission", new Vector2(0f, -20f),
            new Vector2(430f, 76f), Primary, _flow.StartMission);
        CreateText(_startButton.transform, "Label", "НАЧАТЬ МИССИЮ", 25,
            Vector2.zero, new Vector2(400f, 60f), Color.white, FontStyles.Bold);

        Button settings = CreateButton(root, "Difficulty Settings", new Vector2(0f, -115f),
            new Vector2(430f, 68f), Surface, ShowDifficultySettings);
        CreateText(settings.transform, "Label", "НАСТРОЙКИ СЛОЖНОСТИ", 21,
            Vector2.zero, new Vector2(400f, 52f), TextMain, FontStyles.Bold);

        Button quit = CreateButton(root, "Quit", new Vector2(0f, -210f),
            new Vector2(240f, 52f), Surface, _flow.QuitGame);
        CreateText(quit.transform, "Label", "ВЫХОД", 17,
            Vector2.zero, new Vector2(220f, 40f), TextMuted, FontStyles.Normal);

        _selectedDifficulty = CreateText(root, "Selected Difficulty", string.Empty, 17,
            new Vector2(0f, -290f), new Vector2(1000f, 35f), TextMain, FontStyles.Normal);
        _configurationStatus = CreateText(root, "Configuration Status", string.Empty, 16,
            new Vector2(0f, -335f), new Vector2(1000f, 35f), TextMuted, FontStyles.Normal);

        CreateBar(root, new Vector2(0f, -500f), new Vector2(1470f, 2f), Primary);
        CreateText(root, "Footer", "КОМПЛЕКС 04", 15,
            new Vector2(0f, -463f), new Vector2(1000f, 32f), TextMuted, FontStyles.Normal);
    }

    private void BuildDifficultyScreen()
    {
        _difficultyScreen = CreateScreen("Difficulty Settings Screen");
        Transform root = _difficultyScreen.transform;
        CreateBar(root, new Vector2(0f, 505f), new Vector2(1470f, 2f), Primary);
        CreateText(root, "System Label", "РЭМ-4  /  ОБОРОННЫЙ КОМПЛЕКС", 19,
            new Vector2(0f, 440f), new Vector2(1200f, 35f), TextMuted, FontStyles.Normal);
        CreateText(root, "Heading", "НАСТРОЙКИ СЛОЖНОСТИ", 64,
            new Vector2(0f, 310f), new Vector2(1400f, 100f), TextMain, FontStyles.Bold);
        CreateText(root, "Description", "Выберите профиль угрозы для следующей миссии", 22,
            new Vector2(0f, 225f), new Vector2(1100f, 50f), TextMuted, FontStyles.Normal);
        CreateBar(root, new Vector2(0f, 155f), new Vector2(810f, 2f), new Color32(81, 117, 121, 255));

        for (int i = 0; i < DifficultyIds.Length; i++)
        {
            int index = i;
            float x = -465f + i * 310f;
            Button button = CreateButton(root, "Difficulty " + DifficultyIds[i],
                new Vector2(x, 0f), new Vector2(294f, 118f), Surface,
                () => _flow.SelectDifficulty(DifficultyIds[index]));
            _difficultyBackgrounds[i] = button.GetComponent<Image>();
            CreateText(button.transform, "Name", DifficultyNames[i], 21,
                new Vector2(0f, 18f), new Vector2(272f, 36f), TextMain, FontStyles.Bold);
            CreateText(button.transform, "Description", DifficultyDescriptions[i], 15,
                new Vector2(0f, -23f), new Vector2(272f, 30f), TextMuted, FontStyles.Normal);
        }

        Button back = CreateButton(root, "Back", new Vector2(0f, -225f),
            new Vector2(430f, 72f), Primary, () => ShowTitle(MissionFlowController.SelectedDifficultyId));
        CreateText(back.transform, "Label", "НАЗАД В МЕНЮ", 23,
            Vector2.zero, new Vector2(400f, 55f), Color.white, FontStyles.Bold);
        CreateBar(root, new Vector2(0f, -500f), new Vector2(1470f, 2f), Primary);
        CreateText(root, "Footer", "КОМПЛЕКС 04", 15,
            new Vector2(0f, -463f), new Vector2(1000f, 32f), TextMuted, FontStyles.Normal);
    }

    private void BuildResultScreen()
    {
        _resultScreen = CreateScreen("Mission Result Screen");
        Transform root = _resultScreen.transform;
        CreateBar(root, new Vector2(0f, 380f), new Vector2(1200f, 2f), Primary);
        _resultEyebrow = CreateText(root, "Status", string.Empty, 20,
            new Vector2(0f, 280f), new Vector2(1200f, 45f), TextMuted, FontStyles.Normal);
        _resultTitle = CreateText(root, "Result", string.Empty, 78,
            new Vector2(0f, 170f), new Vector2(1500f, 118f), TextMain, FontStyles.Bold);
        _resultDescription = CreateText(root, "Description", string.Empty, 23,
            new Vector2(0f, 63f), new Vector2(1200f, 65f), TextMuted, FontStyles.Normal);
        _resultWave = CreateText(root, "Wave", string.Empty, 22,
            new Vector2(0f, -35f), new Vector2(600f, 45f), TextMain, FontStyles.Bold);
        CreateBar(root, new Vector2(0f, -95f), new Vector2(590f, 2f), new Color32(81, 117, 121, 255));

        Button retry = CreateButton(root, "Retry Mission", new Vector2(-233f, -190f),
            new Vector2(420f, 72f), Primary, _flow.RetryMission);
        CreateText(retry.transform, "Label", "ПОВТОРИТЬ", 23,
            Vector2.zero, new Vector2(390f, 55f), Color.white, FontStyles.Bold);

        Button menu = CreateButton(root, "Main Menu", new Vector2(233f, -190f),
            new Vector2(420f, 72f), Surface, _flow.ReturnToMainMenu);
        CreateText(menu.transform, "Label", "ГЛАВНОЕ МЕНЮ", 23,
            Vector2.zero, new Vector2(390f, 55f), TextMain, FontStyles.Bold);

        Button quit = CreateButton(root, "Quit", new Vector2(0f, -287f),
            new Vector2(240f, 52f), Surface, _flow.QuitGame);
        CreateText(quit.transform, "Label", "ВЫХОД", 17,
            Vector2.zero, new Vector2(220f, 40f), TextMuted, FontStyles.Normal);
    }

    private GameObject CreateScreen(string name)
    {
        GameObject screen = new GameObject(name, typeof(RectTransform), typeof(Image));
        screen.transform.SetParent(transform, false);
        RectTransform rect = (RectTransform)screen.transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        screen.GetComponent<Image>().color = Background;
        return screen;
    }

    private static void CreateBar(Transform parent, Vector2 position, Vector2 size, Color color)
    {
        GameObject bar = new GameObject("Rule", typeof(RectTransform), typeof(Image));
        bar.transform.SetParent(parent, false);
        SetRect((RectTransform)bar.transform, position, size);
        Image image = bar.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
    }

    private static TMP_Text CreateText(Transform parent, string name, string content, int fontSize,
        Vector2 position, Vector2 size, Color color, FontStyles style)
    {
        GameObject element = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        element.transform.SetParent(parent, false);
        SetRect((RectTransform)element.transform, position, size);
        TMP_Text text = element.GetComponent<TextMeshProUGUI>();
        text.text = content;
        text.fontSize = fontSize;
        text.fontStyle = style;
        text.color = color;
        text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.raycastTarget = false;
        return text;
    }

    private static Button CreateButton(Transform parent, string name, Vector2 position, Vector2 size,
        Color background, Action action)
    {
        GameObject element = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        element.transform.SetParent(parent, false);
        SetRect((RectTransform)element.transform, position, size);
        Image image = element.GetComponent<Image>();
        image.color = background;
        Button button = element.GetComponent<Button>();
        button.targetGraphic = image;
        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1.15f, 1.15f, 1.15f, 1f);
        colors.pressedColor = new Color(.8f, .8f, .8f, 1f);
        colors.selectedColor = Color.white;
        button.colors = colors;
        button.onClick.AddListener(() => action());
        return button;
    }

    private static void SetRect(RectTransform rect, Vector2 position, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }
}
