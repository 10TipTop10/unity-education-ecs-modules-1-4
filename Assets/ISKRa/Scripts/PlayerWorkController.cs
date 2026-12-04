using UnityEngine;

public sealed class PlayerWorkController : MonoBehaviour
{
    [SerializeField] private PlayerMovement _movement;
    [SerializeField] private WeaponController _weapons;
    [SerializeField] private EnemyTargeting _targeting;
    [SerializeField] private Durability _durability;
    [SerializeField] private ScrapStorage _storage;
    [SerializeField, Min(.1f)] private float _repairRange = 2f;
    [SerializeField, Min(.05f)] private float _repairInterval = .2f;
    [SerializeField, Min(1)] private int _durabilityPerScrap = 5;
    [SerializeField, Range(.1f, 1f)] private float _repairSpeedMultiplier = .7f;
    [SerializeField, Range(.1f, 1f)] private float _combatDamageMultiplier = .75f;

    private readonly Collider[] _nearby = new Collider[64];
    private BuildSite[] _sites;
    private Durability _repairTarget;
    private float _nextRepairTime;

    public bool IsWorking { get; private set; }
    public bool IsRepairing => _repairTarget != null;
    public Durability RepairTarget => _repairTarget;
    public Durability CurrentTarget { get; private set; }
    public int DurabilityPerScrap => _durabilityPerScrap;
    public int AvailableScrap => _storage != null ? _storage.CurrentScrap : 0;

    private void Awake()
    {
        if (_movement == null) _movement = GetComponent<PlayerMovement>();
        if (_weapons == null) _weapons = GetComponent<WeaponController>();
        if (_targeting == null) _targeting = GetComponent<EnemyTargeting>();
        if (_durability == null) _durability = GetComponent<Durability>();
        if (_storage == null) _storage = FindFirstObjectByType<ScrapStorage>();
        _sites = FindObjectsByType<BuildSite>(FindObjectsSortMode.None);
    }

    private void OnEnable() => ApplyMode();

    private void OnDisable()
    {
        _repairTarget = null;
        IsWorking = false;
        CurrentTarget = null;
        ApplyMode();
    }

    private void Update()
    {
        CurrentTarget = FindRepairTarget();
        BuildSite workSite = FindWorkSite();
        if (workSite != null && workSite.State == BuildSiteState.Upgrading &&
            workSite.TowerDurability != null &&
            workSite.TowerDurability.CurrentDurability < workSite.TowerDurability.MaxDurability)
            StartRepair(workSite.TowerDurability);

        if (_repairTarget != null &&
            (_repairTarget != CurrentTarget || _repairTarget.CurrentDurability >= _repairTarget.MaxDurability))
            StopRepair();

        bool working = _repairTarget != null || workSite != null;
        if (working != IsWorking)
        {
            IsWorking = working;
            ApplyMode();
        }

        if (_repairTarget == null || Time.time < _nextRepairTime || _storage == null ||
            !_storage.TrySpendScrap(1)) return;
        _repairTarget.Repair(_durabilityPerScrap);
        _nextRepairTime = Time.time + _repairInterval;
    }

    public bool StartRepair(Durability target)
    {
        if (target == null || target != CurrentTarget ||
            target.CurrentDurability >= target.MaxDurability) return false;
        if (_repairTarget == target) return true;
        _repairTarget = target;
        _nextRepairTime = 0f;
        return true;
    }

    public void StopRepair()
    {
        _repairTarget = null;
    }

    private BuildSite FindWorkSite()
    {
        foreach (BuildSite site in _sites)
            if (site != null && site.PlayerInside &&
                (site.State == BuildSiteState.Building || site.State == BuildSiteState.Upgrading))
                return site;
        return null;
    }

    private Durability FindRepairTarget()
    {
        Durability tower = FindNearbyTower();
        if (tower != null) return tower;

        int count = Physics.OverlapSphereNonAlloc(transform.position, _repairRange,
            _nearby, Physics.AllLayers, QueryTriggerInteraction.Ignore);
        Durability nearest = null;
        float nearestDistance = _repairRange * _repairRange;

        for (int i = 0; i < count; i++)
        {
            Collider collider = _nearby[i];
            if (collider.GetComponentInParent<EnemyTarget>() != null) continue;
            Durability candidate = collider.GetComponentInParent<Durability>();
            if (candidate == null || candidate == _durability) continue;

            float distance = (collider.ClosestPoint(transform.position) - transform.position).sqrMagnitude;
            if (distance >= nearestDistance) continue;
            nearestDistance = distance;
            nearest = candidate;
        }

        return nearest;
    }

    private Durability FindNearbyTower()
    {
        Durability nearest = null;
        float nearestDistance = _repairRange * _repairRange;

        foreach (TowerLevel tower in TowerLevel.BuiltTowers)
        {
            if (tower == null) continue;
            Durability candidate = tower.GetComponent<Durability>();
            if (candidate == null || candidate.CurrentDurability >= candidate.MaxDurability) continue;

            Vector3 offset = tower.transform.position - transform.position;
            offset.y = 0f;
            float distance = offset.sqrMagnitude;
            if (distance >= nearestDistance) continue;
            nearestDistance = distance;
            nearest = candidate;
        }

        return nearest;
    }

    private void ApplyMode()
    {
        if (_movement != null) _movement.SpeedMultiplier = IsWorking ? _repairSpeedMultiplier : 1f;
        if (_weapons != null) _weapons.WeaponsEnabled = !IsWorking;
        if (_targeting != null) _targeting.TargetingEnabled = !IsWorking;
        if (_durability != null) _durability.DamageMultiplier = IsWorking ? 1f : _combatDamageMultiplier;
    }
}
