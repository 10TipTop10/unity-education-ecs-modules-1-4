using UnityEngine;

public sealed class EnergyShield : MonoBehaviour
{
    [SerializeField] private Durability _durability;
    [SerializeField] private GameObject _assembly;
    [SerializeField] private GameObject _panel;
    [SerializeField] private Collider _panelCollider;
    [SerializeField] private MeshRenderer _panelRenderer;
    [SerializeField] private bool _installed;
    [SerializeField, Min(1)] private int _upgradeCost = 20;
    [SerializeField] private Color _panelColor = new Color(.08f, .72f, 1f, .28f);
    [SerializeField, Min(.05f)] private float _fadeInDuration = .65f;
    [SerializeField, Min(.05f)] private float _fadeOutDuration = .8f;

    private MissionController _mission;
    private MaterialPropertyBlock _properties;
    private float _flashUntil;
    private float _visibility;
    private bool _shieldEnabled;

    public bool IsActive => _shieldEnabled;
    public bool IsInstalled => _installed;
    public int UpgradeCost => _upgradeCost;
    public Durability Durability => _durability;

    public bool TryInstall(ScrapStorage storage)
    {
        if (_installed || storage == null || _durability == null ||
            _durability.CurrentDurability < _durability.MaxDurability ||
            !storage.TrySpendScrap(_upgradeCost)) return false;

        _installed = true;
        Refresh();
        return true;
    }

    private void Start()
    {
        _mission = FindFirstObjectByType<MissionController>();
        if (_mission != null) _mission.StateChanged += OnMissionStateChanged;
        if (_durability != null) _durability.OnDurabilityChange += OnDurabilityChanged;
        Refresh();
    }

    private void OnDestroy()
    {
        if (_mission != null) _mission.StateChanged -= OnMissionStateChanged;
        if (_durability != null) _durability.OnDurabilityChange -= OnDurabilityChanged;
    }

    public void Absorb(int damage)
    {
        if (!IsActive || _durability == null) return;
        _flashUntil = Time.time + .18f;
        _durability.TakeDamage(damage);
        Refresh();
    }

    private void Update()
    {
        float target = _shieldEnabled ? 1f : 0f;
        float duration = _shieldEnabled ? _fadeInDuration : _fadeOutDuration;
        _visibility = Mathf.MoveTowards(_visibility, target, Time.deltaTime / duration);
        if (_panel != null && _visibility <= 0f && !_shieldEnabled) _panel.SetActive(false);
        UpdateAppearance();
    }

    private void UpdateAppearance()
    {
        if (_panelRenderer == null) return;
        _properties ??= new MaterialPropertyBlock();
        _panelRenderer.GetPropertyBlock(_properties);
        float health = _durability != null
            ? (float)_durability.CurrentDurability / _durability.MaxDurability : 1f;
        Color color = Time.time < _flashUntil ? Color.white : _panelColor;
        color.a = (Time.time < _flashUntil ? .7f : Mathf.Lerp(.12f, _panelColor.a, health) +
            Mathf.Sin(Time.time * 3f) * .025f) * _visibility;
        _properties.SetColor("_BaseColor", color);
        _panelRenderer.SetPropertyBlock(_properties);
    }

    private void OnMissionStateChanged(MissionState state) => Refresh();
    private void OnDurabilityChanged(int current, int maximum) => Refresh();

    private void Refresh()
    {
        if (_assembly != null) _assembly.SetActive(_installed);
        bool wave = _mission != null &&
            (_mission.CurrentState == MissionState.WaveIncoming || _mission.CurrentState == MissionState.Wave);
        _shieldEnabled = _installed && wave && _durability != null && _durability.CurrentDurability > 0;
        if (_panel != null && _shieldEnabled) _panel.SetActive(true);
        if (_panelCollider != null) _panelCollider.enabled = _shieldEnabled;
        UpdateAppearance();
    }
}
