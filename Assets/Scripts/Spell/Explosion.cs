using UnityEngine;

public class Explosion : MonoBehaviour
{
    public FireBallData data;

    private void Awake()
    {
        data = GetComponent<FireBallData>();
    }
    public virtual void Explode()
    {
    }
    private void OnDrawGizmosSelected()
    {
        Gizmos.DrawWireSphere(transform.position, data.Radius);
    }
}
