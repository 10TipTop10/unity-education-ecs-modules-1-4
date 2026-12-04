using UnityEngine;

public sealed class MachineGunBullet : MonoBehaviour
{
    [SerializeField] private float _speed = 35f;
    [SerializeField] private float _radius = 0.04f;
    [SerializeField] private float _maxLifetime = 2f;

    private readonly RaycastHit[] _hits = new RaycastHit[16];
    private Vector3 _direction;
    private Transform _owner;
    private int _damage;

    public void Initialize(Vector3 direction, int damage, Transform owner)
    {
        _direction = direction.normalized;
        _damage = damage;
        _owner = owner;
        transform.rotation = Quaternion.LookRotation(_direction, Vector3.up);

        Destroy(gameObject, _maxLifetime);
    }

    private void Update()
    {
        float distance = _speed * Time.deltaTime;
        int count = Physics.SphereCastNonAlloc(transform.position, _radius, _direction,
            _hits, distance, Physics.AllLayers, QueryTriggerInteraction.Ignore);

        int closest = -1;
        float closestDistance = float.PositiveInfinity;

        for (int i = 0; i < count; i++)
        {
            Transform hit = _hits[i].collider.transform;
            if (_owner != null && (hit == _owner || hit.IsChildOf(_owner))) continue;
            if (_hits[i].distance >= closestDistance) continue;
            closestDistance = _hits[i].distance;
            closest = i;
        }

        if (closest >= 0)
        {
            EnemyTarget enemy = _hits[closest].collider.GetComponentInParent<EnemyTarget>();
            if (enemy != null && enemy.Durability != null)
                enemy.Durability.TakeDamage(_damage, null, DamageKind.Bullet);

            Destroy(gameObject);

            return;
        }

        transform.position += _direction * distance;
    }
}
