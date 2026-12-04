using UnityEngine;
using UnityEngine.AI;

public class EnemyMovement : MonoBehaviour
{
    [SerializeField] private CombatMovementMode _combatMovementMode = CombatMovementMode.SlowDown;
    [SerializeField, Range(0f, 1f)] private float _combatSpeed = 0.5f;
    [SerializeField] private EnemyRoute _route;
    [SerializeField] private NavMeshAgent _agent;
    private float _normalSpeed;
    private bool _routeCompleted;
    private bool _hasVisibleTarget;
    private bool _isFiring;
    private int _currentPointIndex = 0;

    public bool RouteCompleted => _routeCompleted;

    private void Awake()
    {
        _normalSpeed = _agent.speed;
    }

    private void Start()
    {
        _agent.SetDestination(_route.GetPoint(_currentPointIndex).position);
    }

    private void Update()
    {
        if (_routeCompleted) return;
        if (_agent.pathPending) return;
        float arrivalDistance = _currentPointIndex < _route.Count - 1
            ? Mathf.Max(_agent.stoppingDistance + 0.05f, _agent.radius * 2f + 0.2f)
            : _agent.stoppingDistance + 0.05f;
        if (_agent.remainingDistance > arrivalDistance) return;

        _currentPointIndex++;
        if (_currentPointIndex < _route.Count)
        {
            _agent.SetDestination(_route.GetPoint(_currentPointIndex).position);
        }
        else
        {
            _routeCompleted = true;
        }
    }
    public void SetRoute(EnemyRoute route)
    {
        _route = route;
    }

    public void SetNormalSpeed(float speed)
    {
        _normalSpeed = speed;
        _agent.speed = speed;
    }

    public void SetCombatState(bool inCombat)
    {
        _hasVisibleTarget = inCombat;
        UpdateCombatMovement();
    }

    public void SetFiring(bool firing)
    {
        _isFiring = firing;
        UpdateCombatMovement();
    }

    private void UpdateCombatMovement()
    {
        if (!_agent.enabled || !_agent.isOnNavMesh) return;
        _agent.isStopped = _isFiring && _combatMovementMode == CombatMovementMode.Stop;
        bool slow = _combatMovementMode == CombatMovementMode.Stop
            ? _hasVisibleTarget
            : _combatMovementMode == CombatMovementMode.SlowDown && _isFiring;
        _agent.speed = slow ? _normalSpeed * _combatSpeed : _normalSpeed;
    }
}
