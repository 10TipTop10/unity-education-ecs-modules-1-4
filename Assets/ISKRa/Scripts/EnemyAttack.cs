using System;
using UnityEngine;

public class EnemyAttack : MonoBehaviour
{
    [SerializeField] private EnemyMovement _enemyMovement;
    [SerializeField] private LineRenderer _attackBeam;
    [SerializeField] private bool _projectileAttack;
    [SerializeField, Min(.01f)] private float _beamDuration = .12f;
    [SerializeField] private Transform _firePoint;
    [SerializeField] private Transform _aimDirection;
    [SerializeField] private Transform _turret;
    [SerializeField] private Transform _barrelPitch;
    [SerializeField] private bool _meleeAttack;
    [SerializeField] private int _damage = 10;
    [SerializeField] private float _turretRotationSpeed = 180f;
    [SerializeField] private float _maxAimAngle = 5f;
    [SerializeField] private float _attackInterval = 1f;
    [SerializeField] private float _attackRange = 3f;
    [SerializeField, Min(0f)] private float _chargeDuration;
    [SerializeField] private DamageKind _damageKind = DamageKind.General;
    [SerializeField] private float _targetHeightOffset = 0.5f;

    private float _nextAttackTime;
    private Durability _baseTarget;
    private Durability _playerTarget;
    private Collider _baseCollider;
    private Collider _playerCollider;
    private EnemySettings _settings;
    private float _difficultyDamageMultiplier = 1f;
    private Vector3 _aimTargetPosition;
    private bool _hasAimTarget;
    private Durability _chargingTarget;
    private float _chargeStartTime;
    private float _beamHideTime;
    private Quaternion _barrelPitchRestRotation;
    private readonly RaycastHit[] _shieldHits = new RaycastHit[32];
    private readonly RaycastHit[] _obstacleHits = new RaycastHit[32];

    private int Damage => Mathf.Max(1, Mathf.RoundToInt(
        (_settings != null ? _settings.Damage : _damage) * _difficultyDamageMultiplier));
    private float AttackInterval => _settings != null ? _settings.AttackInterval : _attackInterval;
    private float AttackRange => _settings != null ? _settings.AttackRange : _attackRange;

    public bool IsMeleeAttacking { get; private set; }
    public bool HasAimTarget => _hasAimTarget;
    public Vector3 AimTargetPosition => _aimTargetPosition;
    public float ChargeProgress => _chargingTarget == null || _chargeDuration <= 0f ? 0f :
        Mathf.Clamp01((Time.time - _chargeStartTime) / _chargeDuration);
    public Durability LastShotTarget { get; private set; }
    public Durability LastShotOriginalTarget { get; private set; }
    public Vector3 LastShotPoint { get; private set; }
    public int LastShotDamage { get; private set; }
    public event Action Fired;

    private void Awake()
    {
        if (_barrelPitch != null) _barrelPitchRestRotation = _barrelPitch.localRotation;
        if (_attackBeam != null)
        {
            _attackBeam.enabled = false;
        }
    }

    private void Update()
    {
        Durability target = SelectTarget();

        if (target == null)
        {
            _chargingTarget = null;
            _hasAimTarget = false;
            IsMeleeAttacking = false;
            _enemyMovement.SetCombatState(false);
            if (_meleeAttack || _chargeDuration > 0f) _enemyMovement.SetFiring(false);
            UpdateBeam();
            return;
        }

        float distance = DistanceToTarget(target);

        bool targetInRange = distance <= AttackRange;

        if (_meleeAttack)
        {
            IsMeleeAttacking = targetInRange;
            _enemyMovement.SetCombatState(targetInRange);
            _enemyMovement.SetFiring(targetInRange);
            if (!targetInRange || Time.time < _nextAttackTime) return;

            target.TakeDamage(Damage, transform.position);
            _nextAttackTime = Time.time + AttackInterval;
            return;
        }

        Vector3 targetPosition = AimPosition(target);
        _aimTargetPosition = targetPosition;
        _hasAimTarget = true;
        if (_barrelPitch == null) RotateTurret(targetPosition);

        bool isAimedAtTarget = IsAimedAtTarget(targetPosition);

        bool hasLineOfSight = targetInRange && HasLineOfSight(target, targetPosition);
        bool canAttack = hasLineOfSight && isAimedAtTarget;
        if (!canAttack || target != _chargingTarget) _chargingTarget = null;

        _enemyMovement.SetCombatState(hasLineOfSight);
        if (_chargeDuration > 0f) _enemyMovement.SetFiring(_chargingTarget != null);
        Vector3 shieldPoint = targetPosition;
        EnergyShield shield = canAttack ? FindShieldBetween(targetPosition, out shieldPoint) : null;
        UpdateBeam();

        if (!canAttack) return;
        if (Time.time < _nextAttackTime) return;

        if (_chargeDuration > 0f)
        {
            if (_chargingTarget == null)
            {
                _chargingTarget = target;
                _chargeStartTime = Time.time;
                return;
            }
            if (Time.time - _chargeStartTime < _chargeDuration) return;
        }

        LastShotOriginalTarget = target;
        LastShotTarget = shield != null ? shield.Durability : target;
        LastShotPoint = shield != null ? shieldPoint : targetPosition;
        LastShotDamage = Damage;
        if (!_projectileAttack)
        {
            if (shield != null) shield.Absorb(Damage);
            else target.TakeDamage(Damage, _firePoint != null ? _firePoint.position : transform.position, _damageKind);
            if (_attackBeam != null)
            {
                _attackBeam.SetPosition(0, _firePoint.position);
                _attackBeam.SetPosition(1, LastShotPoint);
                _attackBeam.enabled = true;
                _beamHideTime = Time.time + _beamDuration;
            }
        }
        Fired?.Invoke();
        _chargingTarget = null;
        _nextAttackTime = Time.time + AttackInterval;
    }

    private void LateUpdate()
    {
        if (_barrelPitch == null || !_hasAimTarget || _turret == null) return;

        RotateTurret(_aimTargetPosition);
        Vector3 direction = _turret.InverseTransformDirection(_aimTargetPosition - _barrelPitch.position);
        float angle = -Mathf.Atan2(direction.y, direction.z) * Mathf.Rad2Deg;
        Vector3 pitchAxis = _barrelPitch.parent.InverseTransformDirection(_turret.right);
        Quaternion targetRotation = Quaternion.AngleAxis(Mathf.Clamp(angle, -35f, 25f), pitchAxis) *
            _barrelPitchRestRotation;
        _barrelPitch.localRotation = Quaternion.RotateTowards(
            _barrelPitch.localRotation, targetRotation, _turretRotationSpeed * Time.deltaTime);

        if (_attackBeam != null && _attackBeam.enabled && _firePoint != null)
            _attackBeam.SetPosition(0, _firePoint.position);
    }

    public void SetTargets(
        Durability baseTarget,
        Durability playerTarget)
    {
        _baseTarget = baseTarget;
        _playerTarget = playerTarget;
        _baseCollider = baseTarget != null ? baseTarget.GetComponent<Collider>() : null;
        _playerCollider = playerTarget != null ? playerTarget.GetComponent<Collider>() : null;
    }

    public void SetSettings(EnemySettings settings)
    {
        _settings = settings;
    }

    public void SetDifficultyDamageMultiplier(float multiplier)
    {
        _difficultyDamageMultiplier = multiplier;
    }

    public bool TryGetProjectileTarget(Durability target, out Vector3 point, out Durability hitTarget)
    {
        point = Vector3.zero;
        hitTarget = null;
        if (target == null || target.CurrentDurability <= 0 || _firePoint == null) return false;
        point = AimPosition(target);
        if (!HasLineOfSight(target, point)) return false;
        EnergyShield shield = FindShieldBetween(point, out Vector3 shieldPoint);
        if (shield != null)
        {
            point = shieldPoint;
            hitTarget = shield.Durability;
        }
        else hitTarget = target;
        return hitTarget != null;
    }

    private void UpdateBeam()
    {
        if (_attackBeam == null || _firePoint == null)
            return;

        if (Time.time >= _beamHideTime)
            _attackBeam.enabled = false;
    }

    private void RotateTurret(Vector3 targetPosition)
    {
        if (_turret == null) return;

        Vector3 direction = targetPosition - _turret.position;
        direction.y = 0f;

        if (direction.sqrMagnitude < 0.001f) return;

        Quaternion targetRotation = Quaternion.LookRotation(direction, Vector3.up);

        _turret.rotation = Quaternion.RotateTowards(_turret.rotation, targetRotation, _turretRotationSpeed * Time.deltaTime);
    }

    private bool IsAimedAtTarget(Vector3 targetPosition)
    {
        if (_firePoint == null) return false;

        Vector3 targetDirection = targetPosition - _firePoint.position;

        Vector3 weaponDirection = _aimDirection != null ? _aimDirection.forward : _firePoint.forward;

        targetDirection.y = 0f;
        weaponDirection.y = 0f;

        if (targetDirection.sqrMagnitude < 0.001f) return true;

        float angle = Vector3.Angle(weaponDirection, targetDirection);

        return angle <= _maxAimAngle;
    }

    private Durability SelectTarget()
    {
        if (_playerTarget != null &&
            _playerTarget.CurrentDurability > 0)
        {
            float playerDistance = DistanceToTarget(_playerTarget);

            if (playerDistance <= AttackRange)
                if (_meleeAttack || HasLineOfSight(_playerTarget, AimPosition(_playerTarget)))
                    return _playerTarget;
        }

        Durability nearestTower = null;
        float nearestDistance = AttackRange * AttackRange;
        foreach (TowerLevel tower in TowerLevel.BuiltTowers)
        {
            if (tower == null) continue;
            Durability durability = tower.GetComponent<Durability>();
            if (durability == null || durability.CurrentDurability <= 0) continue;
            float distance = DistanceToTarget(durability);
            distance *= distance;
            if (distance >= nearestDistance) continue;
            if (!_meleeAttack && !HasLineOfSight(durability, AimPosition(durability))) continue;
            nearestTower = durability;
            nearestDistance = distance;
        }
        if (nearestTower != null) return nearestTower;

        if (_baseTarget != null &&
            _baseTarget.CurrentDurability > 0)
        {
            float baseDistance = DistanceToTarget(_baseTarget);

            if (baseDistance <= AttackRange)
                if (_meleeAttack || HasLineOfSight(_baseTarget, AimPosition(_baseTarget)))
                    return _baseTarget;
        }

        return null;
    }

    private float DistanceToTarget(Durability target)
    {
        float distance = Vector3.Distance(transform.position, target.transform.position);
        if (!_meleeAttack) return distance;

        EnergyShield shield = target.GetComponent<EnergyShield>();
        Collider targetCollider = shield != null ? shield.GetComponentInChildren<BoxCollider>() :
            target == _playerTarget ? _playerCollider :
            target == _baseTarget ? _baseCollider : target.GetComponentInChildren<Collider>();
        if (targetCollider == null || !targetCollider.enabled || targetCollider.isTrigger) return distance;
        return Vector3.Distance(transform.position, targetCollider.ClosestPoint(transform.position));
    }

    private Vector3 AimPosition(Durability target)
    {
        float height = target.GetComponent<TowerLevel>() != null ? 1.2f : _targetHeightOffset;
        return target.transform.position + Vector3.up * height;
    }

    private EnergyShield FindShieldBetween(Vector3 targetPosition, out Vector3 hitPoint)
    {
        hitPoint = targetPosition;
        if (_firePoint == null) return null;
        Vector3 direction = targetPosition - _firePoint.position;
        float distance = direction.magnitude;
        if (distance < .001f) return null;

        int count = Physics.RaycastNonAlloc(_firePoint.position, direction / distance, _shieldHits,
            distance, Physics.AllLayers, QueryTriggerInteraction.Collide);
        EnergyShield closest = null;
        float closestDistance = distance;
        for (int i = 0; i < count; i++)
        {
            EnergyShield shield = _shieldHits[i].collider.GetComponentInParent<EnergyShield>();
            if (shield == null || !shield.IsActive || _shieldHits[i].distance >= closestDistance) continue;
            closest = shield;
            closestDistance = _shieldHits[i].distance;
            hitPoint = _shieldHits[i].point;
        }
        return closest;
    }

    private bool HasLineOfSight(Durability target, Vector3 targetPosition)
    {
        if (_firePoint == null) return false;
        Vector3 direction = targetPosition - _firePoint.position;
        float distance = direction.magnitude;
        if (distance < .001f) return true;

        int count = Physics.RaycastNonAlloc(_firePoint.position, direction / distance,
            _obstacleHits, distance, Physics.AllLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            Transform hit = _obstacleHits[i].collider.transform;
            if (hit.IsChildOf(transform) || hit.IsChildOf(target.transform)) continue;
            if (hit.GetComponentInParent<EnemyTarget>() != null) continue;
            EnergyShield shield = hit.GetComponentInParent<EnergyShield>();
            if (shield != null && shield.IsActive) continue;
            return false;
        }

        return true;
    }
}
