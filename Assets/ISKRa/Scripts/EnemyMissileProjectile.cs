using System;
using UnityEngine;

public sealed class EnemyMissileProjectile : MonoBehaviour
{
    [SerializeField, Min(.1f)] private float _blastRadius = 1.2f;
    private Vector3 _start;
    private Vector3 _impact;
    private Vector3 _launchAxis;
    private Quaternion _launchRotation;
    private Transform _owner;
    private int _damage;
    private float _launchTime;
    private float _flightTime;
    private float _arcHeight;
    private bool _initialized;

    public void Initialize(Vector3 impact, int damage, Transform owner,
        Vector3 launchAxis, float flightTime, float arcHeight)
    {
        _start = transform.position;
        _impact = impact;
        _damage = damage;
        _owner = owner;
        _launchAxis = launchAxis.normalized;
        _launchRotation = transform.rotation;
        _launchTime = Time.time;
        _flightTime = flightTime;
        Vector3 horizontal = impact - _start;
        horizontal.y = 0f;
        _arcHeight = Mathf.Min(arcHeight, horizontal.magnitude * .2f);
        _initialized = true;

        Destroy(gameObject, flightTime + 1f);
    }

    private void Update()
    {
        if (!_initialized) return;

        float progress = Mathf.Clamp01((Time.time - _launchTime) / _flightTime);
        Vector3 next = Vector3.Lerp(_start, _impact, progress);
        next.y += Mathf.Sin(progress * Mathf.PI) * _arcHeight;
        Vector3 travel = next - transform.position;

        if (travel.sqrMagnitude > .0001f)
        {
            if (TryHit(travel)) return;
            transform.rotation = Quaternion.FromToRotation(_launchAxis, travel.normalized) * _launchRotation;
        }
        transform.position = next;
        if (progress < 1f) return;
        MissileBlast.Detonate(_impact, _blastRadius, _damage, true);

        Destroy(gameObject);
    }

    private bool TryHit(Vector3 travel)
    {
        RaycastHit[] hits = Physics.RaycastAll(transform.position, travel.normalized,
            travel.magnitude, Physics.AllLayers, QueryTriggerInteraction.Collide);
        Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        foreach (RaycastHit hit in hits)
        {
            Transform struck = hit.collider.transform;

            if (struck.IsChildOf(_owner)) continue;
            if (struck.GetComponentInParent<EnemyTarget>() != null) continue;

            EnergyShield shield = struck.GetComponentInParent<EnergyShield>();

            if (shield != null)
            {
                if (!shield.IsActive) continue;

                MissileBlast.Detonate(hit.point - travel.normalized * .03f,
                    _blastRadius, _damage, true, shield.Durability);

                Destroy(gameObject);

                return true;
            }
            Durability durability = struck.GetComponentInParent<Durability>();
            if (durability != null)
            {
                MissileBlast.Detonate(hit.point - travel.normalized * .03f,
                    _blastRadius, _damage, true, durability);

                Destroy(gameObject);

                return true;
            }
            if (hit.collider.isTrigger) continue;
            MissileBlast.Detonate(hit.point - travel.normalized * .03f,
                _blastRadius, _damage, true);

            Destroy(gameObject);

            return true;
        }
        return false;
    }

}
