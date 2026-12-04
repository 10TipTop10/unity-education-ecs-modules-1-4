using UnityEngine;

public sealed class RailgunStateDriver : MonoBehaviour
{
    [SerializeField] private EnemyTargeting _targeting;
    [SerializeField] private RailgunWeapon _weapon;
    [SerializeField] private Animator _animator;
    [SerializeField] private Durability _durability;

    private static readonly int HasTarget = Animator.StringToHash("HasTarget");
    private static readonly int Disabled = Animator.StringToHash("Disabled");
    private static readonly int Phase = Animator.StringToHash("Phase");

    private void Update()
    {
        bool disabled = _durability != null && !_durability.IsOperational;
        _animator.SetBool(Disabled, disabled);
        _animator.SetBool(HasTarget, !disabled && _targeting.CurrentTarget != null);
        _animator.SetInteger(Phase, (int)_weapon.Phase);
    }
}
