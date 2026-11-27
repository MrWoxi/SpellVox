using SpellVox.Combat;
using System;
using System.IO;
using SpellVox.Enemies;
using SpellVox.Enemies.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.VFX;
using Object = UnityEngine.Object;

// Opt-in integration test: real FixedUpdate, CharacterController, projectiles and collisions.
[InitializeOnLoad]
public static class EnemyPlayChecks
{
    private const string Key = "SpellVox.EnemyPlayChecks";
    private const string Request = "Temp/EnemyVerification/run-play-check.request";
    private const string Report = "Temp/EnemyVerification/play-checks.txt";
    private static EnemyAgent sword, archer, mage, jumper;
    private static PlayerCombatTarget target;
    private static EnemyFactory factory;
    private static EnemyFactory jumpFactory;
    private static VisualEffect debrisInside, debrisOutside;
    private static GraphicsBuffer debrisPositions, debrisColors;
    private static bool debrisControlAlive, debrisCollected;
    private static bool swordAttacked, archerAttacked, mageAttacked, detoured;
    private static bool jumped, crossedGap, jumperAttacked;
    private static EnemyAgent placedArcher;
    private static PlayerCombatTarget arrowTarget;
    private static EnemyArrow firedArrow;
    private static float arrowStartHeight;
    private static bool arrowRose, arrowPassedApex;
    private static float started;
    private static bool oldIgnore;

    static EnemyPlayChecks()
    {
        EditorApplication.playModeStateChanged += Changed;
        EditorApplication.delayCall += () =>
        {
            if (!File.Exists(Request) || EditorApplication.isPlayingOrWillChangePlaymode) return;
            File.Delete(Request); Run();
        };
    }

    [MenuItem("Tools/SpellVox/Run Enemy Play Check")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        var scene = SceneManager.GetActiveScene();
        if (SceneManager.sceneCount != 1 || scene.isDirty || string.IsNullOrEmpty(scene.path))
            throw new InvalidOperationException("Run play checks from one saved, unchanged scene.");
        SessionState.SetString(Key + ".scene", scene.path);
        // Use an empty scene, so the existing asynchronous terrain generator never starts.
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        SessionState.SetBool(Key, true);
        EditorApplication.EnterPlaymode();
    }

    private static void Changed(PlayModeStateChange state)
    {
        if (!SessionState.GetBool(Key, false)) return;
        if (state == PlayModeStateChange.EnteredPlayMode)
        {
            try { Setup(); EditorApplication.update += Tick; }
            catch (Exception e) { Finish("FAIL: " + e); }
        }
        if (state == PlayModeStateChange.ExitingPlayMode)
        {
            EditorApplication.update -= Tick;
            Physics.IgnoreLayerCollision(CombatLayers.Enemy, CombatLayers.EnemySpell, oldIgnore);
            debrisPositions?.Release(); debrisColors?.Release();
        }
        if (state == PlayModeStateChange.EnteredEditMode)
        {
            SessionState.SetBool(Key, false);
            string scenePath = SessionState.GetString(Key + ".scene", "");
            if (!string.IsNullOrEmpty(scenePath)) EditorSceneManager.OpenScene(scenePath);
        }
    }

    private static void Setup()
    {
        swordAttacked = archerAttacked = mageAttacked = detoured = false;
        jumped = crossedGap = jumperAttacked = false;
        var rootObject = new GameObject("Enemy integration fixture");
        Vector3 origin = new Vector3(10000, 10000, 10000);
        var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        floor.transform.position = origin + Vector3.down * 0.5f;
        floor.transform.localScale = new Vector3(60, 1, 60);
        var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
        wall.transform.position = origin + new Vector3(-3, 2, -2.5f);
        wall.transform.localScale = new Vector3(5, 4, 1);
        var player = new GameObject("Test player") { layer = 11 };
        player.transform.position = origin;
        var collider = player.AddComponent<CapsuleCollider>();
        collider.height = 1.8f; collider.center = Vector3.up * 0.9f;
        target = player.AddComponent<PlayerCombatTarget>();
        var paths = rootObject.AddComponent<EnemyPathService>(); paths.Initialize(1);
        var arrows = rootObject.AddComponent<EnemyProjectilePool>();
        var fireball = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Spells/FireBall.prefab");
        factory = new EnemyFactory(rootObject.transform, target, paths, arrows, fireball, null, 1);
        EnemyAgent Prefab(string name) => AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/Prefabs/Enemies/" + name + ".prefab").GetComponent<EnemyAgent>();
        oldIgnore = Physics.GetIgnoreLayerCollision(CombatLayers.Enemy, CombatLayers.EnemySpell);
        Physics.IgnoreLayerCollision(CombatLayers.Enemy, CombatLayers.EnemySpell, true);
        Physics.SyncTransforms();
        sword = factory.Spawn(Prefab("Swordsman"), origin + new Vector3(-1, 0.06f, -4));
        archer = factory.Spawn(Prefab("Archer"), origin + new Vector3(9, 0.06f, -10));
        mage = factory.Spawn(Prefab("Mage"), origin + new Vector3(6, 0.06f, -10));
        Vector3 jumpOrigin = origin + new Vector3(20, 4, 0);
        foreach (float side in new[] { -2.5f, 2.5f })
        {
            var platform = GameObject.CreatePrimitive(PrimitiveType.Cube);
            platform.transform.position = jumpOrigin + new Vector3(side, side > 0 ? 0.5f : -0.5f, 0);
            platform.transform.localScale = new Vector3(4, 1, 6);
        }
        var jumpTargetObject = new GameObject("Target across gap") { layer = 11 };
        jumpTargetObject.transform.position = jumpOrigin + Vector3.right * 3.5f + Vector3.up;
        var jumpCollider = jumpTargetObject.AddComponent<CapsuleCollider>();
        jumpCollider.height = 1.8f; jumpCollider.center = Vector3.up * 0.9f;
        var jumpTarget = jumpTargetObject.AddComponent<PlayerCombatTarget>();
        jumpFactory = new EnemyFactory(rootObject.transform, jumpTarget, paths, arrows, fireball, null, 1);
        jumper = jumpFactory.Spawn(Prefab("Swordsman"), jumpOrigin + new Vector3(-2.5f, 0.06f, 0));
        Physics.SyncTransforms();
        SetupDebris();
        SetupArrowCheck(origin + Vector3.right * 80);
        started = Time.time;
    }

    private static void SetupArrowCheck(Vector3 origin)
    {
        var host = new GameObject("Prefab placement fixture");
        host.SetActive(false);
        var victim = new GameObject("Elevated arrow target") { layer = 11 };
        victim.transform.position = origin + new Vector3(23, 2, 0);
        var collider = victim.AddComponent<CapsuleCollider>();
        collider.height = 1.8f;
        collider.center = Vector3.up * 0.9f;
        arrowTarget = victim.AddComponent<PlayerCombatTarget>();

        var encounter = host.AddComponent<EnemyEncounter>();
        var settings = new SerializedObject(encounter);
        settings.FindProperty("player").objectReferenceValue = victim;
        settings.ApplyModifiedPropertiesWithoutUndo();
        // This instance is placed outside the spawner and starts facing away from the target.
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/Archer.prefab");
        placedArcher = Object.Instantiate(prefab, origin, Quaternion.LookRotation(Vector3.left)).GetComponent<EnemyAgent>();
        host.SetActive(true);
        arrowStartHeight = placedArcher.Eye.y;
        Vector3 gravity = Physics.gravity;
        if (!ArrowBallistics.TrySolve(arrowTarget.AimPoint - placedArcher.Eye, gravity,
            placedArcher.Definition.projectileSpeed, out var velocity, out float time))
            throw new InvalidOperationException("Elevated arrow fixture must be reachable.");

        var arrows = host.GetComponent<EnemyProjectilePool>();
        arrows.Fire(placedArcher.ArrowPrefab, placedArcher.Eye, velocity, gravity, time + 0.5f, 1, arrowTarget, 1);
        firedArrow = host.GetComponentInChildren<EnemyArrow>();
        arrowRose = arrowPassedApex = false;
        Physics.SyncTransforms();
    }

    private static void SetupDebris()
    {
        var cameraObject = new GameObject("Debris verification camera");
        var camera = cameraObject.AddComponent<Camera>();
        camera.transform.position = new Vector3(0, 2, -6); camera.transform.LookAt(Vector3.zero);
        cameraObject.AddComponent<AudioListener>();
        debrisPositions = new GraphicsBuffer(GraphicsBuffer.Target.Structured, 1, sizeof(float) * 3);
        debrisColors = new GraphicsBuffer(GraphicsBuffer.Target.Structured, 1, sizeof(float) * 4);
        debrisPositions.SetData(new[] { Vector3.zero });
        debrisColors.SetData(new[] { Vector4.one });
        VisualEffect Create(string name, Vector3 playerPosition)
        {
            var effect = new GameObject(name).AddComponent<VisualEffect>();
            effect.visualEffectAsset = AssetDatabase.LoadAssetAtPath<VisualEffectAsset>("Assets/VFX/BlockParticle.vfx");
            effect.SetGraphicsBuffer("PositionBuffer", debrisPositions);
            effect.SetGraphicsBuffer("ColorBuffer", debrisColors);
            effect.SetInt("SpawnCount", 1); effect.SetFloat("Forse", 0); effect.SetFloat("Radius", 1);
            effect.SetFloat("k_Forse", 0); effect.SetFloat("SpeedToTarget", 0);
            effect.SetVector3("PointExplosion", Vector3.down);
            effect.SetVector3("PositionPlayer", playerPosition);
            effect.SendEvent("OnPlay");
            return effect;
        }
        debrisInside = Create("Debris inside collection box", Vector3.zero);
        debrisOutside = Create("Control debris outside collection box", Vector3.right * 100);
        debrisControlAlive = debrisCollected = false;
    }

    private static void Tick()
    {
        if (!EditorApplication.isPlaying || target == null) return;
        try
        {
            swordAttacked |= sword.LastAttackSucceeded;
            archerAttacked |= archer.LastAttackSucceeded;
            mageAttacked |= mage.LastAttackSucceeded;
            jumped |= jumper.IsJumping;
            crossedGap |= jumper.transform.position.x > 10020.5f && jumper.transform.position.y > 10004.8f;
            jumperAttacked |= jumper.LastAttackSucceeded;
            if (firedArrow != null && firedArrow.gameObject.activeSelf)
            {
                arrowRose |= firedArrow.transform.position.y > arrowStartHeight + 2;
                arrowPassedApex |= arrowRose && firedArrow.transform.forward.y < 0;
            }
            if (Time.time - started < 3) debrisControlAlive |= debrisOutside.aliveParticleCount > 0;
            else debrisCollected = debrisControlAlive && debrisInside.aliveParticleCount == 0;
            detoured |= sword.transform.position.x < 9994 || sword.transform.position.x > 9999.7f;
            if (Time.time - started < 14) return;
            bool alliesHealthy = sword.GetComponent<EnemyHealth>().Current == 3 &&
                archer.GetComponent<EnemyHealth>().Current == 3 && mage.GetComponent<EnemyHealth>().Current == 3;
            string result = $"sword={swordAttacked}, archer={archerAttacked}, mage={mageAttacked}, " +
                $"detour={detoured}, hits={target.HitCount}, alliesHealthy={alliesHealthy}, " +
                $"jumped={jumped}, crossedGap={crossedGap}, jumperAttacked={jumperAttacked}, debrisCollected={debrisCollected}";
            result += $", placedArcherBound={placedArcher.IsInitialized}, arrowArc={arrowPassedApex}, arrowHit={arrowTarget.HitCount > 0}";
            Finish((swordAttacked && archerAttacked && mageAttacked && detoured &&
                target.HitCount >= 3 && alliesHealthy && jumped && crossedGap && jumperAttacked && debrisCollected &&
                placedArcher.IsInitialized && arrowPassedApex && arrowTarget.HitCount > 0 ? "PASS: " : "FAIL: ") + result);
        }
        catch (Exception e) { Finish("FAIL: " + e); }
    }

    private static void Finish(string report)
    {
        Directory.CreateDirectory("Temp/EnemyVerification");
        File.WriteAllText(Report, report);
        Debug.Log(report);
        EditorApplication.update -= Tick;
        EditorApplication.ExitPlaymode();
    }
}
