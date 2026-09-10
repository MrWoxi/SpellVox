
using UnityEngine;


public class FierBallEffect : MonoBehaviour
{
    public float TimerLive = 10f;
    Explosion exp;
    Particalboom myParticle;
    [SerializeField] private LayerMask destroyableLayers;

    private void Awake()
    {
        myParticle = GetComponent<Particalboom>();
        exp = GetComponent<Explosion>();
    }
    private void OnCollisionEnter(Collision collision)
    {
        if (((1 << collision.gameObject.layer) & destroyableLayers) == 0)
            return;
        ExplodeAndDestroy(collision.contacts[0].point, 400);
    }
    private void FixedUpdate()
    {
        TimerLive -= Time.fixedDeltaTime;
        if (TimerLive < 0)
        {
            myParticle.CreateBoomParticle(transform.position, 0);
            Destroy(gameObject);
        }

    }
    private bool isExploding = false;

    public void ExplodeAndDestroy(Vector3 point, int countShards)
    {
        if (isExploding) return; 
        isExploding = true;

        exp.Explode();
        myParticle.CreateBoomParticle(point, countShards);
        Destroy(gameObject);
    }
}

