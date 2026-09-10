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


    private void Awake()
    {
        dataFireBall = GetComponent<DataFireBall>();
        radius = dataFireBall.Radius;
        force = dataFireBall.Force;
        defolt_V = 4 / 3 * Mathf.PI * Mathf.Pow(radius, 3);
        defolt_S = 4 * Mathf.PI * Mathf.Pow(radius, 2);
    }

    public void CreateBoomParticle(Vector3 position, int countShards)
    {
        float V = 4/3 * Mathf.PI * Mathf.Pow(radius, 3);
        float S = 4 * Mathf.PI * Mathf.Pow(radius, 2);


        var shapeFire = ParticalFirePrefabe.shape;
        shapeFire.radius = radius;

        var shapeSmoke = ParticalSmokePrefabe.shape;
        shapeSmoke.radius = radius;


        Instantiate(SoundPrefabe, position, Quaternion.identity);
        Instantiate(ParticalFirePrefabe, position, Quaternion.identity);
        Instantiate(ParticalSmokePrefabe, position, Quaternion.identity);

        var Shard = Instantiate(ParticalShardsPrefabe, position, Quaternion.identity);
        Shard.GetComponent<ParticleSystem>().Emit(countShards);

    }


}
