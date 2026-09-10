using System.Collections;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using static UnityEngine.ParticleSystem;

public class FierBallBoom : MonoBehaviour
{
    public float TimerLive = 10f;
    Explosion exp;
    Particalboom myParticle;
    

    private void Awake()
    {
        myParticle = GetComponent<Particalboom>();
        exp = GetComponent<Explosion>();
    }
    private void OnCollisionEnter(Collision collision)
    {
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

