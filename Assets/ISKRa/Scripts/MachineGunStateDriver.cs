using UnityEngine;

public sealed class MachineGunStateDriver : MonoBehaviour
{
    [SerializeField] private EnemyTargeting _targeting;
    [SerializeField] private MachineGunWeapon _weapon;
    [SerializeField] private Animator _animator;
    [SerializeField] private Durability _durability;

    private static readonly int HasTarget = Animator.StringToHash("HasTarget");
    private static readonly int Disabled = Animator.StringToHash("Disabled");
    private static readonly int FireLower = Animator.StringToHash("FireLower");
    private static readonly int FireUpper = Animator.StringToHash("FireUpper");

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
        bool disabled = _durability != null && !_durability.IsOperational;
        _animator.SetBool(Disabled, disabled);
        _animator.SetBool(HasTarget, !disabled && _targeting.CurrentTarget != null);
    }

    private void OnFired(int barrel)
    {
        if (_durability != null && !_durability.IsOperational) return;
        _animator.SetTrigger(barrel == 0 ? FireLower : FireUpper);
    }
}
