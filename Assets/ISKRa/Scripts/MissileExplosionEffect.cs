using UnityEngine;

public sealed class MissileExplosionEffect : MonoBehaviour
{
    private static MissileExplosionEffect _prefab;
    private static bool _missingPrefabReported;

    public static void Spawn(Vector3 position, float radius, bool enemy)
    {
        if (_prefab == null) _prefab = Resources.Load<MissileExplosionEffect>("MissileExplosion");
        if (_prefab == null)
        {
            if (!_missingPrefabReported)
            {
                Debug.LogError("Missile prefab not detected.");
                _missingPrefabReported = true;
            }
            return;
        }

        MissileExplosionEffect effect = Instantiate(_prefab, position, Quaternion.identity);
        effect.transform.localScale = Vector3.one * Mathf.Max(.2f, radius);
        effect.Play(enemy);
    }

    private void Play(bool enemy)
    {
        Color glow = enemy ? new Color(1f, .22f, .08f) : new Color(.2f, .75f, 1f);
        foreach (ParticleSystem particles in GetComponentsInChildren<ParticleSystem>())
        {
            if (particles.name == "Shockwave" || particles.name == "Sparks")
            {
                ParticleSystem.MainModule main = particles.main;
                main.startColor = glow;
            }
            particles.Play();
        }
        Destroy(gameObject, 1.8f);
    }
}
