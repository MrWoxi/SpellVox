using UnityEngine;
using Unity.VisualScripting;
public class EnemyAi : MonoBehaviour
{
    Transform target;
    public float LookRadius = 10f;
    public float force = 10;
    public float maxSpeed = 10;

    public float minDistans = 2;

    Rigidbody rb;
    private void Start()
    {
        target = Object.FindAnyObjectByType<PlayerController>().transform;
        rb = GetComponent<Rigidbody>();
    }

    private void FixedUpdate()
    {
        float distans = Vector3.Distance(transform.position, target.position);
        if(distans < LookRadius && distans > minDistans)
        {
            Vector3 dir = (target.position - transform.position).normalized;
            if(rb.linearVelocity.magnitude <= maxSpeed)
            {
                rb.AddForce(dir * force);
            }
        }
    }
    private void OnDrawGizmos()
    {
        Gizmos.DrawWireSphere(transform.position, LookRadius);
    }
}
