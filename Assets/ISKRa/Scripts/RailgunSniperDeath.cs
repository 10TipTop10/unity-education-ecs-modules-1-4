using UnityEngine;
using UnityEngine.AI;

public sealed class RailgunSniperDeath : MonoBehaviour
{
    [SerializeField] private Durability _durability;
    [SerializeField] private EnemyAttack _attack;
    [SerializeField] private EnemyMovement _movement;
    [SerializeField] private NavMeshAgent _agent;
    [SerializeField] private Collider _collider;
    [SerializeField] private RailgunSniperAnimatorDriver _animation;

    private void OnEnable() => _durability.Depleted += OnDepleted;
    private void OnDisable() => _durability.Depleted -= OnDepleted;

    private void OnDepleted()
    {
        _attack.enabled = false;
        _movement.enabled = false;

        if (_agent.enabled)
        {
            if (_agent.isOnNavMesh) _agent.isStopped = true;
            _agent.enabled = false;
        }
        if (_collider != null) _collider.enabled = false;
        _animation.PlayShutdown();

        Destroy(gameObject, 1.1f);
    }
}

