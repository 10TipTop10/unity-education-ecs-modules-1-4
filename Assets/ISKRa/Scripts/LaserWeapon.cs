using System;
using UnityEngine;

public class LaserWeapon : Weapon
{
    public event Action Fired;
    [SerializeField] private int _damage = 10;
    [SerializeField] private float _fireInterval = 0.4f;
    [SerializeField] private LineRenderer _beamRenderer;
    [SerializeField] private float _beamDuration = 0.12f;

    private float _beamHideTime;
    private float _nextFireTime;
    private Durability _durability;

    private void Awake()
    {
        _durability = GetComponentInParent<Durability>();
    }

    public void Configure(int damage, float range, float fireInterval)
    {
        _damage = Mathf.Max(1, damage);
        _range = Mathf.Max(0.1f, range);
        _fireInterval = Mathf.Max(0.05f, fireInterval);
    }

    public void SetAimPoint(Transform firePoint)
    {
        _firePoint = firePoint;
        _aimOrigin = firePoint;
    }

    private void Update()
    {
        if (_durability != null && !_durability.IsOperational)
        {
            if (_beamRenderer != null) _beamRenderer.enabled = false;
            return;
        }

        if (_beamRenderer != null && _beamRenderer.enabled && Time.time >= _beamHideTime)
        {
            _beamRenderer.enabled = false;
        }
    }

    public override void Tick(EnemyTarget target)
    {
        if (!CanAttack(target))
            return;

        if (Time.time < _nextFireTime)
            return;

        Vector3 startBeamPos = _firePoint.position;
        Vector3 endBeamPos = target.AimPosition;

        target.Durability.TakeDamage(_damage, null, DamageKind.Energy);

        if(_beamRenderer != null)
        {
            _beamRenderer.SetPosition(0, startBeamPos);
            _beamRenderer.SetPosition(1, endBeamPos);
            _beamRenderer.enabled = true;
            _beamHideTime = Time.time + _beamDuration;
        }
        
        _nextFireTime = Time.time + _fireInterval;
        Fired?.Invoke();
    }

    public override void Stop()
    {
        if (_beamRenderer != null) _beamRenderer.enabled = false;
    }
}
