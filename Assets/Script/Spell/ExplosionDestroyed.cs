using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Audio;

public class ExplosionDestroyed : Explosion
{
    public override void Explode() 
    {
        HashSet<WorldChanks> worldsChanks = new HashSet<WorldChanks>();
        Collider[] overlappedColliders = Physics.OverlapSphere(transform.position, data.Radius);
        foreach (Collider col in overlappedColliders)
        {
            WorldChanks worldChanks = col.GetComponentInParent<WorldChanks>();
            if (worldChanks) worldsChanks.Add(worldChanks);
        }

        foreach (WorldChanks worldChanks in worldsChanks)
        {
            float worldRadius = data.Radius;
            Vector3 worldHitPoint = transform.position;
            worldChanks.ExplosionBlockChanks(worldRadius, worldHitPoint);
        }

       foreach (Collider col in overlappedColliders)
        {
            Rigidbody rb = col.GetComponent<Rigidbody>();
            if (rb != null && rb.isKinematic != true)
                rb.AddExplosionForce(data.Force, transform.position, data.Radius, 0);
        }
    }


}
