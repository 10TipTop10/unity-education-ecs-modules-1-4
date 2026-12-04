using System;
using UnityEngine;

public sealed class BuildingVisualStages : MonoBehaviour
{
    [Serializable]
    public struct Stage
    {
        [Min(1)] public int MinimumLevel;
        public GameObject Root;
    }

    [SerializeField] private Stage[] _stages;

    public event Action<int> StageChanged;
    public int ActiveStageIndex { get; private set; } = -1;

    private void Awake()
    {
        SetLevel(1);
    }

    public void SetLevel(int level)
    {
        if (_stages == null || _stages.Length == 0) return;

        int selected = -1;
        int minimum = 0;

        for (int i = 0; i < _stages.Length; i++)
        {
            if (_stages[i].Root == null || _stages[i].MinimumLevel > level || _stages[i].MinimumLevel < minimum)
                continue;

            selected = i;
            minimum = _stages[i].MinimumLevel;
        }

        if (selected < 0 || selected == ActiveStageIndex) return;

        for (int i = 0; i < _stages.Length; i++)
            if (_stages[i].Root != null) _stages[i].Root.SetActive(i == selected);

        ActiveStageIndex = selected;
        StageChanged?.Invoke(selected);
    }
}
