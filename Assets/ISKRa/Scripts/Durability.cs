using System;
using UnityEngine;

public class Durability : MonoBehaviour
{
    [SerializeField] private int _maxDurability = 100;
    [SerializeField, Min(1)] private int _restartDurability = 1;

    public int MaxDurability => _maxDurability;
    public event Action<int, int> OnDurabilityChange;
    public event Action<int, Vector3?> Damaged;
    public int CurrentDurability { get; private set; }
    public bool IsOperational { get; private set; }
    public float DamageMultiplier { get; set; } = 1f;
    private EnemySettings _enemySettings;
    public event Action Depleted;

    private void Awake()
    {
        CurrentDurability = _maxDurability;
        IsOperational = true;
    }

    public void SetMaxDurability(int value)
    {
        _maxDurability = Mathf.Max(1, value);
        CurrentDurability = _maxDurability;
        IsOperational = true;
    }

    public void SetEnemySettings(EnemySettings settings)
    {
        _enemySettings = settings;
    }

    public void TakeDamage(int amount, Vector3? hitOrigin = null, DamageKind kind = DamageKind.General)
    {
        if (amount <= 0) return;
        if (CurrentDurability <= 0) return;

        int previousDurability = CurrentDurability;
        float resistance = _enemySettings != null ? _enemySettings.DamageMultiplier(kind) : 1f;
        int damage = Mathf.RoundToInt(amount * DamageMultiplier * resistance);
        if (damage <= 0) return;
        CurrentDurability = Mathf.Max(CurrentDurability - damage, 0);
        if (CurrentDurability == 0) IsOperational = false;

        Damaged?.Invoke(previousDurability - CurrentDurability, hitOrigin);
        OnDurabilityChange?.Invoke(CurrentDurability, _maxDurability);

        if(CurrentDurability<= 0)
        {
            Depleted?.Invoke();
        }

    }

    public void Repair(int amount)
    {
        if (amount <= 0) return;
        if (CurrentDurability >= _maxDurability) return;

        CurrentDurability = Mathf.Min(CurrentDurability + amount, _maxDurability);
        if (CurrentDurability >= _restartDurability) IsOperational = true;

        OnDurabilityChange?.Invoke(CurrentDurability, _maxDurability);
    }

    public void RestoreFull()
    {
        Repair(_maxDurability - CurrentDurability);
    }
}
