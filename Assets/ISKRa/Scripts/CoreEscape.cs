using System.Collections;
using UnityEngine;

public class CoreEscape : MonoBehaviour
{
    [SerializeField] private Transform _core;
    [SerializeField] private Transform _rotorPivot;
    [SerializeField] private Transform _leftBladePivot;
    [SerializeField] private Transform _rightBladePivot;
    [SerializeField, Min(.1f)] private float _ejectionHeight = 2f;
    [SerializeField, Min(.1f)] private float _ejectionDuration = .45f;
    [SerializeField, Min(.1f)] private float _flightSpeed = 12f;
    [SerializeField, Min(.1f)] private float _dockingDuration = .65f;
    [SerializeField] private float _rotorSpeed = 1080f;

    private Transform _coreParent;
    private Vector3 _coreRestPosition;
    private Quaternion _coreRestRotation;
    private Quaternion _rotorRestRotation;
    private Quaternion _leftBladeRestRotation;
    private Quaternion _rightBladeRestRotation;
    private float _rotorAngle;

    private void Awake()
    {
        _coreParent = _core.parent;
        _coreRestPosition = _core.localPosition;
        _coreRestRotation = _core.localRotation;
        _rotorRestRotation = _rotorPivot.localRotation;
        _leftBladeRestRotation = _leftBladePivot.localRotation;
        _rightBladeRestRotation = _rightBladePivot.localRotation;

        foreach (Collider part in _core.GetComponentsInChildren<Collider>())
            part.enabled = false;
    }

    public IEnumerator EjectAndFly(Transform destination)
    {
        Vector3 cameraOffset = _core.position - transform.position;
        _core.SetParent(null, true);

        Vector3 start = _core.position;
        Vector3 apex = start + Vector3.up * _ejectionHeight;
        float elapsed = 0f;
        while (elapsed < _ejectionDuration)
        {
            elapsed += Time.deltaTime;
            float progress = Mathf.Clamp01(elapsed / _ejectionDuration);
            float rise = 1f - (1f - progress) * (1f - progress);
            _core.position = Vector3.LerpUnclamped(start, apex, rise);

            SetBladeSpread(Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.45f, 1f, progress)));
            SpinRotor();

            transform.position = _core.position - cameraOffset;
            yield return null;
        }

        _core.position = apex;

        SetBladeSpread(1f);

        Vector3 flightStart = _core.position;
        Vector3 flightEnd = destination.position + Vector3.up * 1.5f;
        float distance = Vector3.Distance(flightStart, flightEnd);
        float duration = Mathf.Clamp(distance / _flightSpeed, .8f, 3.5f);
        elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float progress = Mathf.Clamp01(elapsed / duration);
            Vector3 position = Vector3.Lerp(flightStart, flightEnd, progress);
            position.y += Mathf.Sin(progress * Mathf.PI) * 1.2f;
            _core.position = position;
            SpinRotor();
            transform.position = _core.position - cameraOffset;
            yield return null;
        }

        _core.position = flightEnd;
    }

    public IEnumerator Dock()
    {
        Vector3 start = _core.position;
        Vector3 end = _coreParent.TransformPoint(_coreRestPosition);
        float elapsed = 0f;
        while (elapsed < _dockingDuration)
        {
            elapsed += Time.deltaTime;
            float progress = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / _dockingDuration));
            _core.position = Vector3.Lerp(start, end, progress);

            SetBladeSpread(1f - progress);
            SpinRotor();

            yield return null;
        }

        _core.SetParent(_coreParent, true);
        _core.localPosition = _coreRestPosition;
        _core.localRotation = _coreRestRotation;
        _rotorPivot.localRotation = _rotorRestRotation;
        _leftBladePivot.localRotation = _leftBladeRestRotation;
        _rightBladePivot.localRotation = _rightBladeRestRotation;
        _rotorAngle = 0f;
    }

    private void SetBladeSpread(float progress)
    {
        _leftBladePivot.localRotation = Quaternion.Slerp(_leftBladeRestRotation,
            Quaternion.Euler(0f, -90f, 0f), progress);
        _rightBladePivot.localRotation = Quaternion.Slerp(_rightBladeRestRotation,
            Quaternion.Euler(0f, 90f, 0f), progress);
    }

    private void SpinRotor()
    {
        _rotorAngle += _rotorSpeed * Time.deltaTime;
        _rotorPivot.localRotation = _rotorRestRotation * Quaternion.AngleAxis(_rotorAngle, Vector3.up);
    }
}
