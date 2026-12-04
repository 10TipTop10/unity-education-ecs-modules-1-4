using UnityEngine;

public class Missile : MonoBehaviour
{
    [SerializeField] private float _speed = 8f;
    [SerializeField] private float _hitDistance = 0.2f;
    [SerializeField] private float _maxLifetime = 5f;
    [SerializeField, Min(0f)] private float _blastRadius;
    [SerializeField] private MissileImpactMarker _impactMarkerPrefab;
    [SerializeField, Min(.1f)] private float _artilleryFlightTime = 1.8f;
    [SerializeField, Min(0f)] private float _arcHeight = 3f;

    private EnemyTarget _target;
    private int _damage;
    private bool _artillery;
    private Vector3 _impactPoint;
    private Vector3 _launchPoint;
    private float _launchTime;
    private MissileImpactMarker _impactMarker;
    private readonly RaycastHit[] _travelHits = new RaycastHit[32];
    private Transform _owner;

    public void Initialize(EnemyTarget target, int damage, Transform owner = null)
    {
        _target = target;
        _damage = damage;
        _owner = owner;
        Destroy(gameObject, _maxLifetime);
    }

    public float ArtilleryFlightTime => _artilleryFlightTime;
    public float BlastRadius => _blastRadius;

    public void SetBlastRadius(float radius) => _blastRadius = Mathf.Max(0f, radius);

    public void InitializeArtillery(Vector3 impactPoint, int damage)
    {
        _artillery = true;
        _impactPoint = impactPoint;
        _launchPoint = transform.position;
        _launchTime = Time.time;
        _damage = damage;
        if (_impactMarkerPrefab != null)
        {
            _impactMarker = Instantiate(_impactMarkerPrefab);
            _impactMarker.Show(impactPoint, _blastRadius);
        }

        Destroy(gameObject, Mathf.Max(_maxLifetime, _artilleryFlightTime + 1f));
    }

    private void Update()
    {
        if (_artillery)
        {
            UpdateArtillery();
            return;
        }

        if (_target == null)
        {
            Destroy(gameObject);
            return;
        }

        Vector3 targetPosition = _target.AimPosition;
        Vector3 direction = targetPosition - transform.position;

        if (direction.sqrMagnitude <= _hitDistance * _hitDistance)
        {
            HitTarget();
            return;
        }

        Vector3 next = Vector3.MoveTowards(transform.position, targetPosition, _speed * Time.deltaTime);
        if (TryHitObstacle(next)) return;
        transform.position = next;

        if (direction.sqrMagnitude > 0.001f)
        {
            transform.rotation = Quaternion.LookRotation(direction, Vector3.up);
        }
    }

    private void UpdateArtillery()
    {
        float progress = Mathf.Clamp01((Time.time - _launchTime) / _artilleryFlightTime);
        Vector3 next = Vector3.Lerp(_launchPoint, _impactPoint, progress);
        next.y += Mathf.Sin(progress * Mathf.PI) * _arcHeight;
        Vector3 direction = next - transform.position;
        if (direction.sqrMagnitude > .0001f)
            transform.rotation = Quaternion.LookRotation(direction, Vector3.up);
        if (TryHitObstacle(next)) return;
        transform.position = next;
        if (progress >= 1f) HitArtillery();
    }

    private void HitArtillery()
    {
        MissileBlast.Detonate(_impactPoint, _blastRadius, _damage, false);

        Destroy(gameObject);
    }

    private void OnDestroy()
    {
        if (_impactMarker != null) Destroy(_impactMarker.gameObject);
    }

    private void HitTarget()
    {
        MissileBlast.Detonate(transform.position, _blastRadius, _damage, false,
            _target != null ? _target.Durability : null);

        Destroy(gameObject);
    }

    private bool TryHitObstacle(Vector3 next)
    {
        Vector3 travel = next - transform.position;
        float distance = travel.magnitude;
        if (distance < .001f) return false;
        int count = Physics.RaycastNonAlloc(transform.position, travel / distance,
            _travelHits, distance, Physics.AllLayers, QueryTriggerInteraction.Ignore);
        float nearest = float.PositiveInfinity;
        int selected = -1;

        for (int i = 0; i < count; i++)
        {
            Transform hit = _travelHits[i].collider.transform;
            if (_owner != null && hit.IsChildOf(_owner)) continue;
            if (hit.GetComponentInParent<EnergyShield>() != null) continue;
            if (_travelHits[i].distance >= nearest) continue;
            nearest = _travelHits[i].distance;
            selected = i;
        }
        if (selected < 0) return false;
        RaycastHit impact = _travelHits[selected];
        EnemyTarget enemy = impact.collider.GetComponentInParent<EnemyTarget>();
        MissileBlast.Detonate(impact.point - travel.normalized * .03f, _blastRadius, _damage, false,
            enemy != null ? enemy.Durability : null);

        Destroy(gameObject);

        return true;
    }
}
