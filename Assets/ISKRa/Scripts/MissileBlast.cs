using System.Collections.Generic;
using UnityEngine;

public static class MissileBlast
{
    private static readonly Collider[] Hits = new Collider[128];
    private static readonly RaycastHit[] CoverHits = new RaycastHit[64];
    private static readonly HashSet<Durability> Damaged = new HashSet<Durability>();

    public static void Detonate(Vector3 center, float radius, int damage,
        bool enemyRocket, Durability directTarget = null)
    {
        MissileExplosionEffect.Spawn(center, Mathf.Max(.2f, radius), enemyRocket);
        Damaged.Clear();

        if (enemyRocket && directTarget != null &&
            directTarget.GetComponent<EnergyShield>() != null)
        {
            Damage(directTarget, damage, true);
            return;
        }
        if (radius <= 0f)
        {
            if (directTarget != null) Damage(directTarget, damage, enemyRocket);
            return;
        }

        int count = Physics.OverlapSphereNonAlloc(center, radius, Hits,
            Physics.AllLayers, QueryTriggerInteraction.Collide);
        for (int i = 0; i < count; i++)
        {
            Collider hit = Hits[i];
            EnergyShield shield = hit.GetComponentInParent<EnergyShield>();
            if (shield != null && !shield.IsActive) continue;
            Durability durability = shield != null ? shield.Durability :
                hit.GetComponentInParent<Durability>();
            if (!ValidTarget(durability, enemyRocket) || Damaged.Contains(durability)) continue;
            Vector3 point = hit.ClosestPoint(center);
            if (!Visible(center, point, durability)) continue;
            Apply(durability, center, point, radius, damage, enemyRocket);
        }

        if (enemyRocket)
        {
            foreach (TowerLevel tower in TowerLevel.BuiltTowers)
            {
                if (tower == null) continue;
                Durability durability = tower.GetComponent<Durability>();
                if (!ValidTarget(durability, true) || Damaged.Contains(durability)) continue;
                Vector3 point = tower.transform.position + Vector3.up;
                if ((point - center).sqrMagnitude <= radius * radius &&
                    Visible(center, point, durability))
                    Apply(durability, center, point, radius, damage, true);
            }
        }

        if (!enemyRocket && ValidTarget(directTarget, false) && !Damaged.Contains(directTarget))
            Damage(directTarget, damage, enemyRocket);
    }

    private static bool ValidTarget(Durability durability, bool enemyRocket)
    {
        if (durability == null || durability.CurrentDurability <= 0) return false;
        bool enemy = durability.GetComponent<EnemyTarget>() != null;
        if (enemyRocket == enemy) return false;
        EnergyShield shield = durability.GetComponent<EnergyShield>();
        return shield == null || shield.IsActive;
    }

    private static void Apply(Durability durability, Vector3 center, Vector3 point,
        float radius, int damage, bool enemyRocket)
    {
        float fraction = Mathf.Clamp01(Vector3.Distance(center, point) / radius);
        int amount = Mathf.Max(1, Mathf.RoundToInt(damage * Mathf.Lerp(1f, .35f, fraction)));
        Damage(durability, amount, enemyRocket);
    }

    private static void Damage(Durability durability, int damage, bool enemyRocket)
    {
        if (!Damaged.Add(durability)) return;
        EnergyShield shield = durability.GetComponent<EnergyShield>();
        if (shield != null) shield.Absorb(damage);
        else durability.TakeDamage(damage, null, DamageKind.Explosive);
    }

    private static bool Visible(Vector3 center, Vector3 point, Durability target)
    {
        Vector3 start = center + Vector3.up * .08f;
        Vector3 direction = point - start;
        float distance = direction.magnitude;
        if (distance < .01f) return true;
        int count = Physics.RaycastNonAlloc(start, direction / distance,
            CoverHits, distance, Physics.AllLayers, QueryTriggerInteraction.Collide);
        if (count == CoverHits.Length) return false;

        for (int i = 0; i < count; i++)
        {
            Collider collider = CoverHits[i].collider;
            Transform hit = collider.transform;
            if (hit.IsChildOf(target.transform)) continue;
            if (hit.GetComponentInParent<EnemyTarget>() != null) continue;
            if (collider.isTrigger)
            {
                EnergyShield shield = collider.GetComponentInParent<EnergyShield>();
                if (shield == null || !shield.IsActive) continue;
            }
            return false;
        }
        return true;
    }
}
