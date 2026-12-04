using UnityEngine;

[CreateAssetMenu(fileName = "EnemySettings", menuName = "ISKRa/Enemies/Enemy Settings")]
public class EnemySettings : ScriptableObject
{
    [SerializeField, Min(1)] private int _maxDurability = 100;
    [SerializeField, Min(0.1f)] private float _moveSpeed = 3f;
    [SerializeField, Min(1)] private int _damage = 7;
    [SerializeField, Min(0.05f)] private float _attackInterval = 0.67f;
    [SerializeField, Min(0.1f)] private float _attackRange = 1f;
    [SerializeField, Min(0)] private int _scrapReward = 10;
    [SerializeField, Min(0f)] private float _bulletDamage = 1f;
    [SerializeField, Min(0f)] private float _energyDamage = 1f;
    [SerializeField, Min(0f)] private float _piercingDamage = 1f;
    [SerializeField, Min(0f)] private float _explosiveDamage = 1f;
    [SerializeField] private Color _prototypeColor = Color.white;

    public int MaxDurability => _maxDurability;
    public float MoveSpeed => _moveSpeed;
    public int Damage => _damage;
    public float AttackInterval => _attackInterval;
    public float AttackRange => _attackRange;
    public int ScrapReward => _scrapReward;
    public Color PrototypeColor => _prototypeColor;

    public float DamageMultiplier(DamageKind kind)
    {
        return kind switch
        {
            DamageKind.Bullet => _bulletDamage,
            DamageKind.Energy => _energyDamage,
            DamageKind.Piercing => _piercingDamage,
            DamageKind.Explosive => _explosiveDamage,
            _ => 1f
        };
    }
}
