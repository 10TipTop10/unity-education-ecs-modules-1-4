using System;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;

[Serializable]
public sealed class DifficultyProfile
{
    public string id;
    public float enemyHealthMultiplier;
    public float enemyDamageMultiplier;
}

[Serializable]
public sealed class DifficultyConfig
{
    public DifficultyProfile[] profiles;

    public DifficultyProfile GetProfile(string id)
    {
        if (profiles == null) return null;

        foreach (DifficultyProfile profile in profiles)
            if (profile != null && profile.id == id) return profile;

        return null;
    }

    public void Validate()
    {
        if (profiles == null || profiles.Length != 4)
            throw new InvalidDataException("В difficulty.json должны быть четыре профиля сложности.");

        string[] requiredIds = { "easy", "normal", "hard", "veryHard" };

        foreach (string id in requiredIds)
        {
            int matches = 0;

            foreach (DifficultyProfile profile in profiles)
            {
                if (profile == null || profile.id != id) continue;
                matches++;
                if (!IsPositiveFinite(profile.enemyHealthMultiplier) ||
                    !IsPositiveFinite(profile.enemyDamageMultiplier))
                    throw new InvalidDataException($"У профиля {id} множители должны быть больше нуля.");
            }

            if (matches != 1)
                throw new InvalidDataException($"Профиль {id} отсутствует или повторяется в difficulty.json.");
        }
    }

    private static bool IsPositiveFinite(float value) =>
        value > 0f && !float.IsNaN(value) && !float.IsInfinity(value);
}

public static class DifficultyConfigLoader
{
    public static async Task<DifficultyConfig> LoadAsync()
    {
        string path = Path.Combine(Application.streamingAssetsPath, "difficulty.json");
        string json = await File.ReadAllTextAsync(path);
        DifficultyConfig config = JsonUtility.FromJson<DifficultyConfig>(json);
        if (config == null)
            throw new InvalidDataException("Не получилось прочитать difficulty.json.");

        config.Validate();
        return config;
    }
}
