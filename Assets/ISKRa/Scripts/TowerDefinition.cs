using UnityEngine;

[CreateAssetMenu(menuName = "ISKRa/Building/Tower Definition")]
public sealed class TowerDefinition : ScriptableObject
{
    [SerializeField] private string _displayName;
    [SerializeField, TextArea] private string _description;
    [SerializeField] private GameObject _prefab;
    [SerializeField, Min(1)] private int _buildCost = 40;
    [SerializeField, Range(0, 100)] private int _demolitionRefundPercent = 50;
    [SerializeField, Min(1)] private int _maxLevel = 10;
    [SerializeField, Min(1)] private int _firstUpgradeCost = 20;
    [SerializeField, Min(0)] private int _upgradeCostStep = 10;
    [SerializeField, Min(1)] private int _baseDamage = 10;
    [SerializeField, Min(0)] private int _damagePerLevel = 2;
    [SerializeField, Min(0.1f)] private float _baseRange = 6f;
    [SerializeField, Min(0f)] private float _rangePerLevel = 0.2f;
    [SerializeField, Min(0.05f)] private float _baseFireInterval = 0.5f;
    [SerializeField, Range(0f, 0.1f)] private float _intervalReductionPerLevel = 0.03f;

    public string DisplayName => _displayName;
    public string Description => _description;
    public GameObject Prefab => _prefab;
    public int BuildCost => _buildCost;
    public int DemolitionRefundPercent => _demolitionRefundPercent;
    public int MaxLevel => _maxLevel;
    public int UpgradeCost(int currentLevel) => _firstUpgradeCost + (currentLevel - 1) * _upgradeCostStep;
    public int Damage(int level) => _baseDamage + (level - 1) * _damagePerLevel;
    public float Range(int level) => _baseRange + (level - 1) * _rangePerLevel;
    public float FireInterval(int level) => Mathf.Max(0.05f, _baseFireInterval * (1f - (level - 1) * _intervalReductionPerLevel));
}
