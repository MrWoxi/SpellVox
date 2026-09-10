using UnityEngine;

public class Explosion : MonoBehaviour
{
    public DataFireBall data;
    private void Awake()
    {
        data = GetComponent<DataFireBall>();
    }
    public virtual void Explode()
    {
    }
    private void OnDrawGizmosSelected()
    {
        Gizmos.DrawWireSphere(transform.position, data.Radius);
    }
}
