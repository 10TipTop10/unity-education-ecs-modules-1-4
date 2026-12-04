using UnityEngine;

public class MainGate : MonoBehaviour
{
    [SerializeField] private MissionController _mission;
    [SerializeField] private Animator _animator;
    [SerializeField] private Transform _leftDoor;
    [SerializeField] private Transform _rightDoor;
    [SerializeField] private Transform _leftGear;
    [SerializeField] private Transform _rightGear;
    [SerializeField] private BoxCollider _leftDoorCollider;
    [SerializeField] private BoxCollider _rightDoorCollider;
    [SerializeField, Min(.1f)] private float _openingDuration = 2f;
    [SerializeField, Min(.1f)] private float _closingDuration = 2.5f;
    [SerializeField, Min(0f)] private float _closingWarning = 1f;
    [SerializeField, Min(.01f)] private float _gearPitchRadius = .265f;
    [SerializeField, Min(1)] private int _crushDamage = 200;

    private readonly Collider[] _overlaps = new Collider[16];
    private Quaternion _leftGearRest;
    private Quaternion _rightGearRest;
    private float _leftDoorClosedX;
    private float _rightDoorClosedX;
    private float _openAmount;
    private float _closeAfter;
    private bool _shouldOpen;
    private bool _closingThisFrame;
    private bool _hitPlayerThisClose;
    private bool _demonstrationControlled;

    public bool IsFullyOpen => _openAmount >= .999f;
    public bool IsFullyClosed => _openAmount <= .001f && Time.time >= _closeAfter;

    private static readonly int OpenAmount = Animator.StringToHash("OpenAmount");

    private void Awake()
    {
        _leftDoorClosedX = _leftDoor.localPosition.x;
        _rightDoorClosedX = _rightDoor.localPosition.x;
        _leftGearRest = _leftGear.localRotation;
        _rightGearRest = _rightGear.localRotation;

        if (_mission == null)
            _mission = FindFirstObjectByType<MissionController>();
    }

    private void OnEnable()
    {
        if (_mission != null)
            _mission.StateChanged += OnMissionStateChanged;
    }

    private void Start()
    {
        if (_mission != null)
            OnMissionStateChanged(_mission.CurrentState);

        _animator.SetFloat(OpenAmount, _openAmount);
    }

    private void OnDisable()
    {
        if (_mission != null)
            _mission.StateChanged -= OnMissionStateChanged;
    }

    private void OnMissionStateChanged(MissionState state)
    {
        if (_demonstrationControlled) return;

        bool open = state == MissionState.WaveIncoming || state == MissionState.Wave;
        if (open == _shouldOpen) return;

        _shouldOpen = open;
        if (open)
        {
            _hitPlayerThisClose = false;
        }
        else if (_openAmount > 0f)
        {
            _closeAfter = Time.time + _closingWarning;
        }
    }

    public void EnableDemonstrationControl()
    {
        _demonstrationControlled = true;
        _shouldOpen = false;
        _closeAfter = 0f;
    }

    public void SetDemonstrationOpen(bool open)
    {
        if (!_demonstrationControlled || open == _shouldOpen) return;

        _shouldOpen = open;
        if (open)
            _hitPlayerThisClose = false;
        else if (_openAmount > 0f)
            _closeAfter = Time.time + _closingWarning;
    }

    private void Update()
    {
        float previous = _openAmount;
        float target = _shouldOpen || Time.time < _closeAfter ? 1f : 0f;
        float duration = target > _openAmount ? _openingDuration : _closingDuration;
        _openAmount = Mathf.MoveTowards(_openAmount, target, Time.deltaTime / duration);
        _closingThisFrame = _openAmount < previous;
        _animator.SetFloat(OpenAmount, Mathf.SmoothStep(0f, 1f, _openAmount));
    }

    private void LateUpdate()
    {
        float leftTravel = _leftDoor.localPosition.x - _leftDoorClosedX;
        float rightTravel = _rightDoor.localPosition.x - _rightDoorClosedX;
        _leftGear.localRotation = _leftGearRest * Quaternion.AngleAxis(
            -leftTravel / _gearPitchRadius * Mathf.Rad2Deg, Vector3.up);
        _rightGear.localRotation = _rightGearRest * Quaternion.AngleAxis(
            -rightTravel / _gearPitchRadius * Mathf.Rad2Deg, Vector3.up);

        if (!_closingThisFrame || _hitPlayerThisClose) return;

        Physics.SyncTransforms();
        _hitPlayerThisClose = TryCrushPlayer(_leftDoorCollider) || TryCrushPlayer(_rightDoorCollider);
    }

    private bool TryCrushPlayer(BoxCollider door)
    {
        Bounds bounds = door.bounds;
        int count = Physics.OverlapBoxNonAlloc(bounds.center, bounds.extents, _overlaps,
            Quaternion.identity, Physics.AllLayers, QueryTriggerInteraction.Ignore);

        for (int i = 0; i < count; i++)
        {
            PlayerIdentity player = _overlaps[i].GetComponentInParent<PlayerIdentity>();
            if (player == null) continue;

            Durability durability = player.GetComponent<Durability>();
            if (durability == null || durability.CurrentDurability <= 0) continue;

            durability.TakeDamage(_crushDamage, door.transform.position);
            return true;
        }

        return false;
    }
}
