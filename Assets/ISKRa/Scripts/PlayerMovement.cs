using UnityEngine;

public class PlayerMovement : MonoBehaviour
{
    [SerializeField] private PlayerInputReader _input;
    [SerializeField] private Rigidbody _rigidbody;
    [SerializeField] private Transform _transform;
    [SerializeField] private Camera _camera;

    [SerializeField] private float _forwardSpeed = 4f;
    [SerializeField] private float _reverseSpeed = 2.5f;
    [SerializeField] private float _rotationSpeed = 180f;
    [SerializeField] private float _acceleration = 24f;
    [SerializeField] private float _braking = 30f;

    [SerializeField] private float _enterReverseThreshold = -0.65f;
    [SerializeField] private float _exitReverseThreshold = -0.5f;

    private PhysicsMaterial _slideMaterial;
    private bool _isReversing;
    private readonly RaycastHit[] _wallHits = new RaycastHit[8];
    private Vector3 _inputDirection;
    private Vector3 _wallNormal;
    private float _wallUntil;
    public float SpeedMultiplier { get; set; } = 1f;

    private void Awake()
    {
        _slideMaterial = new PhysicsMaterial("ISKRa Slide")
        {
            dynamicFriction = 0f,
            staticFriction = 0f,
            frictionCombine = PhysicsMaterialCombine.Minimum
        };
        GetComponent<Collider>().sharedMaterial = _slideMaterial;
    }

    private void OnDestroy()
    {
        if (_slideMaterial != null) Destroy(_slideMaterial);
    }

    private void FixedUpdate()
    {
        Vector2 input = _input.MoveDirection;
        Vector3 velocity = _rigidbody.linearVelocity;
        Vector3 horizontalVelocity = new Vector3(velocity.x, 0f, velocity.z);
        Vector3 desiredVelocity = Vector3.zero;

        if (input.sqrMagnitude >= .01f)
        {
            Vector3 cameraForward = _camera.transform.forward;
            cameraForward.y = 0f;
            cameraForward.Normalize();

            Vector3 cameraRight = _camera.transform.right;
            cameraRight.y = 0f;
            cameraRight.Normalize();

            Vector3 desiredDirection = (cameraRight * input.x + cameraForward * input.y).normalized;
            _inputDirection = desiredDirection;
            ProbeWall(desiredDirection);
            if (Time.time >= _wallUntil || Vector3.Dot(desiredDirection, _wallNormal) >= -.02f)
                _wallNormal = Vector3.zero;

            Vector3 travelDirection = desiredDirection;
            if (_wallNormal.sqrMagnitude > 0f)
            {
                float inwardAmount = Mathf.Min(.12f,
                    -Vector3.Dot(desiredDirection, _wallNormal) * .12f);
                travelDirection = Vector3.ProjectOnPlane(desiredDirection, _wallNormal)
                    - _wallNormal * inwardAmount;
            }

            if (travelDirection.sqrMagnitude > .0001f)
            {
                Vector3 travelForward = travelDirection.normalized;
                UpdateDrivingDirection(Vector3.Dot(_transform.forward, travelForward));

                Vector3 desiredForward = _isReversing ? -travelForward : travelForward;
                Quaternion targetRotation = Quaternion.LookRotation(desiredForward, Vector3.up);
                Quaternion rotation = Quaternion.RotateTowards(_rigidbody.rotation, targetRotation,
                    _rotationSpeed * Time.fixedDeltaTime);
                _rigidbody.MoveRotation(rotation);

                Vector3 forward = rotation * Vector3.forward;
                float facing = Vector3.Dot(forward, travelForward);
                float facingAmount = _isReversing ? Mathf.Clamp01(-facing) : Mathf.Clamp01(facing);
                float speed = (_isReversing ? _reverseSpeed : _forwardSpeed) * SpeedMultiplier;
                desiredVelocity = forward * (_isReversing ? -1f : 1f) *
                    speed * facingAmount * travelDirection.magnitude * Mathf.Clamp01(input.magnitude);
            }
        }
        else
        {
            _inputDirection = Vector3.zero;
            _wallNormal = Vector3.zero;
        }

        float rate = desiredVelocity.sqrMagnitude > horizontalVelocity.sqrMagnitude
            ? _acceleration : _braking;
        horizontalVelocity = Vector3.MoveTowards(horizontalVelocity, desiredVelocity,
            rate * Time.fixedDeltaTime);
        _rigidbody.linearVelocity = new Vector3(horizontalVelocity.x, velocity.y,
            horizontalVelocity.z);
    }

    private void ProbeWall(Vector3 direction)
    {
        int count = Physics.SphereCastNonAlloc(_rigidbody.position + Vector3.up * .5f,
            .34f, direction, _wallHits, .18f, Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Ignore);

        for (int i = 0; i < count; i++)
        {
            RaycastHit hit = _wallHits[i];
            if (hit.collider.attachedRigidbody == _rigidbody) continue;
            RememberWall(hit.normal);
        }
    }

    private void OnCollisionEnter(Collision collision) => RememberContacts(collision);

    private void OnCollisionStay(Collision collision) => RememberContacts(collision);

    private void RememberContacts(Collision collision)
    {
        for (int i = 0; i < collision.contactCount; i++)
            RememberWall(collision.GetContact(i).normal);
    }

    private void RememberWall(Vector3 normal)
    {
        if (Mathf.Abs(normal.y) > .3f) return;
        normal.y = 0f;
        normal.Normalize();
        if (Vector3.Dot(_inputDirection, normal) >= -.05f) return;

        if (_wallNormal.sqrMagnitude > 0f && Time.time < _wallUntil)
        {
            if (Vector3.Dot(_wallNormal, normal) > .85f)
                _wallUntil = Time.time + .35f;
            return;
        }

        _wallNormal = normal;
        _wallUntil = Time.time + .35f;
    }

    private void UpdateDrivingDirection(float alignment)
    {
        if (_isReversing)
        {
            if (alignment > _exitReverseThreshold)
                _isReversing = false;
        }
        else if (alignment < _enterReverseThreshold)
        {
            _isReversing = true;
        }
    }
}
