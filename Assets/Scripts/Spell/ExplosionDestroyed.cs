using System.Collections.Generic;
using UnityEngine;
using SpellVox.Combat;

public class ExplosionDestroyed : Explosion
{
    // Player defaults preserve the original spell. Enemy casts override these on their instance.
    public Faction SourceFaction { get; set; } = Faction.Player;
    public float Damage { get; set; } = 1;
    private readonly HashSet<IDamageable> damaged = new HashSet<IDamageable>();

    public override void Explode()
    {
        Collider[] overlappedColliders = Physics.OverlapSphere(transform.position, data.Radius);
        if (MainChunkManager != null)
        {
            float worldRadius = data.Radius;
            Vector3 worldHitPoint = transform.position;
            MainChunkManager.DestroyBlocksInChunks(worldRadius, worldHitPoint, data.Force);
        }


        damaged.Clear();
        foreach (Collider col in overlappedColliders)
        {
            var receiver = col.GetComponentInParent<IDamageable>();
            if (receiver != null)
            {
                if (receiver.Faction != SourceFaction && damaged.Add(receiver))
                    receiver.TakeDamage(new DamageInfo(Damage, SourceFaction, transform.position));
                // Preserve the original player's self-knockback, but never push allied enemies.
                if (SourceFaction == Faction.Enemy && receiver.Faction == Faction.Enemy) continue;
            }
            Rigidbody rb = col.GetComponent<Rigidbody>();
            if (rb != null && rb.isKinematic != true)
                rb.AddExplosionForce(data.Force, transform.position, data.Radius, 0);
        }
    }
}
