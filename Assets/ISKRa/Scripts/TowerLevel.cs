using System.Collections.Generic;
using UnityEngine;

public sealed class TowerLevel : MonoBehaviour
{
    private static readonly List<TowerLevel> ActiveTowers = new();
    public static IReadOnlyList<TowerLevel> BuiltTowers => ActiveTowers;

    private TowerDefinition _definition;
    private LaserWeapon _laser;
    private MachineGunWeapon _machineGun;
    private RailgunWeapon _railgun;
    private MissileTowerWeapon _missileTower;
    private EnemyTargeting _targeting;
    private BuildingVisualStages _visualStages;

    public int Level { get; private set; } = 1;
    public TowerDefinition Definition => _definition;

    private void OnEnable()
    {
        if (!ActiveTowers.Contains(this)) ActiveTowers.Add(this);
    }

    private void OnDisable()
    {
        ActiveTowers.Remove(this);
    }

    public void Initialize(TowerDefinition definition)
    {
        _definition = definition;
        _laser = GetComponentInChildren<LaserWeapon>(true);
        _machineGun = GetComponentInChildren<MachineGunWeapon>(true);
        _railgun = GetComponentInChildren<RailgunWeapon>(true);
        _missileTower = GetComponentInChildren<MissileTowerWeapon>(true);
        _targeting = GetComponentInChildren<EnemyTargeting>(true);
        _visualStages = GetComponent<BuildingVisualStages>();
        ApplySettings();
    }

    public void SetLevel(int level)
    {
        Level = Mathf.Clamp(level, 1, _definition.MaxLevel);
        ApplySettings();
    }

    private void ApplySettings()
    {
        if (_laser != null)
            _laser.Configure(_definition.Damage(Level), _definition.Range(Level), _definition.FireInterval(Level));
        if (_machineGun != null)
            _machineGun.Configure(_definition.Damage(Level), _definition.Range(Level), _definition.FireInterval(Level));
        if (_railgun != null)
            _railgun.Configure(_definition.Damage(Level), _definition.Range(Level), _definition.FireInterval(Level), Level);
        if (_missileTower != null)
            _missileTower.Configure(_definition.Damage(Level), _definition.Range(Level), _definition.FireInterval(Level), Level);
        if (_targeting != null)
            _targeting.SetTargetRange(_definition.Range(Level));

        if (_visualStages != null)
            _visualStages.SetLevel(Level);
    }
}
