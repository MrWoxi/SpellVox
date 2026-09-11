using System;
using Unity.VisualScripting;
using UnityEngine;

public class Particalboom : MonoBehaviour
{
    public ParticleSystem ParticalFirePrefabe;
    public ParticleSystem ParticalSmokePrefabe;
    public ParticleSystem ParticalShardsPrefabe;

    public GameObject SoundPrefabe;
    private DataFireBall dataFireBall;

    private float radius;
    private float force;

    float defolt_radius = 10;

    float defolt_V;
    float defolt_S;

    float defolCountFireParticle = 5000;
    float defolCountSmokeParticle = 50;
    float defolCountShardsParticle = 400;


    private void Awake()
    {
        dataFireBall = GetComponent<DataFireBall>();
        radius = dataFireBall.Radius;
        force = dataFireBall.Force;
        defolt_V = 4f / 3f * Mathf.PI * Mathf.Pow(defolt_radius, 3);
        defolt_S = 4f * Mathf.PI * Mathf.Pow(defolt_radius, 2);
    }

    public void CreateBoomParticle(Vector3 position, bool IsShards)
    {
        float V = 4f/3f * Mathf.PI * Mathf.Pow(radius, 3);
        float S = 4f * Mathf.PI * Mathf.Pow(radius, 2);


        var Sound = Instantiate(SoundPrefabe, position, Quaternion.identity).GetComponent<AudioSource>();
        var ParticalFire = Instantiate(ParticalFirePrefabe, position, Quaternion.identity).GetComponent<ParticleSystem>();
        var ParticalSmoke = Instantiate(ParticalSmokePrefabe, position, Quaternion.identity).GetComponent<ParticleSystem>();
        var ParticalShards = Instantiate(ParticalShardsPrefabe, position, Quaternion.identity).GetComponent<ParticleSystem>();

        var shapeFire = ParticalFire.shape;
        shapeFire.radius = radius;

        var shapeSmoke = ParticalSmoke.shape;
        shapeSmoke.radius = radius;
        int countShardsPartcle = Convert.ToInt32(defolCountShardsParticle* (V/ defolt_V)) * Convert.ToInt32(IsShards);
        int countFirePartcle = Convert.ToInt32(defolCountFireParticle * (V / defolt_V));
        int countSmokeParticle = Convert.ToInt32(defolCountSmokeParticle * (S/ defolt_S));

        ParticalShards.Play();
        ParticalFire.Play();
        ParticalSmoke.Play();
        Sound.Play();


        ParticalShards.Emit(countShardsPartcle);
        ParticalFire.Emit(countFirePartcle);
        ParticalSmoke.Emit(countSmokeParticle);


    }


}
