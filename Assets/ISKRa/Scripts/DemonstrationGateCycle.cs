using System.Collections;
using UnityEngine;

public sealed class DemonstrationGateCycle : MonoBehaviour
{
    [SerializeField] private MainGate _gate;
    [SerializeField, Min(0f)] private float _closedPause = 2f;
    [SerializeField, Min(0f)] private float _openPause = 3f;

    private IEnumerator Start()
    {
        _gate.EnableDemonstrationControl();

        while (true)
        {
            yield return new WaitForSeconds(_closedPause);
            _gate.SetDemonstrationOpen(true);
            yield return new WaitUntil(() => _gate.IsFullyOpen);
            yield return new WaitForSeconds(_openPause);
            _gate.SetDemonstrationOpen(false);
            yield return new WaitUntil(() => _gate.IsFullyClosed);
        }
    }
}
