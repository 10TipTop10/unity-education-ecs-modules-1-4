using UnityEngine;

public sealed class LaserTowerStateDriver : MonoBehaviour
{
    [SerializeField] private EnemyTargeting _targeting;
    [SerializeField] private Animator _animator;
    [SerializeField] private Durability _durability;

    private static readonly int HasTarget = Animator.StringToHash("HasTarget");
    private static readonly int Disabled = Animator.StringToHash("Disabled");
    private bool _disabled;

    private void Update()
    {
        if (_durability != null)
            _disabled = !_durability.IsOperational;

        _animator.SetBool(Disabled, _disabled);
        _animator.SetBool(HasTarget, !_disabled && _targeting.CurrentTarget != null);
    }

    public void SetDisabled(bool value)
    {
        _disabled = value;
    }
}
