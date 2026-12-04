using UnityEngine;

public sealed class TowerAnimationDriver : MonoBehaviour
{
    [SerializeField] private EnemyTargeting _targeting;
    [SerializeField] private LaserWeapon _weapon;
    [SerializeField] private Animator _animator;
    [SerializeField] private Durability _durability;

    private static readonly int HasTarget = Animator.StringToHash("HasTarget");
    private static readonly int Fire = Animator.StringToHash("Fire");

    private void Awake()
    {
        if (_durability == null) _durability = GetComponent<Durability>();
    }

    private void OnEnable()
    {
        _weapon.Fired += OnFired;
    }

    private void OnDisable()
    {
        _weapon.Fired -= OnFired;
    }

    private void Update()
    {
        bool working = _durability == null || _durability.IsOperational;
        _animator.SetBool(HasTarget, working && _targeting.CurrentTarget != null);
    }

    private void OnFired()
    {
        if (_durability == null || _durability.IsOperational)
            _animator.SetTrigger(Fire);
    }
}
