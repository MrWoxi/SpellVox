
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
        ExplodeAndDestroy(collision.contacts[0].point, true);
    }
    private void FixedUpdate()
    {
        TimerLive -= Time.fixedDeltaTime;
        if (TimerLive < 0)
        {
            ExplodeAndDestroy(transform.position, false);
        }

    }
    private bool isExploding = false;

    public void ExplodeAndDestroy(Vector3 point, bool IsShards)
    {
        if (isExploding) return; 
        isExploding = true;

        exp.Explode();
        myParticle.CreateBoomParticle(point, IsShards);
        Destroy(gameObject);
    }
}

