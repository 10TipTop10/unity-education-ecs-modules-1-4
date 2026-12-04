using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public sealed class MissileTowerWeapon : Weapon
{
    [Serializable]
    public struct Cell
    {
        public Transform FirePoint;
        public Transform Missile;
        public Transform Shutter;
    }

    [SerializeField] private Missile _missilePrefab;
    [SerializeField] private Cell[] _cells;
    [SerializeField] private Durability _durability;
    [SerializeField, Min(.05f)] private float _shotInterval = .3f;
    [SerializeField, Min(.1f)] private float _reloadDuration = 4f;
    [SerializeField, Min(.05f)] private float _feedDuration = .35f;
    [SerializeField, Min(0f)] private float _feedOffset = .2f;
    [SerializeField] private float _shutterOpenAngle = 65f;

    private int _damage = 25;
    private int _level = 1;
    private float _nextShotTime;
    private float _reloadStartTime;
    private int _nextCell;
    private bool _reloading;
    private Vector3[] _readyPositions;
    private Vector3[] _feedOffsets;
    private Quaternion[] _closedRotations;
    private readonly Collider[] _nearbyColliders = new Collider[128];
    private readonly List<Vector3> _enemyPositions = new List<Vector3>(32);
    private readonly List<Vector3> _plannedImpacts = new List<Vector3>(16);
    private readonly HashSet<EnemyTarget> _seenEnemies = new HashSet<EnemyTarget>();
    private float _lastShotTime;
    private bool _feedFromCellGeometry;

    public event Action<int> Fired;
    public int MissilesRemaining => _cells == null ? 0 : _cells.Length - _nextCell;
    public bool IsReloading => _reloading;

    private void Awake()
    {
        CacheVisuals();
    }

    public void Configure(int damage, float range, float fireInterval, int level)
    {
        _damage = damage;
        _range = range;
        _shotInterval = Mathf.Max(.05f, fireInterval);
        _level = level;
    }

    public void SetRig(Cell[] cells, Transform aimOrigin, Missile missilePrefab, bool feedFromCellGeometry)
    {
        _cells = cells;
        _aimOrigin = aimOrigin;
        _firePoint = cells != null && cells.Length > 0 ? cells[0].FirePoint : null;
        _missilePrefab = missilePrefab;
        _feedFromCellGeometry = feedFromCellGeometry;
        _nextCell = 0;
        _reloading = false;
        _plannedImpacts.Clear();
        CacheVisuals();
    }

    public override void Tick(EnemyTarget target)
    {
        if (_durability != null && !_durability.IsOperational) return;
        if (_missilePrefab == null || _cells == null || _cells.Length == 0) return;

        if (_reloading)
        {
            UpdateReloadVisuals();
            return;
        }

        if (Time.time < _nextShotTime || !CanAttack(target)) return;
        Cell cell = _cells[_nextCell];
        if (cell.FirePoint == null) return;
        if (Time.time - _lastShotTime > 1f) _plannedImpacts.Clear();
        Vector3 impactPoint = ChooseImpactPoint(target);
        Missile missile = Instantiate(_missilePrefab, cell.FirePoint.position, cell.FirePoint.rotation);
        missile.SetBlastRadius(BlastRadius);
        missile.InitializeArtillery(impactPoint, _damage);
        _plannedImpacts.Add(impactPoint);
        _lastShotTime = Time.time;

        if (cell.Missile != null) cell.Missile.gameObject.SetActive(false);
        if (cell.Shutter != null) cell.Shutter.localRotation = _closedRotations[_nextCell];
        Fired?.Invoke(_nextCell);
        _nextCell++;
        _nextShotTime = Time.time + _shotInterval;
        if (_nextCell < _cells.Length) return;
        _reloading = true;
        _reloadStartTime = Time.time;
    }

    private void CacheVisuals()
    {
        if (_cells == null) return;
        _readyPositions = new Vector3[_cells.Length];
        _feedOffsets = new Vector3[_cells.Length];
        _closedRotations = new Quaternion[_cells.Length];

        for (int i = 0; i < _cells.Length; i++)
        {
            if (_cells[i].Missile != null)
            {
                _readyPositions[i] = _cells[i].Missile.localPosition;
                if (_cells[i].FirePoint != null)
                {
                    Vector3 feedDirection = _feedFromCellGeometry  ? _cells[i].Missile.position - _cells[i].FirePoint.position : -_cells[i].FirePoint.forward;
                    if (feedDirection.sqrMagnitude > .000001f) _feedOffsets[i] = _cells[i].Missile.parent.InverseTransformVector(feedDirection.normalized * _feedOffset);
                }
            }
            if (_cells[i].Shutter != null) _closedRotations[i] = _cells[i].Shutter.localRotation;
        }
    }

    private void UpdateReloadVisuals()
    {
        float start = _reloadDuration - _feedDuration * _cells.Length;
        if (start < 0f) start = 0f;
        float elapsed = Time.time - _reloadStartTime;

        for (int i = 0; i < _cells.Length; i++)
        {
            float progress = Mathf.Clamp01((elapsed - start - i * _feedDuration) / _feedDuration);
            if (progress <= 0f) continue;
            Cell cell = _cells[i];
            float slide = Mathf.Clamp01((progress - .2f) / .6f);
            if (cell.Missile != null)
            {
                if (!cell.Missile.gameObject.activeSelf) cell.Missile.gameObject.SetActive(true);
                cell.Missile.localPosition = _readyPositions[i] + _feedOffsets[i] * (1f - slide);
            }
            if (cell.Shutter != null)
            {
                float open = Mathf.Clamp01(progress / .2f) * Mathf.Clamp01((1f - progress) / .2f);
                cell.Shutter.localRotation = _closedRotations[i] * Quaternion.Euler(_shutterOpenAngle * open, 0f, 0f);
            }
        }

        if (elapsed < _reloadDuration) return;
        _nextCell = 0;
        _reloading = false;
        _plannedImpacts.Clear();
        _nextShotTime = Time.time;
    }

    private Vector3 ChooseImpactPoint(EnemyTarget currentTarget)
    {
        _enemyPositions.Clear();
        _seenEnemies.Clear();
        int count = Physics.OverlapSphereNonAlloc(transform.position, _range, _nearbyColliders, Physics.AllLayers, QueryTriggerInteraction.Ignore);

        for (int i = 0; i < count; i++)
        {
            EnemyTarget enemy = _nearbyColliders[i].GetComponentInParent<EnemyTarget>();
            if (enemy == null || enemy.Durability == null || enemy.Durability.CurrentDurability <= 0 || !_seenEnemies.Add(enemy)) continue;

            AddPredictedPosition(enemy);
        }
        if (_enemyPositions.Count == 0) AddPredictedPosition(currentTarget);

        float radius = BlastRadius;
        float radiusSqr = radius * radius;
        float bestScore = float.NegativeInfinity;
        Vector3 bestPoint = _enemyPositions[0];

        foreach (Vector3 candidate in _enemyPositions)
        {
            float score = 0f;
            foreach (Vector3 enemyPosition in _enemyPositions)
            {
                if ((enemyPosition - candidate).sqrMagnitude > radiusSqr) continue;
                bool covered = false;
                foreach (Vector3 planned in _plannedImpacts)
                {
                    if ((enemyPosition - planned).sqrMagnitude <= radiusSqr)
                    {
                        covered = true;
                        break;
                    }
                }
                score += covered ? .15f : 1f;
            }
            if (score <= bestScore) continue;
            bestScore = score;
            bestPoint = candidate;
        }
        return bestPoint;
    }

    private float BlastRadius => _missilePrefab.BlastRadius + (_level - 1) * .07f;

    private void AddPredictedPosition(EnemyTarget enemy)
    {
        if (enemy == null) return;
        Vector3 predicted = enemy.transform.position;
        NavMeshAgent agent = enemy.GetComponent<NavMeshAgent>();

        if (agent != null && agent.isOnNavMesh)
        {
            float distance = Mathf.Max(agent.velocity.magnitude,
                agent.desiredVelocity.magnitude * .75f) * _missilePrefab.ArtilleryFlightTime;
            Vector3[] corners = agent.hasPath && !agent.pathPending ? agent.path.corners : null;

            if (corners != null && corners.Length > 1)
            {
                for (int i = 1; i < corners.Length && distance > 0f; i++)
                {
                    float length = Vector3.Distance(predicted, corners[i]);
                    if (length <= .01f) continue;
                    float step = Mathf.Min(distance, length);
                    predicted = Vector3.MoveTowards(predicted, corners[i], step);
                    distance -= step;
                }
            }
            else predicted += agent.velocity * _missilePrefab.ArtilleryFlightTime;
        }

        if (NavMesh.SamplePosition(predicted, out NavMeshHit ground, 1.5f, NavMesh.AllAreas))
            predicted = ground.position;
        if ((predicted - transform.position).sqrMagnitude <= _range * _range)
            _enemyPositions.Add(predicted);
        else if (_enemyPositions.Count == 0)
            _enemyPositions.Add(enemy.transform.position);
    }
}
