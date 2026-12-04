using UnityEngine;

public class PlayerCameraFollow : MonoBehaviour
{
    [SerializeField] private Transform _target;
    [SerializeField] private float _distance = 14f;
    [SerializeField] private float _smoothTime = .25f;
    [SerializeField] private float _teleportDistance = 8f;

    private Vector3 _velocity;
    private Vector3 _offset;

    private void Start()
    {
        _offset = transform.rotation * Vector3.back * _distance;
        if (_target != null)
            transform.position = _target.position + _offset;
    }

    private void LateUpdate()
    {
        if (_target == null) return;

        Vector3 desiredPosition = _target.position + _offset;

        if (Vector3.Distance(transform.position, desiredPosition) > _teleportDistance)
        {
            transform.position = desiredPosition;
            _velocity = Vector3.zero;
            return;
        }

        transform.position = Vector3.SmoothDamp(transform.position, desiredPosition,
            ref _velocity, _smoothTime);
    }
}
