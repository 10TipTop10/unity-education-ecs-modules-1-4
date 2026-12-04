using UnityEngine;
using UnityEngine.AI;

[DefaultExecutionOrder(100)]
public sealed class LaserScoutAnimatorDriver : MonoBehaviour
{
    [SerializeField] private Animator _animator;
    [SerializeField] private NavMeshAgent _agent;
    [SerializeField] private EnemyAttack _attack;
    [SerializeField] private Transform _steeringLeft;
    [SerializeField] private Transform _steeringRight;
    [SerializeField] private Transform _bodyRoll;
    [SerializeField] private Transform _bodyBrakePitch;

    private static readonly int Moving = Animator.StringToHash("Moving");
    private static readonly int DriveSpeed = Animator.StringToHash("DriveSpeed");
    private static readonly int Fire = Animator.StringToHash("Fire");
    private static readonly int Shutdown = Animator.StringToHash("Shutdown");

    private float _previousYaw;
    private float _previousSpeed;
    private float _steerAngle;
    private float _leanAngle;
    private float _brakeAngle;
    private bool _shuttingDown;
    private Quaternion _steeringLeftRestRotation;
    private Quaternion _steeringRightRestRotation;

    private void OnEnable()
    {
        _steeringLeftRestRotation = _steeringLeft.localRotation;
        _steeringRightRestRotation = _steeringRight.localRotation;
        _previousYaw = transform.eulerAngles.y;
        _attack.Fired += OnFired;
    }

    private void OnDisable() => _attack.Fired -= OnFired;

    private void Update()
    {
        if (_shuttingDown) return;

        float speed = _agent.enabled && _agent.isOnNavMesh ? _agent.velocity.magnitude : 0f;
        _animator.SetBool(Moving, speed > 0.1f);
        _animator.SetFloat(DriveSpeed, Mathf.Clamp(speed / 2.74f, 0.1f, 3f));
    }

    private void LateUpdate()
    {
        if (_shuttingDown) return;

        float speed = _agent.enabled && _agent.isOnNavMesh ? _agent.velocity.magnitude : 0f;
        float yaw = transform.eulerAngles.y;
        float yawRate = Time.deltaTime > 0f ? Mathf.DeltaAngle(_previousYaw, yaw) / Time.deltaTime : 0f;
        float targetSteer = speed > 0.1f ? Mathf.Clamp(yawRate * 0.18f, -20f, 20f) : 0f;
        _steerAngle = Mathf.MoveTowards(_steerAngle, targetSteer, 120f * Time.deltaTime);
        _leanAngle = Mathf.MoveTowards(_leanAngle, -_steerAngle * 0.125f, 16f * Time.deltaTime);

        float deceleration = Time.deltaTime > 0f ? (_previousSpeed - speed) / Time.deltaTime : 0f;
        _brakeAngle = Mathf.MoveTowards(_brakeAngle, Mathf.Clamp(deceleration * 0.35f, 0f, 2f), 12f * Time.deltaTime);

        _steeringLeft.localRotation = Quaternion.AngleAxis(_steerAngle, _steeringLeft.parent.InverseTransformDirection(transform.up)) * _steeringLeftRestRotation;
        _steeringRight.localRotation = Quaternion.AngleAxis(_steerAngle, _steeringRight.parent.InverseTransformDirection(transform.up)) * _steeringRightRestRotation;
        _bodyRoll.localRotation = Quaternion.Euler(0f, 0f, _leanAngle);
        _bodyBrakePitch.localRotation = Quaternion.Euler(_brakeAngle, 0f, 0f);

        _previousYaw = yaw;
        _previousSpeed = speed;
    }

    public void PlayShutdown()
    {
        if (_shuttingDown) return;
        _shuttingDown = true;
        _animator.SetBool(Moving, false);
        _steeringLeft.localRotation = _steeringLeftRestRotation;
        _steeringRight.localRotation = _steeringRightRestRotation;
        _bodyRoll.localRotation = Quaternion.identity;
        _bodyBrakePitch.localRotation = Quaternion.identity;
        _animator.SetTrigger(Shutdown);
    }

    private void OnFired()
    {
        if (!_shuttingDown) _animator.SetTrigger(Fire);
    }
}
