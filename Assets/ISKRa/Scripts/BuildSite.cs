using System;
using System.Collections.Generic;
using UnityEngine;

public enum BuildSiteState { Empty, Building, Built, Upgrading }

public sealed class BuildSite : MonoBehaviour
{
    [SerializeField] private Transform _buildPoint;
    [SerializeField] private GameObject _siteVisual;
    [SerializeField] private ScrapStorage _storage;
    [SerializeField, Min(0.01f)] private float _paymentInterval = 0.1f;
    [SerializeField] private PlayerWorkController _repairMode;
    private PlayerLife _playerLife;
    private Durability _playerDurability;

    private readonly HashSet<Collider> _playerColliders = new();
    private TowerDefinition _selectedTower;
    private GameObject _towerInstance;
    private TowerLevel _towerLevel;
    private int _paidScrap;
    private int _totalInvested;
    private int _upgradePaid;
    private int _upgradeCost;
    private float _nextPaymentTime;

    public event Action Changed;
    public BuildSiteState State { get; private set; }
    public TowerDefinition SelectedTower => _selectedTower;
    public int PaidScrap => _paidScrap;
    public int BuildCost => _selectedTower != null ? _selectedTower.BuildCost : 0;
    public int Level => _towerLevel != null ? _towerLevel.Level : 0;
    public int TotalInvested => _totalInvested;
    public int UpgradePaid => _upgradePaid;
    public int UpgradeCost => _upgradeCost;
    public int AvailableScrap => _storage != null ? _storage.CurrentScrap : 0;
    public int DemolitionRefund => (State == BuildSiteState.Built || State == BuildSiteState.Upgrading) && _selectedTower != null
        ? _totalInvested * _selectedTower.DemolitionRefundPercent / 100 + _upgradePaid : 0;
    public bool PlayerInside => _playerColliders.Count > 0 && (_playerLife == null || !_playerLife.IsDestroyed);
    public Vector3 InteractionPosition => _buildPoint != null ? _buildPoint.position : transform.position;
    public Durability TowerDurability => _towerInstance != null ? _towerInstance.GetComponent<Durability>() : null;
    public bool CanManage => PlayerInside;

    private void Awake()
    {
        if (_repairMode == null) _repairMode = FindFirstObjectByType<PlayerWorkController>();
        _playerLife = FindFirstObjectByType<PlayerLife>();
        if (_playerLife != null) _playerDurability = _playerLife.GetComponent<Durability>();
    }

    private void OnEnable()
    {
        if (_playerDurability != null) _playerDurability.Depleted += OnPlayerDepleted;
    }

    private void OnPlayerDepleted()
    {
        _playerColliders.Clear();
        Changed?.Invoke();
    }

    public bool SelectTower(TowerDefinition tower)
    {
        if (!PlayerInside || !CanManage || State != BuildSiteState.Empty || tower == null || tower.Prefab == null || _storage == null || _buildPoint == null)
            return false;

        _selectedTower = tower;
        if (_repairMode != null) _repairMode.StopRepair();
        _paidScrap = 0;
        _totalInvested = 0;
        _nextPaymentTime = 0f;
        State = BuildSiteState.Building;
        Changed?.Invoke();
        return true;
    }

    private void Update()
    {
        if (!PlayerInside || !CanManage || (State != BuildSiteState.Building && State != BuildSiteState.Upgrading) || Time.time < _nextPaymentTime)
            return;

        if (State == BuildSiteState.Upgrading &&
            (TowerDurability == null || TowerDurability.CurrentDurability < TowerDurability.MaxDurability ||
             _repairMode.IsRepairing ||
             (_repairMode.CurrentTarget != null &&
              _repairMode.CurrentTarget.CurrentDurability < _repairMode.CurrentTarget.MaxDurability)))
            return;

        _nextPaymentTime = Time.time + _paymentInterval;
        if (!_storage.TrySpendScrap(1)) return;

        if (State == BuildSiteState.Building)
        {
            _paidScrap++;
            _totalInvested++;
            if (_paidScrap >= _selectedTower.BuildCost)
                CompleteBuild();
        }
        else
        {
            _upgradePaid++;
            if (_upgradePaid >= _upgradeCost)
                CompleteUpgrade();
        }

        Changed?.Invoke();
    }

    private void CompleteBuild()
    {
        _towerInstance = Instantiate(_selectedTower.Prefab, _buildPoint.position, _buildPoint.rotation);
        _towerLevel = _towerInstance.GetComponent<TowerLevel>();

        if (_towerLevel == null) _towerLevel = _towerInstance.AddComponent<TowerLevel>();
        _towerLevel.Initialize(_selectedTower);

        if (_siteVisual != null) _siteVisual.SetActive(false);
        State = BuildSiteState.Built;
    }

    public bool CancelConstruction()
    {
        if (!PlayerInside || !CanManage || State != BuildSiteState.Building) return false;
        _storage.AddScrap(_paidScrap);

        ResetSite();

        return true;
    }

    public bool StartUpgrade()
    {
        if (!PlayerInside || !CanManage || State != BuildSiteState.Built || _towerLevel == null ||
            TowerDurability == null || TowerDurability.CurrentDurability < TowerDurability.MaxDurability ||
            _towerLevel.Level >= _selectedTower.MaxLevel)
            return false;

        _upgradeCost = _selectedTower.UpgradeCost(_towerLevel.Level);

        if (_repairMode != null) _repairMode.StopRepair();
        _upgradePaid = 0;
        _nextPaymentTime = 0f;
        State = BuildSiteState.Upgrading;
        Changed?.Invoke();
        return true;
    }

    private void CompleteUpgrade()
    {
        _totalInvested += _upgradePaid;
        _towerLevel.SetLevel(_towerLevel.Level + 1);
        _upgradePaid = 0;
        _upgradeCost = 0;
        State = BuildSiteState.Built;
    }

    public bool CancelUpgrade()
    {
        if (!PlayerInside || !CanManage || State != BuildSiteState.Upgrading) return false;
        _storage.AddScrap(_upgradePaid);
        _upgradePaid = 0;
        _upgradeCost = 0;
        State = BuildSiteState.Built;
        Changed?.Invoke();
        return true;
    }

    public bool Demolish()
    {
        if (!PlayerInside || !CanManage || (State != BuildSiteState.Built && State != BuildSiteState.Upgrading)) return false;
        if (_repairMode != null) _repairMode.StopRepair();
        _storage.AddScrap(DemolitionRefund);
        if (_towerInstance != null) Destroy(_towerInstance);
        ResetSite();
        return true;
    }

    private void ResetSite()
    {
        _selectedTower = null;
        _towerInstance = null;
        _towerLevel = null;
        _paidScrap = 0;
        _totalInvested = 0;
        _upgradePaid = 0;
        _upgradeCost = 0;
        State = BuildSiteState.Empty;
        if (_siteVisual != null) _siteVisual.SetActive(true);
        Changed?.Invoke();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.GetComponentInParent<PlayerIdentity>() == null) return;
        if (_playerColliders.Add(other)) Changed?.Invoke();
    }

    private void OnTriggerExit(Collider other)
    {
        if (_playerColliders.Remove(other)) Changed?.Invoke();
    }

    private void OnDisable()
    {
        if (_playerDurability != null) _playerDurability.Depleted -= OnPlayerDepleted;
        _playerColliders.Clear();
    }
}
