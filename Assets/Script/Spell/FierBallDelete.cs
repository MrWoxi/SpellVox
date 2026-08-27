using System.Collections;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using static UnityEngine.ParticleSystem;

public class FierBallDelete : MonoBehaviour
{
    float TimerLive = 10f;
    Explosion exp;
    Particalboom myParticle;
    

    private void Awake()
    {
        myParticle = GetComponent<Particalboom>();
        exp = GetComponent<Explosion>();
    }
    private void OnCollisionEnter(Collision collision)
    {
        ExplodeAndDestroy(collision.contacts[0].point);

        //myParticle.CreateBoomParticle(collision.contacts[0].point, VoxelDelete);
    }
    private void FixedUpdate()
    {
        TimerLive -= Time.fixedDeltaTime;
        if (TimerLive < 0)
        {
            ExplodeAndDestroy(transform.position);

        }

    }
    private bool isExploding = false;

    private async void ExplodeAndDestroy(Vector3 point)
    {
        if (isExploding) return; // уже взрываемся
        isExploding = true;

        Task<Vector3[]> task = exp.ExplodeAsync();
        await Task.WhenAll(task);

        // Проверяем, что объект ещё жив
        if (this == null || gameObject == null) return;

        Vector3[] voxelDelete = task.Result;
        myParticle.CreateBoomParticle(point, voxelDelete);
        Destroy(gameObject);
    }
}

