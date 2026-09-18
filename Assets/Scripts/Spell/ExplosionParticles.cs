using System;
using UnityEngine;

public class ExplosionParticles : MonoBehaviour
{
    public ParticleSystem ParticleFirePrefab;
    public ParticleSystem ParticleSmokePrefab;
    public ParticleSystem ParticleShardsPrefab;

    public GameObject SoundPrefab;

    // Эталонный взрыв: количество частиц масштабируется от его объёма и площади
    const float DefaultRadius = 10f;
    const float DefaultFireParticleCount = 0;//5000f;
    const float DefaultSmokeParticleCount = 0;//50f;
    const float DefaultShardsParticleCount = 0;//400f;

    private FireBallData fireBallData;

    private float radius;
    private float defaultVolume;
    private float defaultSurfaceArea;

    private void Awake()
    {
        fireBallData = GetComponent<FireBallData>();
        radius = fireBallData.Radius;
        defaultVolume = 4f / 3f * Mathf.PI * Mathf.Pow(DefaultRadius, 3);
        defaultSurfaceArea = 4f * Mathf.PI * Mathf.Pow(DefaultRadius, 2);
    }

    public void CreateBoomParticle(Vector3 position, bool emitShards)
    {
        float volume = 4f / 3f * Mathf.PI * Mathf.Pow(radius, 3);
        float surfaceArea = 4f * Mathf.PI * Mathf.Pow(radius, 2);

        var sound = Instantiate(SoundPrefab, position, Quaternion.identity).GetComponent<AudioSource>();
        var fireParticles = Instantiate(ParticleFirePrefab, position, Quaternion.identity).GetComponent<ParticleSystem>();
        var smokeParticles = Instantiate(ParticleSmokePrefab, position, Quaternion.identity).GetComponent<ParticleSystem>();
        var shardsParticles = Instantiate(ParticleShardsPrefab, position, Quaternion.identity).GetComponent<ParticleSystem>();

        var shapeFire = fireParticles.shape;
        shapeFire.radius = radius;

        var shapeSmoke = smokeParticles.shape;
        shapeSmoke.radius = radius;

        int shardsCount = Convert.ToInt32(DefaultShardsParticleCount * (volume / defaultVolume)) * Convert.ToInt32(emitShards);
        int fireCount = Convert.ToInt32(DefaultFireParticleCount * (volume / defaultVolume));
        int smokeCount = Convert.ToInt32(DefaultSmokeParticleCount * (surfaceArea / defaultSurfaceArea));

        shardsParticles.Play();
        fireParticles.Play();
        smokeParticles.Play();
        sound.Play();

        shardsParticles.Emit(shardsCount);
        fireParticles.Emit(fireCount);
        smokeParticles.Emit(smokeCount);
    }
}
