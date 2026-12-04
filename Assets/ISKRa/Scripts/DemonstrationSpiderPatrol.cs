using UnityEngine;
using UnityEngine.AI;

public sealed class DemonstrationSpiderPatrol : MonoBehaviour
{
    [SerializeField] private NavMeshAgent _agent;
    [SerializeField] private Vector3 _firstOffset = new Vector3(-2f, 0f, 0f);
    [SerializeField] private Vector3 _secondOffset = new Vector3(2f, 0f, 0f);
    [SerializeField, Min(0f)] private float _pauseDuration = .4f;

    private Vector3 _firstPoint;
    private Vector3 _secondPoint;
    private int _nextPoint;
    private float _resumeAt;

    private void Start()
    {
        if (_agent == null) _agent = GetComponent<NavMeshAgent>();
        if (!_agent.isOnNavMesh)
        {
            if (NavMesh.SamplePosition(transform.position, out NavMeshHit start, 2f, NavMesh.AllAreas))
                _agent.Warp(start.position);
            if (!_agent.isOnNavMesh)
            {
                enabled = false;
                return;
            }
        }

        Vector3 center = transform.position;
        Quaternion orientation = transform.rotation;
        _firstPoint = FindPoint(center + orientation * _firstOffset);
        _secondPoint = FindPoint(center + orientation * _secondOffset);
        _agent.SetDestination(_firstPoint);
    }

    private void Update()
    {
        if (!_agent.isOnNavMesh || _agent.pathPending) return;
        if (_agent.remainingDistance > _agent.stoppingDistance + .15f) return;

        if (_resumeAt == 0f)
        {
            _resumeAt = Time.time + _pauseDuration;
            return;
        }

        if (Time.time < _resumeAt) return;
        _nextPoint = 1 - _nextPoint;
        _agent.SetDestination(_nextPoint == 0 ? _firstPoint : _secondPoint);
        _resumeAt = 0f;
    }

    private static Vector3 FindPoint(Vector3 position)
    {
        return NavMesh.SamplePosition(position, out NavMeshHit hit, 2f, NavMesh.AllAreas)
            ? hit.position : position;
    }

    private void OnDrawGizmosSelected()
    {
        Vector3 first = transform.position + transform.rotation * _firstOffset;
        Vector3 second = transform.position + transform.rotation * _secondOffset;

        Gizmos.color = Color.cyan;
        Gizmos.DrawLine(first, second);
        Gizmos.DrawWireSphere(first, .2f);
        Gizmos.DrawWireSphere(second, .2f);
    }
}
