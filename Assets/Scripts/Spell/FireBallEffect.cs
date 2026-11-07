using UnityEngine;

public class FireBallEffect : MonoBehaviour
{
    public float Lifetime = 10f;

    [SerializeField] private LayerMask destroyableLayers;

    Explosion explosion;
    ExplosionParticles explosionParticles;

    private bool isExploding = false;

    public void ConfigureEnemy(int collisionMask)
    {
        destroyableLayers = collisionMask;
        GetComponent<Rigidbody>().collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
    }

    private void Awake()
    {
        // Existing player prefab predates the Enemy layer.
        int enemyLayer = LayerMask.NameToLayer("Enemy");
        if (enemyLayer >= 0) destroyableLayers |= 1 << enemyLayer;
        explosionParticles = GetComponent<ExplosionParticles>();
        explosion = GetComponent<Explosion>();
    }
    private void OnCollisionEnter(Collision collision)
    {
        if (((1 << collision.gameObject.layer) & destroyableLayers) == 0)
            return;
        ExplodeAndDestroy(collision.contacts[0].point, true);
    }
    private void FixedUpdate()
    {
        Lifetime -= Time.fixedDeltaTime;
        if (Lifetime < 0)
        {
            ExplodeAndDestroy(transform.position, false);
        }
    }

    public void ExplodeAndDestroy(Vector3 point, bool emitShards)
    {
        if (isExploding) return;
        isExploding = true;

        explosion.Explode();
        explosionParticles.CreateBoomParticle(point, emitShards);
        Destroy(gameObject);
    }
}
