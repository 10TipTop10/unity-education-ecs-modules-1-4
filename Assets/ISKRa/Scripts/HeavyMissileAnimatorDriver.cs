using System.Collections;
using UnityEngine;
using UnityEngine.AI;

[DefaultExecutionOrder(120)]
public sealed class HeavyMissileAnimatorDriver : MonoBehaviour
{
    [SerializeField] private Animator _animator;
    [SerializeField] private EnemyAttack _attack;
    [SerializeField] private EnemyMovement _movement;
    [SerializeField] private Durability _durability;
    [SerializeField] private NavMeshAgent _agent;
    [SerializeField] private Collider _collider;
    [SerializeField] private HeavyMissileWalk _walk;
    [SerializeField] private Transform _turret;
    [SerializeField, Min(0f)] private float _firstShotDelay = .3f;
    [SerializeField, Min(.05f)] private float _shotSpacing = .367f;
    [SerializeField, Min(.1f)] private float _flightTime = 1.5f;
    [SerializeField, Min(0f)] private float _arcHeight = .7f;
    [SerializeField, Min(.1f)] private float _reloadDuration = 9.2f;

    private static readonly int Fire = Animator.StringToHash("Fire");
    private readonly Transform[] _muzzles = new Transform[8];
    private readonly Transform[] _loadedMissiles = new Transform[8];
    private readonly Vector3[] _loadedScales = new Vector3[8];
    private bool _shutdown;
    private bool _tracking;
    private Quaternion _aimRotation;
    private Quaternion _neutralTurretRotation;

    private void Awake()
    {
        _neutralTurretRotation = _turret.localRotation;

        foreach (Transform part in GetComponentsInChildren<Transform>(true))
        {
            for (int i = 0; i < _muzzles.Length; i++)
            {
                if (part.name == $"Muzzle_{i + 1:00}") _muzzles[i] = part;
                if (part.name == $"Missile_Loaded_{i + 1:00}") _loadedMissiles[i] = part;
            }
        }

        for (int i = 0; i < _loadedMissiles.Length; i++)
            if (_loadedMissiles[i] != null) _loadedScales[i] = _loadedMissiles[i].lossyScale;
    }

    private void OnEnable()
    {
        _attack.Fired += OnFired;
        _durability.Depleted += OnDepleted;
    }

    private void OnDisable()
    {
        _attack.Fired -= OnFired;
        _durability.Depleted -= OnDepleted;
    }

    private void OnFired()
    {
        if (_shutdown) return;
        _animator.SetTrigger(Fire);
        StartCoroutine(FireSalvo(_attack.LastShotOriginalTarget, _attack.LastShotDamage));
    }

    private IEnumerator FireSalvo(Durability target, int totalDamage)
    {
        _movement.SetFiring(true);
        float start = Time.time;
        yield return new WaitForSeconds(_firstShotDelay);

        for (int i = 0; i < _muzzles.Length && !_shutdown; i++)
        {
            Transform muzzle = _muzzles[i];
            Transform loaded = _loadedMissiles[i];
            if (muzzle != null && loaded != null &&
                _attack.TryGetProjectileTarget(target, out Vector3 point, out _))
            {
                GameObject rocket = Instantiate(loaded.gameObject);
                rocket.transform.SetPositionAndRotation(muzzle.position, loaded.rotation);
                rocket.transform.localScale = _loadedScales[i];
                EnemyMissileProjectile projectile = rocket.AddComponent<EnemyMissileProjectile>();
                int damage = totalDamage / _muzzles.Length + (i < totalDamage % _muzzles.Length ? 1 : 0);
                Vector3 noseDirection = muzzle.position - loaded.position;
                if (noseDirection.sqrMagnitude < .0001f) noseDirection = loaded.up;
                projectile.Initialize(point, damage, transform, noseDirection,
                    _flightTime, _arcHeight);
            }
            if (i < _muzzles.Length - 1) yield return new WaitForSeconds(_shotSpacing);
        }
        _movement.SetFiring(false);

        while (!_shutdown && Time.time - start < _reloadDuration) yield return null;
        if (_shutdown) yield break;
    }

    private void LateUpdate()
    {
        if (_shutdown) return;
        if (!_attack.HasAimTarget)
        {
            _tracking = false;
            return;
        }
        if (!_tracking)
        {
            _aimRotation = _turret.rotation;
            _tracking = true;
        }
        Vector3 direction = _attack.AimTargetPosition - _turret.position;
        direction.y = 0f;
        if (direction.sqrMagnitude < .001f) return;
        Vector3 forward = transform.forward;
        forward.y = 0f;
        if (forward.sqrMagnitude < .001f) return;
        float yaw = Vector3.SignedAngle(forward, direction, Vector3.up);
        Quaternion neutralWorldRotation = _turret.parent.rotation * _neutralTurretRotation;
        Quaternion targetRotation = Quaternion.AngleAxis(yaw, Vector3.up) * neutralWorldRotation;
        _aimRotation = Quaternion.RotateTowards(_aimRotation,
            targetRotation, 180f * Time.deltaTime);
        _turret.rotation = _aimRotation;
    }

    private void OnDepleted()
    {
        if (_shutdown) return;
        _shutdown = true;

        StopAllCoroutines();

        _movement.SetFiring(false);
        _attack.enabled = false;
        _movement.enabled = false;
        if (_agent.enabled)
        {
            if (_agent.isOnNavMesh) _agent.isStopped = true;
            _agent.enabled = false;
        }
        if (_collider != null) _collider.enabled = false;
        _animator.enabled = false;
        _walk.PlayShutdown();

        Destroy(gameObject, 1.4f);
    }
}
