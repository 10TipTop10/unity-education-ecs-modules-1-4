using System;
using UnityEngine;

[Serializable]
public class WaveSettings
{
    public float PreparationTime = 3f;
    public EnemySpawnGroup[] Groups;
}

[Serializable]
public class EnemySpawnGroup
{
    public GameObject EnemyPrefab;
    [EnemySettingsDropdown]
    public EnemySettings Settings;
    public Transform SpawnPoint;
    public EnemyRoute Route;
    [Min(1)] public int EnemyCount = 3;
    [Min(0f)] public float StartDelay;
    [Min(0.05f)] public float SpawnInterval = 2f;
}
