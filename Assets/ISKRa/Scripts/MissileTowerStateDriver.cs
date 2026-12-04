using UnityEngine;

public sealed class MissileTowerStateDriver : MonoBehaviour
{
    [SerializeField] private EnemyTargeting _targeting;
    [SerializeField] private MissileTowerWeapon _weapon;
    [SerializeField] private Animator _animator;
    [SerializeField] private Durability _durability;

    private static readonly int HasTarget = Animator.StringToHash("HasTarget");
    private static readonly int Disabled = Animator.StringToHash("Disabled");
    private static readonly int Fire = Animator.StringToHash("Fire");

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

    private void OnFired(int cell)
    {
        if (_durability != null && !_durability.IsOperational) return;
        _animator.SetTrigger(Fire);
    }
}
