using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System;

public class EnemySpawner : MonoBehaviour
{
    [SerializeField] private WaveSettings[] _waves;
    [SerializeField] private EnemyRoute _route;
    [SerializeField] private Durability _baseTarget;
    [SerializeField] private Durability _playerTarget;
    [SerializeField] private ScrapStorage _scrapStorage;
    [SerializeField] private float _waveIncomingDuration = 2f;
    private readonly List<GameObject> _aliveEnemies = new();
    private bool _isPreparing;
    private bool _startWaveRequested;
    private int _spawningGroups;

    public event Action<int, int, float> PreparationStarted;
    public event Action<int, int> WaveIncomingStarted;
    public event Action<int, int> WaveStarted;
    public event Action AllWavesCompleted;


    private void Start()
    {
        StartCoroutine(SpawnWaves());
    }

    public void SkipPreparation()
    {
        if (!_isPreparing) return;

        _startWaveRequested = true;
    }

    private void SpawnEnemy(EnemySpawnGroup group)
    {
        Transform spawnPoint = group.SpawnPoint != null ? group.SpawnPoint : transform;
        EnemyRoute route = group.Route != null ? group.Route : _route;
        GameObject enemy = Instantiate(group.EnemyPrefab, spawnPoint.position, spawnPoint.rotation);

        EnemyMovement movement = enemy.GetComponent<EnemyMovement>();
        movement.SetRoute(route);
        enemy.GetComponent<EnemyAttack>().SetTargets(_baseTarget, _playerTarget);

        if(enemy.TryGetComponent(out ScrapReward reward))
        {
            reward.SetStorage(_scrapStorage);
        }

        if (group.Settings != null)
        {
            EnemySettings settings = group.Settings;
            Durability durability = enemy.GetComponent<Durability>();
            durability.SetMaxDurability(settings.MaxDurability);
            durability.SetEnemySettings(settings);
            movement.SetNormalSpeed(settings.MoveSpeed);
            enemy.GetComponent<EnemyAttack>().SetSettings(settings);
            if (reward != null) reward.SetAmount(settings.ScrapReward);
            TintPrototype(enemy, settings.PrototypeColor);
        }
        _aliveEnemies.Add(enemy);
    }

    private void TintPrototype(GameObject enemy, Color color)
    {
        MaterialPropertyBlock properties = new MaterialPropertyBlock();

        foreach (Renderer renderer in enemy.GetComponentsInChildren<Renderer>())
        {
            Material[] materials = renderer.sharedMaterials;
            for (int i = 0; i < materials.Length; i++)
            {
                if (materials[i] == null || !materials[i].HasProperty("_BaseColor")) continue;
                renderer.GetPropertyBlock(properties, i);
                properties.SetColor("_BaseColor", materials[i].GetColor("_BaseColor") * color);
                renderer.SetPropertyBlock(properties, i);
                properties.Clear();
            }
        }
    }

    private IEnumerator SpawnWaves()
    {
        for (int waveIndex = 0; waveIndex < _waves.Length; waveIndex++)
        {
            WaveSettings wave = _waves[waveIndex];

            int waveNumber = waveIndex + 1;

            PreparationStarted?.Invoke(waveNumber, _waves.Length, wave.PreparationTime);

            _isPreparing = true;
            _startWaveRequested = false;

            float preparationEndTime = Time.time + wave.PreparationTime;

            while (Time.time < preparationEndTime && !_startWaveRequested)
            {
                if(_baseTarget==null || _baseTarget.CurrentDurability <= 0)
                {
                    _isPreparing = false;
                    yield break;
                }

                yield return null;
            }

            _isPreparing = false;

            if (_baseTarget == null || _baseTarget.CurrentDurability <= 0) yield break;
            WaveIncomingStarted?.Invoke(waveNumber, _waves.Length);
            yield return new WaitForSeconds(_waveIncomingDuration);

            if (_baseTarget == null || _baseTarget.CurrentDurability <= 0) yield break;
            WaveStarted?.Invoke(waveNumber, _waves.Length);
            _spawningGroups = 0;

            if (wave.Groups != null)
            {
                foreach (EnemySpawnGroup group in wave.Groups)
                {
                    if (group == null || group.EnemyPrefab == null || group.EnemyCount <= 0) continue;
                    _spawningGroups++;
                    StartCoroutine(SpawnGroup(group));
                }
            }
            while (_spawningGroups > 0 || _aliveEnemies.Count > 0)
            {
                if (_baseTarget == null || _baseTarget.CurrentDurability <= 0) yield break;
                _aliveEnemies.RemoveAll(enemy => enemy == null);

                yield return null;
            }
        }
        AllWavesCompleted?.Invoke();
    }

    private IEnumerator SpawnGroup(EnemySpawnGroup group)
    {
        if (group.StartDelay > 0f)
            yield return new WaitForSeconds(group.StartDelay);

        for (int i = 0; i < group.EnemyCount; i++)
        {
            if (_baseTarget == null || _baseTarget.CurrentDurability <= 0) break;
            SpawnEnemy(group);
            if (i < group.EnemyCount - 1)
                yield return new WaitForSeconds(group.SpawnInterval);
        }

        _spawningGroups--;
    }
}
