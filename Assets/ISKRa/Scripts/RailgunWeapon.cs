using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class RailgunWeapon : Weapon
{
    public enum FirePhase { Ready, Charging, Firing, Cooling }

    [SerializeField] private int _damage = 30;
    [SerializeField] private float _fireInterval = 3.2f;
    [SerializeField] private float _chargeDuration = 1.1f;
    [SerializeField] private float _beamDuration = 0.18f;
    [SerializeField] private int _maxTargetsHit = 2;
    [SerializeField] private Durability _durability;
    [SerializeField] private EnemyTargeting _targeting;
    [SerializeField] private LineRenderer _chargeLine;
    [SerializeField] private LineRenderer _shotLine;

    private float _phaseEndTime;
    private float _nextChargeTime;
    private Vector3 _shotEnd;
    private Transform _chargeStart;
    private EnemyTarget _chargingTarget;
    private readonly HashSet<Durability> _damaged = new HashSet<Durability>();

    public FirePhase Phase { get; private set; }

    public void Configure(int damage, float range, float fireInterval, int level)
    {
        _damage = Mathf.Max(1, damage);
        _range = Mathf.Max(0.1f, range);
        _fireInterval = Mathf.Max(_chargeDuration + 0.4f, fireInterval);
        _maxTargetsHit = level >= 10 ? 4 : level >= 5 ? 3 : 2;
    }

    public void SetRig(Transform firePoint, Transform aimOrigin, Transform chargeStart)
    {
        ReleaseChargeTarget();
        _firePoint = firePoint;
        _aimOrigin = aimOrigin;
        _chargeStart = chargeStart;
        Phase = FirePhase.Ready;
        _nextChargeTime = Time.time;
        HideLines();
    }

    public void SetLines(LineRenderer chargeLine, LineRenderer shotLine)
    {
        _chargeLine = chargeLine;
        _shotLine = shotLine;
        HideLines();
    }

    private void Update()
    {
        if (Phase == FirePhase.Charging)
        {
            float progress = 1f - Mathf.Clamp01((_phaseEndTime - Time.time) / _chargeDuration);

            if (_chargeLine != null && _chargeStart != null && _firePoint != null)
            {
                _chargeLine.enabled = true;
                _chargeLine.SetPosition(0, _chargeStart.position);
                _chargeLine.SetPosition(1, Vector3.Lerp(_chargeStart.position, _firePoint.position, progress));
            }
        }
        else if (Phase == FirePhase.Firing && Time.time >= _phaseEndTime)
        {
            if (_shotLine != null) _shotLine.enabled = false;
            Phase = FirePhase.Cooling;
            _phaseEndTime = _nextChargeTime;
        }
        else if (Phase == FirePhase.Cooling && Time.time >= _phaseEndTime)
        {
            Phase = FirePhase.Ready;
        }
    }

    public override void Tick(EnemyTarget target)
    {
        if (_durability != null && !_durability.IsOperational)
        {
            CancelCharge();
            return;
        }

        if (Phase == FirePhase.Charging)
        {
            if (_chargingTarget == null || _chargingTarget.Durability == null ||
                _chargingTarget.Durability.CurrentDurability <= 0 ||
                (_chargingTarget.AimPosition - _firePoint.position).sqrMagnitude > _range * _range)
            {
                CancelCharge(true);
            }
            else if (Time.time >= _phaseEndTime)
            {
                if (CanAttack(_chargingTarget)) Fire(_chargingTarget);
                else if (Time.time >= _phaseEndTime + .45f) CancelCharge(true);
            }
            return;
        }

        if (Phase != FirePhase.Ready || Time.time < _nextChargeTime || !CanAttack(target)) return;
        Phase = FirePhase.Charging;
        _chargingTarget = target;
        if (_targeting != null) _targeting.LockTarget(target);
        _phaseEndTime = Time.time + _chargeDuration;
    }

    private void Fire(EnemyTarget target)
    {
        if (_chargeLine != null) _chargeLine.enabled = false;
        Vector3 origin = _firePoint.position;
        Vector3 toTarget = target.AimPosition - origin;

        if (toTarget.sqrMagnitude < .0001f)
        {
            CancelCharge(true);
            return;
        }

        Vector3 direction = toTarget.normalized;
        RaycastHit[] hits = Physics.RaycastAll(origin, direction, _range, Physics.AllLayers, QueryTriggerInteraction.Ignore);
        Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        _damaged.Clear();
        _shotEnd = origin + direction * _range;

        foreach (RaycastHit hit in hits)
        {
            if (hit.collider.transform.IsChildOf(transform.root)) continue;
            EnemyTarget enemy = hit.collider.GetComponentInParent<EnemyTarget>();
            if (enemy == null)
            {
                _shotEnd = hit.point;
                break;
            }

            Durability durability = enemy.Durability;
            if (durability == null || !_damaged.Add(durability)) continue;
            durability.TakeDamage(_damage, null, DamageKind.Piercing);

            if (_damaged.Count >= _maxTargetsHit)
            {
                _shotEnd = hit.point;
                break;
            }
        }

        if (_shotLine != null)
        {
            _shotLine.SetPosition(0, origin);
            _shotLine.SetPosition(1, _shotEnd);
            _shotLine.enabled = true;
        }
        Phase = FirePhase.Firing;
        _phaseEndTime = Time.time + _beamDuration;
        _nextChargeTime = Time.time + Mathf.Max(0.4f, _fireInterval - _chargeDuration);

        ReleaseChargeTarget();
    }

    private void CancelCharge(bool ignoreTarget = false)
    {
        if (Phase != FirePhase.Charging) return;
        if (ignoreTarget && _targeting != null && _chargingTarget != null) _targeting.IgnoreTarget(_chargingTarget, 2f);

        ReleaseChargeTarget();

        Phase = FirePhase.Ready;
        _nextChargeTime = Time.time + .15f;
        if (_chargeLine != null) _chargeLine.enabled = false;
    }

    private void ReleaseChargeTarget()
    {
        if (_targeting != null && _chargingTarget != null)
            _targeting.ReleaseTarget(_chargingTarget);
        _chargingTarget = null;
    }

    private void HideLines()
    {
        if (_chargeLine != null) _chargeLine.enabled = false;
        if (_shotLine != null) _shotLine.enabled = false;
    }

    private void OnDisable()
    {
        HideLines();
        ReleaseChargeTarget();
        Phase = FirePhase.Ready;
    }

    public override void Stop()
    {
        HideLines();
        ReleaseChargeTarget();
        Phase = FirePhase.Ready;
        _nextChargeTime = Time.time + .15f;
    }
}
