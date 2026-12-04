using System;
using UnityEngine;

public sealed class MissileTowerStageBindings : MonoBehaviour
{
    [Serializable]
    public struct Rig
    {
        public Transform YawAim;
        public Transform PitchAim;
        public MissileTowerWeapon.Cell[] Cells;
        public Missile Projectile;
        public bool FeedFromCellGeometry;
    }

    [SerializeField] private BuildingVisualStages _visualStages;
    [SerializeField] private EnemyTargeting _targeting;
    [SerializeField] private MissileTowerWeapon _weapon;
    [SerializeField] private Animator _animator;
    [SerializeField] private Rig[] _rigs;

    private void OnEnable()
    {
        _visualStages.StageChanged += ApplyStage;
        ApplyStage(_visualStages.ActiveStageIndex);
    }

    private void OnDisable()
    {
        _visualStages.StageChanged -= ApplyStage;
    }

    private void ApplyStage(int index)
    {
        if (index < 0 || index >= _rigs.Length) return;
        Rig rig = _rigs[index];
        _animator.Rebind();
        _targeting.SetAimParts(rig.YawAim, rig.PitchAim);
        _weapon.SetRig(rig.Cells, rig.PitchAim, rig.Projectile, rig.FeedFromCellGeometry);
    }
}
