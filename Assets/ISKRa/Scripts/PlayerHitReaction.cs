using UnityEngine;

public class PlayerHitReaction : MonoBehaviour
{
    [SerializeField] private Durability _durability;
    [SerializeField] private Transform _chassis;
    [SerializeField] private Transform _bodySuspension;
    [SerializeField] private int _minimumDamage = 2;
    [SerializeField] private int _damageForMaximumTilt = 30;
    [SerializeField] private float _maximumTiltDegrees = 10f;
    [SerializeField] private float _reactionDuration = 0.38f;

    private Quaternion _restRotation;
    private float _elapsed;
    private float _pitch;
    private float _roll;
    private bool _reacting;

    private void Awake()
    {
        _restRotation = _bodySuspension.localRotation;
    }

    private void OnEnable()
    {
        _durability.Damaged += OnDamaged;
    }

    private void OnDisable()
    {
        _durability.Damaged -= OnDamaged;
        _reacting = false;
        _bodySuspension.localRotation = _restRotation;
    }

    private void OnDamaged(int damage, Vector3? hitOrigin)
    {
        if (damage < _minimumDamage || _durability.CurrentDurability == 0)
            return;

        float strength = Mathf.InverseLerp(1f, _damageForMaximumTilt, damage);
        float angle = strength * _maximumTiltDegrees;

        // Реакция попадания, отклонение назад. Нужно будет расчитать точку попадания и направление отклонения. Сейчас просто отклонение назад !!!
        Vector3 away = hitOrigin.HasValue
            ? _bodySuspension.position - hitOrigin.Value
            : -_chassis.forward;
        away.y = 0f;
        if (away.sqrMagnitude < 0.0001f)
            away = -_chassis.forward;

        Vector3 localAway = _chassis.InverseTransformDirection(away.normalized);
        _pitch = localAway.z * angle;
        _roll = -localAway.x * angle;
        _elapsed = 0f;
        _reacting = true;
    }

    private void LateUpdate()
    {
        if (!_reacting)
            return;

        _elapsed += Time.deltaTime;
        float progress = Mathf.Clamp01(_elapsed / _reactionDuration);
        float tilt = Mathf.Sin(progress * Mathf.PI);
        Quaternion worldTilt =
            Quaternion.AngleAxis(_pitch * tilt, _chassis.right) *
            Quaternion.AngleAxis(_roll * tilt, _chassis.forward);
        Quaternion restWorldRotation =
            _bodySuspension.parent.rotation * _restRotation;
        _bodySuspension.rotation = worldTilt * restWorldRotation;

        if (progress >= 1f)
        {
            _reacting = false;
            _bodySuspension.localRotation = _restRotation;
        }
    }
}
