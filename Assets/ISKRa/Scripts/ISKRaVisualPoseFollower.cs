using UnityEngine;

[DefaultExecutionOrder(1000)]
public class ISKRaVisualPoseFollower : MonoBehaviour
{
    [SerializeField] private Transform _sourceBody;
    [SerializeField] private Transform _visualBody;
    [SerializeField] private Transform _sourceAim;
    [SerializeField] private Transform _visualAim;

    private Quaternion _bodyOffset;
    private Quaternion _aimOffset;

    private void Awake()
    {
        _bodyOffset = Quaternion.Inverse(_sourceBody.rotation) * _visualBody.rotation;
        _aimOffset = Quaternion.Inverse(_sourceAim.rotation) * _visualAim.rotation;
    }

    private void LateUpdate()
    {
        _visualBody.rotation = _sourceBody.rotation * _bodyOffset;
        _visualAim.rotation = _sourceAim.rotation * _aimOffset;
    }
}
