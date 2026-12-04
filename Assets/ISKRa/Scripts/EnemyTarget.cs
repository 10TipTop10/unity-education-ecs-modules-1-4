using System.Collections.Generic;
using UnityEngine;

public class EnemyTarget : MonoBehaviour
{
    private static readonly List<EnemyTarget> ActiveTargets = new();

    [SerializeField] private Transform _aimPoint;
    [SerializeField] private Durability _durability;

    public static IReadOnlyList<EnemyTarget> Active => ActiveTargets;
    public Durability Durability => _durability;

    public Vector3 AimPosition =>   _aimPoint != null   ? _aimPoint.position : transform.position;

    private void OnEnable()
    {
        if (!ActiveTargets.Contains(this)) ActiveTargets.Add(this);
    }

    private void OnDisable()
    {
        ActiveTargets.Remove(this);
    }
}
