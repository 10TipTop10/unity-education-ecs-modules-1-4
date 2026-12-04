using System.Collections.Generic;
using UnityEngine;

public class EnemyTargeting : MonoBehaviour
{
    [SerializeField] private Transform _rotatingPart;
    [SerializeField] private Transform _verticalRotatingPart;
    [SerializeField] private float _targetRange = 6f;
    [SerializeField] private float _rotatingSpeed = 360f;
    [SerializeField] private float _verticalRotatingSpeed = 180f;
    [SerializeField] private float _minElevation = -10f;
    [SerializeField] private float _maxElevation = 60f;
    [SerializeField] private bool _verticalForwardIsLocalY;
    [SerializeField] private float _returnDelay = 2f;
    [SerializeField] private Durability _durability;

    private Quaternion _startHorizontalRotation;
    private Quaternion _startVerticalRotation;
    private float _timeWithoutTarget;
    private readonly RaycastHit[] _sightHits = new RaycastHit[64];
    private EnemyTarget _lockedTarget;
    private EnemyTarget _ignoredTarget;
    private float _ignoreUntil;
    public bool TargetingEnabled { get; set; } = true;

    public EnemyTarget CurrentTarget { get; private set; }

    public void SetTargetRange(float range)
    {
        _targetRange = Mathf.Max(0.1f, range);
    }

    public void LockTarget(EnemyTarget target)
    {
        _lockedTarget = target;
    }

    public void ReleaseTarget(EnemyTarget target)
    {
        if (_lockedTarget == target) _lockedTarget = null;
    }

    public void IgnoreTarget(EnemyTarget target, float duration)
    {
        _ignoredTarget = target;
        _ignoreUntil = Time.time + Mathf.Max(0f, duration);
        ReleaseTarget(target);
    }

    public void SetAimParts(Transform rotatingPart, Transform verticalRotatingPart)
    {
        _rotatingPart = rotatingPart;
        _verticalRotatingPart = verticalRotatingPart;
        _startHorizontalRotation = _rotatingPart.localRotation;
        _startVerticalRotation = _verticalRotatingPart != null ? _verticalRotatingPart.localRotation : Quaternion.identity;
        CurrentTarget = null;
        _lockedTarget = null;
        _timeWithoutTarget = 0f;
    }

    private void Awake()
    {
        if (_durability == null) _durability = GetComponentInParent<Durability>();
        _startHorizontalRotation = _rotatingPart.localRotation;

        if (_verticalRotatingPart != null)
        {
            _startVerticalRotation = _verticalRotatingPart.localRotation;
        }
    }

    private void Update()
    {
        if (!TargetingEnabled || (_durability != null && !_durability.IsOperational))
        {
            CurrentTarget = null;
            _lockedTarget = null;
            return;
        }

        CurrentTarget = FindNearestTarget();

        if (CurrentTarget != null)
        {
            _timeWithoutTarget = 0f;

            Vector3 targetPosition = CurrentTarget.AimPosition;

            RotateHorizontal(targetPosition);
            RotateVertical(targetPosition);

            return;
        }

        _timeWithoutTarget += Time.deltaTime;

        if(_timeWithoutTarget >= _returnDelay)
        {
            ReturnToStartRotation();
        }

    }

    private void RotateVertical(Vector3 targetPosition)
    {
        if (_verticalRotatingPart == null) return;

        Vector3 worldDirection = targetPosition - _verticalRotatingPart.position;
        Vector3 localDirection = _verticalRotatingPart.parent.InverseTransformDirection(worldDirection);

        if (localDirection.sqrMagnitude < 0.001f) return;

        float elevation = _verticalForwardIsLocalY
            ? Mathf.Atan2(localDirection.z, localDirection.y) * Mathf.Rad2Deg
            : Mathf.Atan2(localDirection.y, localDirection.z) * Mathf.Rad2Deg;

        elevation = Mathf.Clamp(elevation, _minElevation, _maxElevation);

        Quaternion targetRotation = Quaternion.Euler(
            _verticalForwardIsLocalY ? elevation : -elevation, 0f, 0f);

        _verticalRotatingPart.localRotation = Quaternion.RotateTowards(_verticalRotatingPart.localRotation, targetRotation, _verticalRotatingSpeed * Time.deltaTime);
    }

    private void RotateHorizontal(Vector3 targetPosition)
    {
        Vector3 direction = targetPosition - _rotatingPart.position;
        direction.y = 0;

        if (direction.sqrMagnitude < 0.001f) return;

        Quaternion targetRotation = Quaternion.LookRotation(direction, Vector3.up);

        _rotatingPart.rotation = Quaternion.RotateTowards(_rotatingPart.rotation, targetRotation, _rotatingSpeed * Time.deltaTime);
    }

    private void ReturnToStartRotation()
    {
        Quaternion horizontalRotation = Quaternion.RotateTowards(_rotatingPart.localRotation, _startHorizontalRotation, _rotatingSpeed * Time.deltaTime);
        _rotatingPart.localRotation = horizontalRotation;

        if (_verticalRotatingPart == null) return;

        Quaternion verticalRotation = Quaternion.RotateTowards(_verticalRotatingPart.localRotation, _startVerticalRotation, _verticalRotatingSpeed * Time.deltaTime);
        _verticalRotatingPart.localRotation = verticalRotation;
    }

    private EnemyTarget FindNearestTarget()
    {
        if (_lockedTarget != null)
        {
            if (_lockedTarget.Durability != null && _lockedTarget.Durability.CurrentDurability > 0 &&
                (_lockedTarget.AimPosition - transform.position).sqrMagnitude < _targetRange * _targetRange &&
                HasLineOfSight(_lockedTarget))
                return _lockedTarget;
            _lockedTarget = null;
        }

        EnemyTarget nearest = null;

        float nearestDistanceSquared = _targetRange * _targetRange;

        IReadOnlyList<EnemyTarget> targets = EnemyTarget.Active;
        for (int i = 0; i < targets.Count; i++)
        {
            EnemyTarget target = targets[i];

            if (target == null) continue;
            if (target == _ignoredTarget && Time.time < _ignoreUntil) continue;

            if (target.Durability == null || target.Durability.CurrentDurability <= 0) continue;

            float distanceSquared = (target.AimPosition - transform.position).sqrMagnitude;

            if (distanceSquared >= nearestDistanceSquared) continue;
            if (!HasLineOfSight(target)) continue;

            nearestDistanceSquared = distanceSquared;
            nearest = target;
        }

        return nearest;
    }

    private bool HasLineOfSight(EnemyTarget target)
    {
        Transform sightOrigin = _verticalRotatingPart != null ? _verticalRotatingPart : _rotatingPart;
        Vector3 direction = target.AimPosition - sightOrigin.position;
        float distance = direction.magnitude;
        if (distance < .001f) return true;

        int count = Physics.RaycastNonAlloc(sightOrigin.position, direction / distance,
            _sightHits, distance, Physics.AllLayers, QueryTriggerInteraction.Ignore);
        if (count == _sightHits.Length) return false;

        for (int i = 0; i < count; i++)
        {
            Transform hit = _sightHits[i].collider.transform;
            if (hit.IsChildOf(transform.root) || hit.IsChildOf(target.transform)) continue;
            if (hit.GetComponentInParent<EnemyTarget>() != null) continue;
            if (hit.GetComponentInParent<EnergyShield>() != null) continue;
            return false;
        }

        return true;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, _targetRange);
    }
}
