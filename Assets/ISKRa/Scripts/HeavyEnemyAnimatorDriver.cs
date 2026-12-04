using UnityEngine;
using UnityEngine.AI;

[DefaultExecutionOrder(100)]
public sealed class HeavyEnemyAnimatorDriver : MonoBehaviour
{
    [SerializeField] private Animator _animator;
    [SerializeField] private NavMeshAgent _agent;
    [SerializeField] private Renderer[] _signalRenderers;
    [SerializeField] private SkinnedMeshRenderer _leftTrack;
    [SerializeField] private SkinnedMeshRenderer _rightTrack;
    [SerializeField] private Transform[] _leftWheels;
    [SerializeField] private Transform[] _rightWheels;
    [SerializeField, Min(.01f)] private float _distancePerLink = .16f;
    [SerializeField, Min(.01f)] private float _wheelRadius = .28f;
    [SerializeField, Min(.01f)] private float _halfTrackDistance = .7f;
    [SerializeField, Min(0.1f)] private float _shutdownDuration = 0.65f;

    private static readonly int DriveSpeed = Animator.StringToHash("DriveSpeed");
    private static readonly int Shutdown = Animator.StringToHash("Shutdown");
    private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
    private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

    private MaterialPropertyBlock _properties;
    private float _shutdownTime;
    private bool _shuttingDown;
    private Vector3 _previousPosition;
    private float _previousYaw;
    private float _leftPhase;
    private float _rightPhase;

    private void OnEnable()
    {
        _previousPosition = transform.position;
        _previousYaw = transform.eulerAngles.y;
    }

    private void Update()
    {
        if (!_shuttingDown) return;

        _shutdownTime += Time.deltaTime;
        float light = 1f - Mathf.Clamp01(_shutdownTime / _shutdownDuration);
        SetSignalLight(light);
    }

    private void LateUpdate()
    {
        if (!_shuttingDown)
        {
            Vector3 displacement = transform.position - _previousPosition;
            float forward = Vector3.Dot(displacement, transform.forward);
            float yaw = Mathf.DeltaAngle(_previousYaw, transform.eulerAngles.y) * Mathf.Deg2Rad;
            AdvanceTrack(_leftTrack, _leftWheels, ref _leftPhase, forward + yaw * _halfTrackDistance);
            AdvanceTrack(_rightTrack, _rightWheels, ref _rightPhase, forward - yaw * _halfTrackDistance);
        }
        _previousPosition = transform.position;
        _previousYaw = transform.eulerAngles.y;
    }

    private void AdvanceTrack(SkinnedMeshRenderer track, Transform[] wheels, ref float phase, float distance)
    {
        phase = Mathf.Repeat(phase - distance / _distancePerLink, 1f);
        track.SetBlendShapeWeight(0, phase * 100f);
        float degrees = -distance / (2f * Mathf.PI * _wheelRadius) * 360f;

        foreach (Transform wheel in wheels)
            wheel.Rotate(Vector3.right, degrees, Space.Self);
    }

    public void PlayShutdown()
    {
        if (_shuttingDown) return;
        _shuttingDown = true;
        _shutdownTime = 0f;
        _animator.SetFloat(DriveSpeed, 0f);
        _animator.SetTrigger(Shutdown);
    }

    private void SetSignalLight(float intensity)
    {
        _properties ??= new MaterialPropertyBlock();
        foreach (Renderer renderer in _signalRenderers)
        {
            if (renderer == null) continue;
            Material[] materials = renderer.sharedMaterials;
            for (int i = 0; i < materials.Length; i++)
            {
                if (materials[i] == null || materials[i].name != "Enemy_Heavy_Red_Light") continue;
                renderer.GetPropertyBlock(_properties, i);
                _properties.SetColor(BaseColor, Color.Lerp(new Color(.08f, .012f, .01f),
                    new Color(.75f, .045f, .025f), intensity));
                _properties.SetColor(EmissionColor, new Color(1.5f, .09f, .05f) * intensity);
                renderer.SetPropertyBlock(_properties, i);
            }
        }
    }
}
