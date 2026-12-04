using UnityEngine;

public class WeaponController : MonoBehaviour
{
    [SerializeField] private EnemyTargeting _targeting;
    [SerializeField] private Weapon[] _weapons;
    [SerializeField] private Durability _durability;
    public bool WeaponsEnabled { get; set; } = true;

    private void Awake()
    {
        if (_durability == null) _durability = GetComponentInParent<Durability>();
    }

    private void Update()
    {
        if (!WeaponsEnabled || (_durability != null && !_durability.IsOperational))
        {
            foreach (Weapon weapon in _weapons)
            {
                if (weapon != null) weapon.Stop();
            }
            return;
        }
        EnemyTarget target = _targeting.CurrentTarget;

        foreach (Weapon weapon in _weapons)
        {
            if (weapon != null)
                weapon.Tick(target);
        }
    }
}
