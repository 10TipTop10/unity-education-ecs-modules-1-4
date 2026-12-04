using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed class RailgunSniperPiercing : MonoBehaviour
{
    [SerializeField] private EnemyAttack _attack;
    [SerializeField] private Transform _firePoint;
    [SerializeField] private LineRenderer _shotLine;
    [SerializeField, Min(0f)] private float _piercingDistance = 12f;
    [SerializeField, Min(0)] private int _secondaryDamage = 8;

    private readonly HashSet<Durability> _hitTargets = new();
    private Coroutine _lineRoutine;

    private void OnEnable() => _attack.Fired += OnFired;
    private void OnDisable()
    {
        _attack.Fired -= OnFired;
        if (_shotLine != null) _shotLine.enabled = false;
    }

    private void OnFired()
    {
        Vector3 origin = _firePoint.position;
        Vector3 direction = _firePoint.forward;
        RaycastHit[] hits = Physics.RaycastAll(origin, direction, _piercingDistance, Physics.AllLayers, QueryTriggerInteraction.Ignore);
        System.Array.Sort(hits, (left, right) => left.distance.CompareTo(right.distance));

        _hitTargets.Clear();
        if (_attack.LastShotTarget != null) _hitTargets.Add(_attack.LastShotTarget);
        Vector3 end = origin + direction * _piercingDistance;

        foreach (RaycastHit hit in hits)
        {
            if (hit.collider.transform.IsChildOf(transform)) continue;
            if (hit.collider.GetComponentInParent<EnemyTarget>() != null) continue;

            EnergyShield shield = hit.collider.GetComponentInParent<EnergyShield>();
            if (shield != null && shield.IsActive)
            {
                end = hit.point;
                break;
            }

            Durability durability = hit.collider.GetComponentInParent<Durability>();
            if (durability == null)
            {
                end = hit.point;
                break;
            }
            if (_hitTargets.Add(durability))
                durability.TakeDamage(_secondaryDamage, origin, DamageKind.Piercing);
        }

        _shotLine.SetPosition(0, origin);
        _shotLine.SetPosition(1, end);
        _shotLine.enabled = true;
        if (_lineRoutine != null) StopCoroutine(_lineRoutine);
        _lineRoutine = StartCoroutine(HideLine());
    }

    private IEnumerator HideLine()
    {
        yield return new WaitForSeconds(.12f);
        _shotLine.enabled = false;
        _lineRoutine = null;
    }
}
