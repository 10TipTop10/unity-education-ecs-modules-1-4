using UnityEngine;
using UnityEngine.AI;

[DefaultExecutionOrder(-100)]
public class EnemySettingsApplier : MonoBehaviour
{
    [SerializeField] private EnemySettings _settings;
    [SerializeField] private Durability _durability;
    [SerializeField] private NavMeshAgent _agent;
    [SerializeField] private EnemyAttack _attack;
    [SerializeField] private ScrapReward _scrapReward;

    private void Awake()
    {
        if (_settings == null) return;

        _durability.SetMaxDurability(_settings.MaxDurability);
        _durability.SetEnemySettings(_settings);
        _agent.speed = _settings.MoveSpeed;
        _attack.SetSettings(_settings);
        _scrapReward.SetAmount(_settings.ScrapReward);
    }
}
