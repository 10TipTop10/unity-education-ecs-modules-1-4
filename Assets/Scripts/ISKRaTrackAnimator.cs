using UnityEngine;

public class ISKRaTrackAnimator : MonoBehaviour
{
    [SerializeField] private float _halfTrackDistance = 0.8f;
    [SerializeField] private float _distancePerLink = 0.09f;
    [SerializeField] private SkinnedMeshRenderer _leftTrack;
    [SerializeField] private SkinnedMeshRenderer _rightTrack;
    [SerializeField] private Transform _wheelFrontLeft;
    [SerializeField] private Transform _wheelBackLeft;
    [SerializeField] private Transform _engineTrackLeft;

    [SerializeField] private Transform _wheelFrontRight;
    [SerializeField] private Transform _wheelBackRight;
    [SerializeField] private Transform _engineTrackRight;


    private Vector3 _previousPosition;
    private const float WheelDegreesPerLink = 23.733f;
    private const float EngineDegreesPerLink = -60f;
    private float _previousYaw;
    private float _leftPhase;
    private float _rightPhase;

    private void OnEnable()
    {
        _previousPosition = transform.position;
        _previousYaw = transform.eulerAngles.y;
    }

    private void LateUpdate()
    {
        Vector3 displacement = transform.position - _previousPosition;
        float forwardDistance = Vector3.Dot(displacement, transform.forward);
        float yawDelta = Mathf.DeltaAngle(_previousYaw, transform.eulerAngles.y);

        float turnDistance = yawDelta * Mathf.Deg2Rad * _halfTrackDistance;
        float leftDistance = forwardDistance + turnDistance;
        float rightDistance = forwardDistance - turnDistance;

        float leftLinks = leftDistance / _distancePerLink;
        float rightLinks = rightDistance / _distancePerLink;

        _wheelFrontLeft.Rotate(Vector3.right, leftLinks * WheelDegreesPerLink, Space.Self);
        _wheelBackLeft.Rotate(Vector3.right, leftLinks * WheelDegreesPerLink, Space.Self);
        _engineTrackLeft.Rotate(Vector3.right, leftLinks * EngineDegreesPerLink, Space.Self);

        _wheelFrontRight.Rotate(Vector3.right, rightLinks * WheelDegreesPerLink, Space.Self);
        _wheelBackRight.Rotate(Vector3.right, rightLinks * WheelDegreesPerLink, Space.Self);
        _engineTrackRight.Rotate(Vector3.right, rightLinks * EngineDegreesPerLink, Space.Self);

        _leftPhase = Wrap01(_leftPhase + leftDistance / _distancePerLink);
        _rightPhase = Wrap01(_rightPhase + rightDistance / _distancePerLink);

        _leftTrack.SetBlendShapeWeight(0, _leftPhase * 100f);
        _rightTrack.SetBlendShapeWeight(0, _rightPhase * 100f);

        _previousPosition = transform.position;
        _previousYaw = transform.eulerAngles.y;
    }

    private static float Wrap01(float value)
    {
        return value - Mathf.Floor(value);
    }
}