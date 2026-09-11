using System.Collections.Generic;
using UnityEngine;

public class ExplosionDestroyed : Explosion
{
    public override void Explode()
    {
        HashSet<WorldChunks> affectedWorlds = new HashSet<WorldChunks>();
        Collider[] overlappedColliders = Physics.OverlapSphere(transform.position, data.Radius);
        foreach (Collider col in overlappedColliders)
        {
            WorldChunks worldChunks = col.GetComponentInParent<WorldChunks>();
            if (worldChunks) affectedWorlds.Add(worldChunks);
        }

        foreach (WorldChunks worldChunks in affectedWorlds)
        {
            float worldRadius = data.Radius;
            Vector3 worldHitPoint = transform.position;
            worldChunks.DestroyBlocksInChunks(worldRadius, worldHitPoint);
        }

        foreach (Collider col in overlappedColliders)
        {
            Rigidbody rb = col.GetComponent<Rigidbody>();
            if (rb != null && rb.isKinematic != true)
                rb.AddExplosionForce(data.Force, transform.position, data.Radius, 0);
        }
    }
}
