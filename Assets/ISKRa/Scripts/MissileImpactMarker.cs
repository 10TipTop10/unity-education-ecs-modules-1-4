using UnityEngine;

[RequireComponent(typeof(LineRenderer))]
public sealed class MissileImpactMarker : MonoBehaviour
{
    [SerializeField, Range(12, 64)] private int _segments = 40;
    [SerializeField, Min(0f)] private float _groundOffset = .04f;

    private LineRenderer _circle;

    public void Show(Vector3 center, float radius)
    {
        _circle = GetComponent<LineRenderer>();
        _circle.positionCount = _segments + 1;
        Vector3 point = center + Vector3.up * _groundOffset;

        for (int i = 0; i <= _segments; i++)
        {
            float angle = i * Mathf.PI * 2f / _segments;
            _circle.SetPosition(i, point + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius);
        }
    }
}
