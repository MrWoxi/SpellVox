using System.Collections.Generic;
using UnityEngine;

public class WandEffectDestroyed : WandEffect
{
    [SerializeField] GameObject prefabeFareBall;
    DataFireBall dataFireball;
    [SerializeField] float forwardOffset = 1f;

    List<FierBallEffect> AllFireball = new List<FierBallEffect>();
    public override void EffectLeft()
    {
        Ray ray = mainCamera.ScreenPointToRay(new Vector3(Screen.width / 2, Screen.height / 2, 0));

        Vector3 aimPoint = ray.origin + ray.direction * 100f;
        if (Physics.Raycast(ray, out RaycastHit hit, 100f))
            aimPoint = hit.point;


        Vector3 spawnPos = muzzle.position + muzzle.forward * forwardOffset;
        Vector3 shootDir = (aimPoint - spawnPos).normalized;

        GameObject fireBall = Instantiate(prefabeFareBall, spawnPos, Quaternion.LookRotation(shootDir));
        dataFireball = fireBall.GetComponent<DataFireBall>();
        AllFireball.Add(fireBall.GetComponent<FierBallEffect>());

        Vector3 direction = ray.direction.normalized;
        fireBall.GetComponent<Rigidbody>().linearVelocity = direction * dataFireball.Speed;
    }
    public override void EffectRight()
    {

        for (int i = 0; i < AllFireball.Count; i++)
        {
            if(AllFireball[i] != null)
            {
                AllFireball[i].ExplodeAndDestroy(AllFireball[i].transform.position, false);
            }
        }
        AllFireball.Clear();
    }
}
