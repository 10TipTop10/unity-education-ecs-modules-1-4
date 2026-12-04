using UnityEngine;
using UnityEngine.AI;

[DefaultExecutionOrder(100)]
public sealed class BeetleAnimatorDriver : MonoBehaviour
{
    [SerializeField] private Animator _animator;
    [SerializeField] private NavMeshAgent _agent;
    [SerializeField] private EnemyAttack _attack;
    [SerializeField, Min(0f)] private float _strideLength;
    [SerializeField] private float _legCheckMinDelay = 7f;
    [SerializeField] private float _legCheckMaxDelay = 12f;

    private static readonly int Moving = Animator.StringToHash("Moving");
    private static readonly int WalkSpeed = Animator.StringToHash("WalkSpeed");
    private static readonly int InMeleeRange = Animator.StringToHash("InMeleeRange");
    private static readonly int LegCheck = Animator.StringToHash("LegCheck");
    private static readonly int Shutdown = Animator.StringToHash("Shutdown");

    private float _nextLegCheckTime;
    private bool _shuttingDown;

    private void OnEnable() => ScheduleLegCheck();

    private void Update()
    {
        if (_shuttingDown) return;

        bool moving = _agent.enabled && _agent.isOnNavMesh && !_agent.isStopped &&
                      _agent.velocity.sqrMagnitude > 0.04f;
        bool attacking = _attack.IsMeleeAttacking;

        _animator.SetBool(Moving, moving);
        _animator.SetBool(InMeleeRange, attacking);

        if (_strideLength > 0f)
            _animator.SetFloat(WalkSpeed, Mathf.Clamp(_agent.velocity.magnitude / _strideLength, 0.25f, 8f));

        if (moving || attacking)
        {
            ScheduleLegCheck();
        }
        else if (Time.time >= _nextLegCheckTime)
        {
            _animator.SetTrigger(LegCheck);

            ScheduleLegCheck();
        }
    }

    public void PlayShutdown()
    {
        if (_shuttingDown) return;

        _shuttingDown = true;
        _animator.SetBool(Moving, false);
        _animator.SetBool(InMeleeRange, false);
        _animator.ResetTrigger(LegCheck);
        _animator.SetTrigger(Shutdown);
    }

    private void ScheduleLegCheck()
    {
        _nextLegCheckTime = Time.time + Random.Range(_legCheckMinDelay, _legCheckMaxDelay);
    }
}
