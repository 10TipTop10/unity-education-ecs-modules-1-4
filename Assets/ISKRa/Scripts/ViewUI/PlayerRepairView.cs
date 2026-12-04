using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public sealed class PlayerRepairView : MonoBehaviour
{
    [SerializeField] private PlayerWorkController _repairMode;
    [SerializeField] private BuildSiteMenu _buildMenu;

    private ScrapStorage _storage;
    private GameObject _panel;
    private TMP_Text _title;
    private TMP_Text _durability;
    private TMP_Text _hint;
    private RectTransform _barFill;
    private Image _barImage;
    private Button _repairButton;
    private TMP_Text _repairButtonText;

    private void Awake()
    {
        if (_repairMode == null) _repairMode = FindFirstObjectByType<PlayerWorkController>();
        if (_buildMenu == null) _buildMenu = GetComponent<BuildSiteMenu>();

        _storage = FindFirstObjectByType<ScrapStorage>();
        CreateInterface();
    }

    private void Update()
    {
        if (_repairMode == null) return;
        BuildSite site = _buildMenu != null ? _buildMenu.ActiveSite : null;
        bool towerCard = site != null && site.TowerDurability != null;
        Durability target = towerCard ? site.TowerDurability :
            site == null ? _repairMode.CurrentTarget : null;
        bool visible = target != null && (_buildMenu == null || !_buildMenu.IsOpen);

        if (_panel.activeSelf != visible) _panel.SetActive(visible);
        if (!visible) return;

        _title.text = TargetName(target).ToUpperInvariant();
        _durability.text = $"ПРОЧНОСТЬ  {target.CurrentDurability}/{target.MaxDurability}";
        bool damaged = target.CurrentDurability < target.MaxDurability;
        bool repairing = _repairMode.RepairTarget == target;
        EnergyShield shield = target.GetComponent<EnergyShield>();
        bool canUpgradeShield = shield != null && !shield.IsInstalled && !damaged && !towerCard;

        if (!damaged)
            _hint.text = "Состояние исправно";
        else if (repairing)
            _hint.text = $"Ремонт идёт...  1 металлолом → {_repairMode.DurabilityPerScrap} прочности";
        else if (_repairMode.AvailableScrap > 0)
            _hint.text = $"1 металлолом - {_repairMode.DurabilityPerScrap} прочности";
        else
            _hint.text = "Не хватает металлолома для ремонта";
        if (towerCard) _hint.text = "E — управление башней";
        else if (shield != null && shield.IsInstalled)
            _hint.text = shield.IsActive ? "Энергетический щит активен" : "Щит включится во время волны";
        else if (canUpgradeShield)
            _hint.text = _repairMode.AvailableScrap >= shield.UpgradeCost
                ? "Установить энергетический щит" : "Нет сырья для строительства";

        bool showAction = (damaged || canUpgradeShield) && !towerCard;

        UpdateLayout(!showAction);

        _repairButton.gameObject.SetActive(showAction);
        _repairButton.interactable = canUpgradeShield
            ? _repairMode.AvailableScrap >= shield.UpgradeCost
            : repairing || _repairMode.AvailableScrap > 0;
        _repairButtonText.text = canUpgradeShield
            ? $"E — УСТАНОВИТЬ ЩИТ {shield.UpgradeCost} СЫРЬЯ"
            : repairing ? "ОСТАНОВИТЬ РЕМОНТ" : "E — НАЧАТЬ РЕМОНТ";

        if (showAction && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
            HandleAction();

        float health = (float)target.CurrentDurability / target.MaxDurability;
        _barFill.gameObject.SetActive(true);
        _barFill.sizeDelta = new Vector2(380f * health, 10f);
        _barImage.color = health < .3f ? new Color(.92f, .28f, .25f) :
            health < .6f ? new Color(.95f, .72f, .25f) : new Color(.18f, .76f, .88f);
    }

    private void UpdateLayout(bool compact)
    {
        RectTransform panel = (RectTransform)_panel.transform;

        panel.sizeDelta = new Vector2(420f, compact ? 134f : 178f);

        ((RectTransform)_title.transform).anchoredPosition = new Vector2(16f, compact ? 99f : 143f);
        ((RectTransform)_durability.transform).anchoredPosition = new Vector2(16f, compact ? 68f : 112f);
        ((RectTransform)_hint.transform).anchoredPosition = new Vector2(16f, compact ? 11f : 53f);
        ((RectTransform)_barFill.parent).anchoredPosition = new Vector2(20f, compact ? 48f : 91f);
    }

    private void ToggleRepair()
    {
        Durability target = _repairMode.CurrentTarget;

        if (target == null) return;
        if (_repairMode.RepairTarget == target) _repairMode.StopRepair();
        else _repairMode.StartRepair(target);
    }

    private void HandleAction()
    {
        Durability target = _repairMode.CurrentTarget;

        if (target == null) return;

        EnergyShield shield = target.GetComponent<EnergyShield>();

        if (shield != null && !shield.IsInstalled &&
            target.CurrentDurability == target.MaxDurability)
        {
            shield.TryInstall(_storage);
            return;
        }

        ToggleRepair();
    }

    private static string TargetName(Durability target)
    {
        TowerLevel tower = target.GetComponent<TowerLevel>();

        if (tower != null && tower.Definition != null)
            return $"{tower.Definition.DisplayName}  уровень {tower.Level}";

        EnergyShield shield = target.GetComponent<EnergyShield>();

        if (shield != null) return shield.IsInstalled ? "Энергетический щит" : "Бетонное ограждение";
        return target.name;
    }

    private void CreateInterface()
    {
        _panel = new GameObject("RepairDiagnostics", typeof(RectTransform), typeof(Image));
        _panel.transform.SetParent(transform, false);
        RectTransform panelRect = (RectTransform)_panel.transform;
        panelRect.anchorMin = panelRect.anchorMax = Vector2.zero;
        panelRect.pivot = Vector2.zero;
        panelRect.anchoredPosition = new Vector2(30f, 195f);
        panelRect.sizeDelta = new Vector2(420f, 178f);
        Image background = _panel.GetComponent<Image>();
        background.color = new Color(.04f, .08f, .12f, .9f);
        background.raycastTarget = false;

        _title = CreateText("Title", 19, new Vector2(16f, 143f), new Vector2(388f, 27f));
        _durability = CreateText("Durability", 17, new Vector2(16f, 112f), new Vector2(388f, 26f));
        _hint = CreateText("Hint", 14, new Vector2(16f, 53f), new Vector2(388f, 30f));

        GameObject bar = new GameObject("DurabilityBar", typeof(RectTransform), typeof(Image));
        bar.transform.SetParent(_panel.transform, false);
        RectTransform barRect = (RectTransform)bar.transform;
        barRect.anchorMin = barRect.anchorMax = Vector2.zero;
        barRect.pivot = Vector2.zero;
        barRect.anchoredPosition = new Vector2(20f, 91f);
        barRect.sizeDelta = new Vector2(380f, 10f);
        Image barBackground = bar.GetComponent<Image>();
        barBackground.color = new Color(.13f, .2f, .24f);
        barBackground.raycastTarget = false;

        GameObject fill = new GameObject("Fill", typeof(RectTransform), typeof(Image));
        fill.transform.SetParent(bar.transform, false);
        _barFill = (RectTransform)fill.transform;
        _barFill.anchorMin = _barFill.anchorMax = Vector2.zero;
        _barFill.pivot = Vector2.zero;
        _barFill.anchoredPosition = Vector2.zero;
        _barImage = fill.GetComponent<Image>();
        _barImage.raycastTarget = false;

        GameObject action = new GameObject("RepairAction", typeof(RectTransform), typeof(Image), typeof(Button));
        action.transform.SetParent(_panel.transform, false);
        RectTransform actionRect = (RectTransform)action.transform;
        actionRect.anchorMin = actionRect.anchorMax = Vector2.zero;
        actionRect.pivot = Vector2.zero;
        actionRect.anchoredPosition = new Vector2(20f, 10f);
        actionRect.sizeDelta = new Vector2(380f, 38f);
        Image actionImage = action.GetComponent<Image>();
        actionImage.color = new Color(.14f, .23f, .29f);
        _repairButton = action.GetComponent<Button>();
        _repairButton.targetGraphic = actionImage;
        _repairButton.onClick.AddListener(HandleAction);
        _repairButtonText = CreateText("RepairLabel", 16, new Vector2(30f, 12f), new Vector2(360f, 34f));
        _repairButtonText.transform.SetParent(action.transform, false);
        ((RectTransform)_repairButtonText.transform).anchoredPosition = new Vector2(10f, 2f);
        _panel.SetActive(false);
    }

    private TMP_Text CreateText(string name, int size, Vector2 position, Vector2 dimensions)
    {
        GameObject element = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        element.transform.SetParent(_panel.transform, false);
        RectTransform rect = (RectTransform)element.transform;
        rect.anchorMin = rect.anchorMax = Vector2.zero;
        rect.pivot = Vector2.zero;
        rect.anchoredPosition = position;
        rect.sizeDelta = dimensions;
        TMP_Text label = element.GetComponent<TextMeshProUGUI>();
        label.fontSize = size;
        label.color = Color.white;
        label.alignment = TextAlignmentOptions.Left;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.raycastTarget = false;

        return label;
    }
}
