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

    private void Awake()
    {
        dataFireBall = GetComponent<DataFireBall>();
        radius = dataFireBall.Radius;
        force = dataFireBall.Force;
    }

    public void CreateBoomParticle(Vector3 position, Vector3[] positionVoxels)
    {
        var shapeFire = ParticalFirePrefabe.shape;
        shapeFire.radius = radius;

        var shapeSmoke = ParticalSmokePrefabe.shape;
        shapeSmoke.radius = radius;

        var emissionModule = ParticalShardsPrefabe.emission;
        var bursts = new ParticleSystem.Burst[1];
        bursts[0] = new ParticleSystem.Burst(0f, positionVoxels.Length / 8);
        emissionModule.SetBursts(bursts);

        Instantiate(ParticalFirePrefabe, position, Quaternion.identity);
        Instantiate(ParticalSmokePrefabe, position, Quaternion.identity);
        Instantiate(ParticalShardsPrefabe, position, Quaternion.identity);
        Instantiate(SoundPrefabe, position, Quaternion.identity);

    }


}
