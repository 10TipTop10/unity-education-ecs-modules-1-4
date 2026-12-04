using UnityEngine;
using UnityEngine.AI;

[DefaultExecutionOrder(110)]
public sealed class HeavyMissileWalk : MonoBehaviour
{
    [SerializeField] private NavMeshAgent _agent;
    [SerializeField] private Transform _body;
    [SerializeField] private Transform[] _hips;
    [SerializeField] private Transform[] _knees;
    [SerializeField] private Transform[] _feet;
    [SerializeField] private Transform[] _upperActuators;
    [SerializeField] private Transform[] _lowerActuators;
    [SerializeField, Min(.05f)] private float _stepLimit = .48f;
    [SerializeField, Min(.05f)] private float _stepTriggerDistance = .38f;
    [SerializeField, Min(0f)] private float _stepLead = .28f;
    [SerializeField, Min(0f)] private float _frontStepExtra = .02f;
    [SerializeField, Min(.05f)] private float _stepDuration = .2f;
    [SerializeField, Min(0f)] private float _stepHeight = .16f;
    [SerializeField, Min(0f)] private float _bodyLift = .055f;
    [SerializeField, Min(0f)] private float _standingHeight = .1f;
    [SerializeField, Min(0f)] private float _footGroundOffset = .11f;

    private readonly Vector3[] _footTargets = new Vector3[6];
    private readonly Vector3[] _stepOrigins = new Vector3[6];
    private readonly Vector3[] _stepDestinations = new Vector3[6];
    private readonly Vector3[] _restFootPositions = new Vector3[6];
    private readonly Quaternion[] _restHipRotations = new Quaternion[6];
    private readonly Quaternion[] _restKneeRotations = new Quaternion[6];
    private readonly Quaternion[] _restFootRotations = new Quaternion[6];
    private readonly float[] _stepProgress = new float[6];
    private readonly bool[] _stepping = new bool[6];
    private readonly Vector3[] _upperMounts = new Vector3[6];
    private readonly Vector3[] _lowerMounts = new Vector3[6];
    private readonly Vector3[] _restActuatorDirections = new Vector3[6];
    private readonly Vector3[] _upperOrigins = new Vector3[6];
    private readonly Vector3[] _lowerOrigins = new Vector3[6];
    private readonly Quaternion[] _upperRotations = new Quaternion[6];
    private readonly Quaternion[] _lowerRotations = new Quaternion[6];
    private readonly Vector3[] _upperOffsets = new Vector3[6];
    private readonly Vector3[] _lowerOffsets = new Vector3[6];
    private Vector3 _bodyRest;
    private float _distance;
    private int _nextTripod;
    private int _activeTripod = -1;
    private bool _shutdown;

    private void Awake()
    {
        _bodyRest = _body.localPosition + Vector3.up * _standingHeight;
        for (int i = 0; i < 6; i++)
        {
            _restHipRotations[i] = _hips[i].localRotation;
            _restKneeRotations[i] = _knees[i].localRotation;
            _restFootRotations[i] = Quaternion.Inverse(transform.rotation) * _feet[i].rotation;
            _restFootPositions[i] = _body.InverseTransformPoint(_feet[i].position);
            _footTargets[i] = _feet[i].position + Vector3.up * _footGroundOffset;

            Vector3 upperMount = Vector3.Lerp(_hips[i].position, _knees[i].position, .7f);
            Vector3 lowerMount = Vector3.Lerp(_knees[i].position, _feet[i].position, .9f);

            _upperMounts[i] = _hips[i].InverseTransformPoint(upperMount);
            _lowerMounts[i] = _knees[i].InverseTransformPoint(lowerMount);
            _restActuatorDirections[i] = (lowerMount - upperMount).normalized;
            _upperOrigins[i] = _upperActuators[i].position;
            _lowerOrigins[i] = _lowerActuators[i].position;
            _upperRotations[i] = _upperActuators[i].rotation;
            _lowerRotations[i] = _lowerActuators[i].rotation;
            _upperOffsets[i] = upperMount - _upperOrigins[i];
            _lowerOffsets[i] = lowerMount - _lowerOrigins[i];
        }
    }

    private void LateUpdate()
    {
        float speed = !_shutdown && _agent.enabled && _agent.isOnNavMesh ? _agent.velocity.magnitude : 0f;
        float movement = speed * Time.deltaTime;
        _distance += movement;
        float moving = Mathf.Clamp01(speed / 1.5f);
        float lift = _shutdown ? -.13f : _bodyLift * moving * (.5f + .5f * Mathf.Cos(_distance * Mathf.PI / _stepLimit));
        _body.localPosition = Vector3.Lerp(_body.localPosition, _bodyRest + Vector3.up * lift,
            Mathf.Min(1f, 10f * Time.deltaTime));

        if (!_shutdown && _activeTripod < 0)
        {
            int tripod = _nextTripod;

            if (MaxFootError(tripod) < _stepTriggerDistance && MaxFootError(1 - tripod) > _stepTriggerDistance * 1.25f) tripod = 1 - tripod;
            if (MaxFootError(tripod) >= _stepTriggerDistance)
            {
                StartTripod(tripod, _agent.velocity);
                _activeTripod = tripod;
                _nextTripod = 1 - tripod;
            }
        }

        for (int i = 0; i < 6; i++)
        {
            if (_stepping[i])
            {
                _stepProgress[i] = Mathf.Min(1f, _stepProgress[i] + Time.deltaTime / _stepDuration);
                float phase = _stepProgress[i];
                _footTargets[i] = Vector3.Lerp(_stepOrigins[i], _stepDestinations[i], phase);
                _footTargets[i].y += Mathf.Sin(phase * Mathf.PI) * _stepHeight;
                if (phase >= 1f) _stepping[i] = false;
            }
            SolveLeg(i);
            SolveActuator(i);
        }
        if (_activeTripod >= 0 && !_stepping[_activeTripod]) _activeTripod = -1;
    }

    public void PlayShutdown()
    {
        _shutdown = true;
        for (int i = 0; i < 6; i++) _stepping[i] = false;
        _activeTripod = -1;
    }

    private float MaxFootError(int tripod)
    {
        float error = 0f;
        for (int i = tripod; i < 6; i += 2)
        {
            Vector3 delta = _body.TransformPoint(_restFootPositions[i]) - _footTargets[i];
            delta.y = 0f;
            error = Mathf.Max(error, delta.magnitude);
        }
        return error;
    }

    private void StartTripod(int tripod, Vector3 velocity)
    {
        for (int i = tripod; i < 6; i += 2)
        {
            _stepOrigins[i] = _footTargets[i];

            Vector3 neutral = _body.TransformPoint(_restFootPositions[i]);
            Vector3 direction = velocity;

            direction.y = 0f;

            if (direction.sqrMagnitude < .01f) direction = neutral - _footTargets[i];
            direction.y = 0f;

            Vector3 stepDirection = direction.normalized;
            bool frontLeg = Vector3.Dot(neutral - _body.position, stepDirection) > .1f;
            float lead = _stepLead + (frontLeg ? _frontStepExtra : 0f);
            Vector3 destination = neutral + stepDirection * lead + velocity * (_stepDuration * .5f);

            if (Physics.Raycast(destination + Vector3.up, Vector3.down, out RaycastHit hit, 3f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                destination.y = hit.point.y + _footGroundOffset;
            else
                destination.y = _stepOrigins[i].y;
            _stepDestinations[i] = destination;
            _stepProgress[i] = 0f;
            _stepping[i] = true;
        }
    }

    private void SolveLeg(int index)
    {
        Transform hip = _hips[index];
        Transform knee = _knees[index];
        Transform foot = _feet[index];

        hip.localRotation = _restHipRotations[index];
        knee.localRotation = _restKneeRotations[index];

        Vector3 upper = knee.position - hip.position;
        Vector3 lower = foot.position - knee.position;

        float upperLength = upper.magnitude;
        float lowerLength = lower.magnitude;

        Vector3 direction = _footTargets[index] - hip.position;

        float distance = Mathf.Clamp(direction.magnitude, .001f, upperLength + lowerLength - .001f);
        direction.Normalize();
        float along = (upperLength * upperLength - lowerLength * lowerLength + distance * distance) / (2f * distance);
        float sideways = Mathf.Sqrt(Mathf.Max(0f, upperLength * upperLength - along * along));

        Vector3 pole = Vector3.ProjectOnPlane(Vector3.up, direction).normalized;

        if (pole.sqrMagnitude < .001f) pole = Vector3.ProjectOnPlane(hip.right, direction).normalized;

        Vector3 kneeTarget = hip.position + direction * along + pole * sideways;

        hip.rotation = Quaternion.FromToRotation(upper, kneeTarget - hip.position) * hip.rotation;
        lower = foot.position - knee.position;
        knee.rotation = Quaternion.FromToRotation(lower, _footTargets[index] - knee.position) * knee.rotation;
        foot.rotation = transform.rotation * _restFootRotations[index];
    }

    private void SolveActuator(int index)
    {
        Vector3 upperMount = _hips[index].TransformPoint(_upperMounts[index]);
        Vector3 lowerMount = _knees[index].TransformPoint(_lowerMounts[index]);
        Vector3 direction = lowerMount - upperMount;

        if (direction.sqrMagnitude < .0001f) return;

        Quaternion turn = Quaternion.FromToRotation(_restActuatorDirections[index], direction.normalized);
        _upperActuators[index].rotation = turn * _upperRotations[index];
        _upperActuators[index].position = upperMount - turn * _upperOffsets[index];
        _lowerActuators[index].rotation = turn * _lowerRotations[index];
        _lowerActuators[index].position = lowerMount - turn * _lowerOffsets[index];
    }
}
