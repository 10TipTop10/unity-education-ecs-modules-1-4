using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public sealed class BuildSiteMenu : MonoBehaviour
{
    [SerializeField] private TowerCatalog _catalog;

    private BuildSite[] _sites;
    private PlayerIdentity _player;
    private PlayerWorkController _repairMode;
    private BuildSite _activeSite;
    private BuildSiteState _displayedState;
    private bool _isOpen;
    private int _lastScrap;
    private GameObject _panel;
    private GameObject _prompt;
    private TMP_Text _promptText;
    private TMP_Text _header;
    private TMP_Text _details;
    private readonly Button[] _choices = new Button[4];
    private readonly TMP_Text[] _choiceTexts = new TMP_Text[4];
    private Button _primary;
    private Button _secondary;
    private Button _repair;
    private TMP_Text _primaryText;
    private TMP_Text _secondaryText;
    private TMP_Text _repairText;
    public BuildSite ActiveSite => _activeSite;
    public bool IsOpen => _isOpen;

    private void Awake()
    {
        _sites = FindObjectsByType<BuildSite>(FindObjectsSortMode.None);
        _player = FindFirstObjectByType<PlayerIdentity>();
        _repairMode = FindFirstObjectByType<PlayerWorkController>();
        CreateInterface();
    }

    private void Update()
    {
        BuildSite nearest = FindNearbySite();
        if (nearest != _activeSite)
        {
            if (_activeSite != null) _activeSite.Changed -= OnSiteChanged;
            _activeSite = nearest;
            if (_activeSite != null) _activeSite.Changed += OnSiteChanged;
            _isOpen = false;
            UpdateVisibility();
        }

        if (_activeSite == null) return;

        if (_panel.activeSelf)
            RefreshDetails();

        if (Keyboard.current == null) return;

        if (Keyboard.current.eKey.wasPressedThisFrame)
        {
            _isOpen = !_isOpen;
            UpdateVisibility();
        }
        else if (_isOpen && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            _isOpen = false;
            UpdateVisibility();
        }
    }

    private BuildSite FindNearbySite()
    {
        if (_player == null) return null;
        if (_repairMode != null && _repairMode.CurrentTarget != null &&
            _repairMode.CurrentTarget.GetComponent<EnergyShield>() != null) return null;
        BuildSite nearest = null;
        float shortest = float.PositiveInfinity;
        foreach (BuildSite site in _sites)
        {
            if (site == null || !site.PlayerInside) continue;
            float distance = (site.InteractionPosition - _player.transform.position).sqrMagnitude;
            if (distance >= shortest) continue;
            shortest = distance;
            nearest = site;
        }
        return nearest;
    }

    private void OnSiteChanged()
    {
        if (_activeSite != null && !_activeSite.PlayerInside)
        {
            _activeSite.Changed -= OnSiteChanged;
            _activeSite = null;
            _isOpen = false;
            UpdateVisibility();
            return;
        }
        if (_activeSite.State != _displayedState) UpdateVisibility();
        else RefreshDetails();
    }

    private void UpdateVisibility()
    {
        bool nearby = _activeSite != null;
        bool hasStructure = nearby && _activeSite.State != BuildSiteState.Empty;
        _prompt.SetActive(nearby && !hasStructure && !_isOpen);
        _panel.SetActive(nearby && _isOpen);
        if (!nearby) return;
        _promptText.text = "E — ВЫБРАТЬ СООРУЖЕНИЕ";
        if (_panel.activeSelf) RenderPanel();
    }

    private void RenderPanel()
    {
        if (_activeSite == null) return;
        _displayedState = _activeSite.State;
        RectTransform detailsRect = (RectTransform)_details.transform;
        detailsRect.anchoredPosition = _displayedState == BuildSiteState.Built
            ? new Vector2(0f, 38f) : new Vector2(0f, 115f);
        detailsRect.sizeDelta = _displayedState == BuildSiteState.Built
            ? new Vector2(900f, 150f) : new Vector2(900f, 70f);
        foreach (Button choice in _choices) choice.gameObject.SetActive(false);
        _primary.gameObject.SetActive(false);
        _secondary.gameObject.SetActive(false);
        _repair.gameObject.SetActive(false);
        LayoutBuiltActions(false);

        switch (_displayedState)
        {
            case BuildSiteState.Empty:
                _header.text = "ВЫБОР СООРУЖЕНИЯ";
                _details.text = $"Сырьё: {_activeSite.AvailableScrap}   •   E / Esc — закрыть";
                if (_catalog == null || _catalog.Towers == null) break;

                for (int i = 0; i < Mathf.Min(_choices.Length, _catalog.Towers.Length); i++)
                {
                    TowerDefinition tower = _catalog.Towers[i];
                    if (tower == null) continue;
                    Button button = _choices[i];
                    button.gameObject.SetActive(true);
                    _choiceTexts[i].text = $"{tower.DisplayName}  •  {tower.BuildCost} сырья\n" +
                        $"{tower.Description}\nУрон {tower.Damage(1)}  Дальность {tower.Range(1):0.0}  Интервал {tower.FireInterval(1):0.00} с";
                    button.onClick.RemoveAllListeners();
                    button.onClick.AddListener(() => _activeSite.SelectTower(tower));
                }
                break;

            case BuildSiteState.Building:
                _header.text = $"СТРОИТСЯ: {_activeSite.SelectedTower.DisplayName}";
                _primary.gameObject.SetActive(_isOpen);
                _primary.interactable = true;
                _primaryText.text = $"ОТМЕНИТЬ — ВЕРНУТЬ {_activeSite.PaidScrap} СЫРЬЯ";
                _primary.onClick.RemoveAllListeners();
                _primary.onClick.AddListener(() => _activeSite.CancelConstruction());
                break;

            case BuildSiteState.Built:
                TowerDefinition current = _activeSite.SelectedTower;
                int level = _activeSite.Level;
                Durability towerDurability = _activeSite.TowerDurability;
                bool needsRepair = towerDurability == null || towerDurability.CurrentDurability < towerDurability.MaxDurability;
                _header.text = $"{current.DisplayName.ToUpperInvariant()}  •  УРОВЕНЬ {level}/{current.MaxLevel}";
                _primary.gameObject.SetActive(_isOpen);
                _primary.interactable = !needsRepair && level < current.MaxLevel;

                if (needsRepair)
                {
                    _primaryText.text = "СНАЧАЛА ВОССТАНОВИТЬ БАШНЮ";
                }
                else if (level < current.MaxLevel)
                {
                    int cost = current.UpgradeCost(level);
                    _primaryText.text = $"УЛУЧШИТЬ ДО {level + 1} УР. — {cost} СЫРЬЯ";
                    _primary.onClick.RemoveAllListeners();
                    _primary.onClick.AddListener(() => _activeSite.StartUpgrade());
                }
                else
                {
                    _primaryText.text = "МАКСИМАЛЬНЫЙ УРОВЕНЬ";
                    _primary.interactable = false;
                }
                _secondary.gameObject.SetActive(_isOpen);
                _secondaryText.text = $"СНЕСТИ — ВЕРНУТЬ {_activeSite.DemolitionRefund} СЫРЬЯ";
                _secondary.onClick.RemoveAllListeners();
                _secondary.onClick.AddListener(() => _activeSite.Demolish());
                _repair.onClick.RemoveAllListeners();
                _repair.onClick.AddListener(ToggleTowerRepair);
                break;

            case BuildSiteState.Upgrading:
                TowerDefinition upgrading = _activeSite.SelectedTower;
                _header.text = $"УЛУЧШЕНИЕ: {upgrading.DisplayName.ToUpperInvariant()}  •  УРОВЕНЬ {_activeSite.Level + 1}";
                _primary.gameObject.SetActive(_isOpen);
                _primary.interactable = true;
                _primary.onClick.RemoveAllListeners();
                _primary.onClick.AddListener(() => _activeSite.CancelUpgrade());
                _secondary.gameObject.SetActive(_isOpen);
                _secondary.onClick.RemoveAllListeners();
                _secondary.onClick.AddListener(() => _activeSite.Demolish());
                break;
        }

        RefreshDetails();
    }

    private void ToggleTowerRepair()
    {
        if (_repairMode == null || _activeSite == null) return;
        Durability tower = _activeSite.TowerDurability;
        if (_repairMode.RepairTarget == tower) _repairMode.StopRepair();
        else _repairMode.StartRepair(tower);

        RefreshDetails();
    }

    private void RefreshDetails()
    {
        if (_activeSite == null) return;
        _lastScrap = _activeSite.AvailableScrap;

        if (_displayedState == BuildSiteState.Empty)
        {
            _details.text = $"Сырьё: {_lastScrap}   •   E / Esc — закрыть";
        }
        else if (_displayedState == BuildSiteState.Building)
        {
            _details.text = $"Оплачено {_activeSite.PaidScrap}/{_activeSite.BuildCost}      Сырьё: {_activeSite.AvailableScrap}\n";
            _primaryText.text = $"ОТМЕНИТЬ — ВЕРНУТЬ {_activeSite.PaidScrap} СЫРЬЯ";
        }
        else if (_displayedState == BuildSiteState.Built)
        {
            TowerDefinition tower = _activeSite.SelectedTower;
            int level = _activeSite.Level;
            Durability durability = _activeSite.TowerDurability;
            string health = durability != null
                ? $"{durability.CurrentDurability}/{durability.MaxDurability}"
                : "—";
            bool needsRepair = durability == null || durability.CurrentDurability < durability.MaxDurability;
            _repair.gameObject.SetActive(_isOpen && needsRepair);
            bool repairing = _repairMode != null && _repairMode.RepairTarget == durability;
            bool canReach = _repairMode != null && _repairMode.CurrentTarget == durability;
            _repair.interactable = durability != null && (repairing || canReach);
            _repairText.text = repairing ? "ОСТАНОВИТЬ РЕМОНТ" :
                canReach ? "НАЧАТЬ РЕМОНТ" : "Слишком далеко";
            LayoutBuiltActions(needsRepair);
            _primary.interactable = !needsRepair && level < tower.MaxLevel;
            if (needsRepair) _primaryText.text = "СНАЧАЛА ВОССТАНОВИТЬ БАШНЮ";
            else if (level < tower.MaxLevel)
                _primaryText.text = $"УЛУЧШИТЬ ДО {level + 1} УР. — {tower.UpgradeCost(level)} СЫРЬЯ";
            string condition = durability != null && !durability.IsOperational
                ? "НЕ РАБОТАЕТ" : "РАБОТАЕТ";
            _details.text = $"ОСОБЕННОСТЬ: {tower.Description}\n" +
                            $"ПРОЧНОСТЬ {health}  /  {condition}    УРОВЕНЬ {level}/{tower.MaxLevel}\n" +
                            $"Урон {tower.Damage(level)}   Дальность {tower.Range(level):0.0}   Интервал {tower.FireInterval(level):0.00} с\n" +
                            (_isOpen ? "Esc — закрыть меню" : "E — открыть меню") +
                            $"  •  Сырьё: {_activeSite.AvailableScrap}";
            _secondaryText.text = $"СНЕСТИ — ВЕРНУТЬ {_activeSite.DemolitionRefund} СЫРЬЯ";
        }
        else if (_displayedState == BuildSiteState.Upgrading)
        {
            Durability durability = _activeSite.TowerDurability;
            bool damaged = durability == null || durability.CurrentDurability < durability.MaxDurability;
            _details.text = $"Вложено в улучшение {_activeSite.UpgradePaid}/{_activeSite.UpgradeCost}      Сырьё: {_activeSite.AvailableScrap}\n" +
                            (damaged ? "Улучшение приостановлено до полного ремонта башни." :
                            "Оставайтесь на площадке для расхода сырья.");
            _primaryText.text = $"ОТМЕНИТЬ — ВЕРНУТЬ {_activeSite.UpgradePaid} СЫРЬЯ";
            _secondaryText.text = $"СНЕСТИ — ВЕРНУТЬ {_activeSite.DemolitionRefund} СЫРЬЯ";
        }
    }

    private void LayoutBuiltActions(bool needsRepair)
    {
        RectTransform primary = (RectTransform)_primary.transform;
        RectTransform secondary = (RectTransform)_secondary.transform;
        if (needsRepair)
        {
            primary.anchoredPosition = new Vector2(0f, -118f);
            primary.sizeDelta = new Vector2(280f, 64f);
            ((RectTransform)_primaryText.transform).sizeDelta = new Vector2(268f, 56f);
            secondary.anchoredPosition = new Vector2(300f, -118f);
            secondary.sizeDelta = new Vector2(280f, 64f);
            ((RectTransform)_secondaryText.transform).sizeDelta = new Vector2(268f, 56f);
        }
        else
        {
            primary.anchoredPosition = new Vector2(-225f, -118f);
            primary.sizeDelta = new Vector2(430f, 64f);
            ((RectTransform)_primaryText.transform).sizeDelta = new Vector2(418f, 56f);
            secondary.anchoredPosition = new Vector2(225f, -118f);
            secondary.sizeDelta = new Vector2(430f, 64f);
            ((RectTransform)_secondaryText.transform).sizeDelta = new Vector2(418f, 56f);
        }
    }

    private void CreateInterface()
    {
        _prompt = CreateBox("BuildPrompt", 450, 44, 0, 24);
        _promptText = CreateText(_prompt.transform, "PromptText", 18, TextAlignmentOptions.Center, 0, 0, 440, 40);
        _prompt.SetActive(false);

        _panel = CreateBox("BuildMenu", 940, 390, 0, 24);
        _header = CreateText(_panel.transform, "Header", 23, TextAlignmentOptions.Center, 0, 164, 900, 38);
        _details = CreateText(_panel.transform, "Details", 17, TextAlignmentOptions.Center, 0, 115, 900, 70);

        for (int i = 0; i < _choices.Length; i++)
        {
            int column = i % 2;
            int row = i / 2;
            _choices[i] = CreateButton(_panel.transform, $"TowerChoice{i}", column == 0 ? -225 : 225, 22 - row * 92, 440, 84, out _choiceTexts[i]);
        }
        _primary = CreateButton(_panel.transform, "PrimaryAction", -225, -118, 430, 64, out _primaryText);
        _secondary = CreateButton(_panel.transform, "SecondaryAction", 225, -118, 430, 64, out _secondaryText);
        _repair = CreateButton(_panel.transform, "RepairAction", -300, -118, 280, 64, out _repairText);
        _panel.SetActive(false);
    }

    private GameObject CreateBox(string name, float width, float height, float x, float y)
    {
        GameObject box = new(name, typeof(RectTransform), typeof(Image));
        box.transform.SetParent(transform, false);
        RectTransform rect = (RectTransform)box.transform;
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.anchoredPosition = new Vector2(x, y);
        rect.sizeDelta = new Vector2(width, height);
        box.GetComponent<Image>().color = new Color(0.04f, 0.08f, 0.12f, 0.95f);
        return box;
    }

    private static TMP_Text CreateText(Transform parent, string name, int size, TextAlignmentOptions alignment,
        float x, float y, float width, float height)
    {
        GameObject element = new(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        element.transform.SetParent(parent, false);
        RectTransform rect = (RectTransform)element.transform;
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(x, y);
        rect.sizeDelta = new Vector2(width, height);
        TMP_Text label = element.GetComponent<TextMeshProUGUI>();
        label.fontSize = size;
        label.color = Color.white;
        label.alignment = alignment;
        label.textWrappingMode = TextWrappingModes.Normal;
        label.raycastTarget = false;
        return label;
    }

    private static Button CreateButton(Transform parent, string name, float x, float y, float width, float height, out TMP_Text label)
    {
        GameObject element = new(name, typeof(RectTransform), typeof(Image), typeof(Button));
        element.transform.SetParent(parent, false);
        RectTransform rect = (RectTransform)element.transform;
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(x, y);
        rect.sizeDelta = new Vector2(width, height);
        Image image = element.GetComponent<Image>();
        image.color = new Color(0.14f, 0.23f, 0.29f, 1f);
        Button button = element.GetComponent<Button>();
        button.targetGraphic = image;
        label = CreateText(element.transform, "Label", 16, TextAlignmentOptions.Center, 0, 0, width - 12, height - 8);
        return button;
    }

    private void OnDestroy()
    {
        if (_activeSite != null) _activeSite.Changed -= OnSiteChanged;
    }
}
