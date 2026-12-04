using System;
using UnityEngine;

public sealed class MachineGunWeapon : Weapon
{
    [SerializeField] private GameObject _bulletPrefab;
    [SerializeField] private int _damage = 4;
    [SerializeField] private float _fireInterval = 0.24f;

    private Transform _secondFirePoint;
    private int _nextBarrel;
    private float _nextFireTime;

    public event Action<int> Fired;

    public void Configure(int damage, float range, float fireInterval)
    {
        _damage = Mathf.Max(1, damage);
        _range = Mathf.Max(0.1f, range);
        _fireInterval = Mathf.Max(0.05f, fireInterval);
    }

    public void SetRig(Transform firstFirePoint, Transform secondFirePoint, Transform aimOrigin)
    {
        _firePoint = firstFirePoint;
        _secondFirePoint = secondFirePoint;
        _aimOrigin = aimOrigin;
        _nextBarrel = 0;
    }

    public override void Tick(EnemyTarget target)
    {
        if (_bulletPrefab == null || _firePoint == null || !CanAttack(target)) return;
        if (Time.time < _nextFireTime) return;

        int barrel = _secondFirePoint == null ? 0 : _nextBarrel;
        Transform muzzle = barrel == 0 ? _firePoint : _secondFirePoint;
        Vector3 direction = target.AimPosition - muzzle.position;
        if (direction.sqrMagnitude < 0.001f) return;

        GameObject bulletObject = Instantiate(_bulletPrefab, muzzle.position,
            Quaternion.LookRotation(direction, Vector3.up));
        MachineGunBullet bullet = bulletObject.GetComponent<MachineGunBullet>();
        bullet.Initialize(direction, _damage, transform.root);

        if (_secondFirePoint != null) _nextBarrel = 1 - _nextBarrel;
        _nextFireTime = Time.time + _fireInterval;
        Fired?.Invoke(barrel);
    }
}
