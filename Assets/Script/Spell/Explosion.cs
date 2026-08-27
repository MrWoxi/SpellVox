using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Audio;

public class Explosion : MonoBehaviour
{

    DataFireBall data;
    private void Awake()
    {
        data = GetComponent<DataFireBall>();
    }

    public async Task<Vector3[]> ExplodeAsync()  // переименуйте для ясности
    {
        Vector3[] result = new Vector3[0];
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
            result = await worldChanks.ExplosionObjectChanks(worldRadius, worldHitPoint);
        }

/*        foreach (Collider col in overlappedColliders)
        {
            Rigidbody rb = col.GetComponent<Rigidbody>();
            if (rb != null && rb.isKinematic != true)
                rb.AddExplosionForce(data.Force, transform.position, data.Radius);
        }*/
        return result;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.DrawWireSphere(transform.position, data.Radius);
    }
}
