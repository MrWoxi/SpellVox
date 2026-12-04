using SpellVox.Combat;
using System;
using System.Collections.Generic;
using System.IO;
using SpellVox.Enemies;
using SpellVox.Enemies.Navigation;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

// No NUnit/runtime dependency. Also callable with -executeMethod EnemyChecks.Run.
public static class EnemyChecks
{
    private static int checks;
    private static readonly List<Object> temporary = new List<Object>();
    private const string Request = "Temp/EnemyVerification/run-checks.request";
    private const string Report = "Temp/EnemyVerification/checks.txt";

    [InitializeOnLoadMethod]
    private static void RunRequestedChecks()
    {
        EditorApplication.delayCall += RunIfRequested;
        EditorApplication.playModeStateChanged += state =>
        { if (state == PlayModeStateChange.EnteredEditMode) EditorApplication.delayCall += RunIfRequested; };
    }

    private static void RunIfRequested()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || !File.Exists(Request)) return;
        File.Delete(Request);
        Run();
    }

    [MenuItem("Tools/SpellVox/Run Enemy Checks")]
    public static void Run()
    {
        checks = 0;
        try
        {
            CheckPaths(); CheckPhysicsAndCombat(); CheckDefinitions(); CheckArrowBallistics(); CheckArrowLaunch();
            CheckJumps(); CheckDebrisGraph(); CheckCancellation();
            Directory.CreateDirectory("Temp/EnemyVerification");
            File.WriteAllText(Report, $"PASS: {checks} enemy checks\n");
            Debug.Log($"PASS: {checks} enemy checks (paths, dynamic obstacles, perception, factions, definitions).");
        }
        catch (Exception error)
        {
            Directory.CreateDirectory("Temp/EnemyVerification");
            File.WriteAllText(Report, "FAIL: " + error);
            Debug.LogException(error);
            throw;
        }
        finally
        {
            foreach (Object item in temporary) if (item != null) Object.DestroyImmediate(item);
            temporary.Clear(); Physics.SyncTransforms();
        }
    }

    private static void Check(bool condition, string message)
    { if (!condition) throw new Exception(message); checks++; }

    private sealed class Grid : INavigationWorld
    {
        public bool Wall, Sealed;
        public int Bound = 10;
        public bool TryGround(Vector3 near, float up, float down, out Vector3 feet)
        {
            feet = new Vector3(near.x, 0, near.z);
            int x = Mathf.RoundToInt(near.x / PathSearch.CellSize);
            int z = Mathf.RoundToInt(near.z / PathSearch.CellSize);
            return Mathf.Abs(x) <= Bound && Mathf.Abs(z) <= Bound &&
                !(Wall && x == 2 && (Sealed || Mathf.Abs(z) <= 2));
        }
        public bool CanTraverse(Vector3 from, Vector3 to) => true;
    }

    private static PathSearch Solve(INavigationWorld grid, Vector3 goal)
    {
        var search = new PathSearch(grid, Vector3.zero, goal, 0.25f);
        for (int i = 0; i < 2000 && search.Status == PathStatus.Searching; i++) search.Step();
        return search;
    }

    private static void CheckPaths()
    {
        var grid = new Grid();
        Vector3 goal = Vector3.right * (6 * PathSearch.CellSize);
        var open = Solve(grid, goal);
        Check(open.Status == PathStatus.Complete, "Open path must complete");
        var route = new List<Vector3>(); open.CopyPath(route);
        Check(route.Count > 1 && Vector3.Distance(route[route.Count - 1], goal) < 0.3f, "Path reaches goal");
        grid.Wall = true;
        var detour = Solve(grid, goal); detour.CopyPath(route);
        Check(detour.Status == PathStatus.Complete, "Must walk around obstacle");
        Check(route.Exists(p => Mathf.Abs(p.z) >= 3 * PathSearch.CellSize), "Must use actual detour");
        grid.Sealed = true;
        var closed = Solve(grid, goal); closed.CopyPath(route);
        Check(closed.Status == PathStatus.Unreachable, "Sealed target is unreachable");
        Check(route.Count == 0, "Unreachable route must not fall back through wall");
        grid.Wall = false;
        Check(Solve(grid, goal).Status == PathStatus.Complete, "New search sees removed wall");
        closed.Reset(Vector3.zero, goal, 0.25f);
        for (int i = 0; i < 2000 && closed.Status == PathStatus.Searching; i++) closed.Step();
        Check(closed.Status == PathStatus.Complete, "Reused search clears old blocked nodes");
        grid.Bound = 100;
        Check(Solve(grid, Vector3.right * 1000).Status == PathStatus.BudgetExceeded,
            "Distant query must respect node budget");
    }

    private static GameObject Box(Vector3 position, Vector3 scale)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.hideFlags = HideFlags.HideAndDontSave;
        go.transform.position = position; go.transform.localScale = scale;
        temporary.Add(go); return go;
    }

    private static void CheckPhysicsAndCombat()
    {
        Vector3 origin = new Vector3(10000, 10000, 10000);
        var floor = Box(origin + new Vector3(0, -0.5f, 4), new Vector3(12, 1, 16));
        var wall = Box(origin + new Vector3(0, 2, 4), new Vector3(5, 4, 1));
        var observer = new GameObject("Enemy check observer") { hideFlags = HideFlags.HideAndDontSave };
        temporary.Add(observer); observer.transform.position = origin;
        var player = new GameObject("Enemy check target") { hideFlags = HideFlags.HideAndDontSave, layer = 11 };
        temporary.Add(player); player.transform.position = origin + Vector3.forward * 8;
        var collider = player.AddComponent<CapsuleCollider>(); collider.height = 1.8f; collider.center = Vector3.up * 0.9f;
        var target = player.AddComponent<PlayerCombatTarget>();
        // Awake is not run for ordinary edit-mode components; simulate its initialization explicitly.
        player.SendMessage("Awake", SendMessageOptions.DontRequireReceiver);
        var definition = ScriptableObject.CreateInstance<EnemyDefinition>(); temporary.Add(definition);
        definition.senseRange = 2;
        var perception = new EnemyPerception(definition, 1);
        Physics.SyncTransforms();
        Check(!perception.Observe(observer.transform, origin + Vector3.up * 1.4f, target), "Wall blocks primary vision");
        definition.senseRange = 10;
        Check(perception.Observe(observer.transform, origin + Vector3.up * 1.4f, target), "Inner sense detects through wall");
        Check(perception.HasMemory, "Observed target is remembered");
        definition.senseRange = 2; wall.SetActive(false); Physics.SyncTransforms();
        Check(perception.Observe(observer.transform, origin + Vector3.up * 1.4f, target), "Unblocked target is visible");
        observer.transform.rotation = Quaternion.Euler(0, 180, 0);
        Check(!perception.Observe(observer.transform, origin + Vector3.up * 1.4f, target), "Primary vision respects view angle");

        var navigation = new PhysicsNavigationWorld(1);
        Check(navigation.TryGround(origin, 1, 2, out var feet), "Supported capsule fits");
        Check(!navigation.TryGround(origin + Vector3.right * 20, 1, 2, out _), "No standing in empty air");
        wall.SetActive(true); Physics.SyncTransforms();
        Check(!navigation.CanTraverse(feet, origin + Vector3.forward * 8 + Vector3.up * 0.06f), "Capsule cannot pass wall");

        var health = observer.AddComponent<EnemyHealth>(); health.Initialize(3);
        health.TakeDamage(new DamageInfo(1, Faction.Enemy, origin));
        Check(health.Current == 3, "Friendly damage ignored");
        health.TakeDamage(new DamageInfo(1, Faction.Player, origin));
        Check(health.Current == 2, "Player can damage enemies");
        target.TakeDamage(new DamageInfo(1, Faction.Player, origin));
        Check(target.HitCount == 0, "Player spell is not an enemy hit");
        target.TakeDamage(new DamageInfo(1, Faction.Enemy, origin));
        Check(target.HitCount == 1, "Enemy hit reported without player HP");
    }

    private static void CheckDefinitions()
    {
        foreach (string name in new[] { "Swordsman", "Archer", "Mage" })
        {
            var prefab = Prefab(name);
            Check(prefab != null && prefab.Definition == Definition(name), name + " prefab links to its moved definition");
            var controller = prefab.GetComponent<CharacterController>();
            Check(controller != null && Mathf.Approximately(controller.height, 1.8f) &&
                prefab.GetComponent<EnemyHealth>() != null, name + " prefab has configured runtime components");
            var visual = prefab.GetComponentInChildren<MeshRenderer>();
            Check(visual != null && visual.sharedMaterial != null && visual.GetComponent<MeshFilter>().sharedMesh != null,
                name + " visual has a mesh and material");
            var motion = prefab.GetComponentInChildren<EnemyWeaponMotion>();
            var weaponMesh = motion != null ? motion.GetComponentInChildren<MeshFilter>() : null;
            Check(weaponMesh != null && weaponMesh.sharedMesh != null && motion.GetComponentInChildren<Collider>() == null,
                name + " has an animated weapon mesh without a collider");
        }
        var arrow = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/Arrow.prefab");
        Check(arrow != null && Prefab("Archer").ArrowPrefab == arrow.GetComponent<EnemyArrow>(), "Archer links to arrow prefab");
        Check(arrow.GetComponentInChildren<MeshFilter>().sharedMesh != null, "Arrow prefab has a render mesh");
        var archer = Definition("Archer");
        var mage = Definition("Mage");
        Check(Mathf.Approximately(archer.attackRange / mage.attackRange, 1.5f), "Mage range is 1.5x shorter");
        Check(Mathf.Approximately(mage.attackInterval / archer.attackInterval, 3), "Mage fires 3x slower");
        var fireball = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Spells/FireBall.prefab");
        Check(fireball != null && fireball.GetComponent<ExplosionDestroyed>() != null, "Mage reuses player destructive spell");
        Check(mage.destructionRadius < fireball.GetComponent<FireBallData>().Radius, "Mage spell is weaker");
        // Current voxel deletion measures distance to block origins rather than their AABBs.
        // Even a weak blast must reach a block when the spell hits ANY face of it.
        float spellRadius = fireball.GetComponent<SphereCollider>().radius * fireball.transform.localScale.x;
        foreach (Vector3 normal in new[] { Vector3.right, Vector3.left, Vector3.up,
            Vector3.down, Vector3.forward, Vector3.back })
        {
            Vector3 centerAtImpact = Vector3.one * 0.5f + normal * (0.5f + spellRadius);
            Check(IntersectionFigure.IsIntersectionShereAndBlock(Vector3Int.zero,
                centerAtImpact, mage.destructionRadius), "Mage blast must reach contacted voxel face");
        }
    }

    private static EnemyDefinition Definition(string name) => AssetDatabase.LoadAssetAtPath<EnemyDefinition>(
        "Assets/ScriptableObjects/Enemy/" + name + ".asset");

    private static EnemyAgent Prefab(string name) => AssetDatabase.LoadAssetAtPath<GameObject>(
        "Assets/Prefabs/Enemies/" + name + ".prefab")?.GetComponent<EnemyAgent>();

    private static void CheckArrowBallistics()
    {
        var archer = Definition("Archer");
        Vector3 gravity = Vector3.down * 9.81f;
        Vector3 displacement = new Vector3(archer.attackRange - 0.5f, 2, 0);
        Check(ArrowBallistics.TrySolve(displacement, gravity, archer.projectileSpeed, out var velocity, out float time),
            "Archer can reach a slightly elevated target near attack range");
        Check(velocity.y / velocity.x > displacement.y / displacement.x, "Aim compensates for gravity");
        Check(Vector3.Distance(velocity * time + gravity * (0.5f * time * time), displacement) < 0.001f &&
            Mathf.Abs(velocity.magnitude - archer.projectileSpeed) < 0.001f, "Arc reaches the target at configured speed");
        Check(!ArrowBallistics.TrySolve(Vector3.right * archer.visionRange, gravity,
            archer.projectileSpeed, out _, out _), "Sight alone does not extend arrow range");
        Check(!ArrowBallistics.TrySolve(new Vector3(12, 20, 0), gravity,
            archer.projectileSpeed, out _, out _), "Physically unreachable height is rejected");
        Vector3 spread = ArrowBallistics.ApplySpread(velocity, Vector2.right, archer.arrowSpreadDegrees);
        Check(Mathf.Abs(Vector3.Angle(velocity, spread) - archer.arrowSpreadDegrees) < 0.01f &&
            Mathf.Abs(spread.magnitude - velocity.magnitude) < 0.001f, "Spread changes angle while preserving speed");
    }

    private static void CheckArrowLaunch()
    {
        var host = new GameObject("Arrow launch check") { hideFlags = HideFlags.HideAndDontSave };
        temporary.Add(host);
        var archer = Object.Instantiate(Prefab("Archer"), host.transform);
        archer.transform.SetPositionAndRotation(new Vector3(10000, 10000, 10000), Quaternion.Euler(0, 60, 0));
        var target = new GameObject("Arrow launch target").AddComponent<PlayerCombatTarget>();
        target.transform.SetParent(host.transform);
        target.transform.position = archer.Eye + archer.transform.forward * 8;
        var motion = archer.GetComponentInChildren<EnemyWeaponMotion>();
        var launchPoint = motion.transform.Find("Bow_01/ArrowLaunchPoint");
        Check(launchPoint != null && archer.transform.InverseTransformPoint(launchPoint.position).x > 0.3f,
            "Arrow launch point is on the bow at the archer's right side");
        motion.SendMessage("Awake");
        motion.Play();
        motion.ApplyReleasePose();
        var attack = new ArrowEnemyAttack(host.AddComponent<EnemyProjectilePool>());
        Check(attack.TryAttack(archer, target), "Archer fires from the release pose");
        var arrow = host.GetComponentInChildren<EnemyArrow>();
        Check(arrow != null && Vector3.Distance(arrow.transform.position, launchPoint.position) < 0.01f,
            "Arrow starts at the animated bow launch point");
    }

    private static void CheckJumps()
    {
        Vector3 origin = new Vector3(10100, 10000, 10000);
        Box(origin + new Vector3(-2.5f, -0.5f, 0), new Vector3(4, 1, 6));
        Box(origin + new Vector3(2.5f, -0.5f, 0), new Vector3(4, 1, 6));
        Physics.SyncTransforms();
        var world = new PhysicsNavigationWorld(1);
        Vector3 start = origin + new Vector3(-1.25f, 0.06f, 0);
        Vector3 end = origin + new Vector3(1.25f, 0.06f, 0);
        Check(!world.CanTraverse(start, end), "Gap cannot be labelled a walking edge");
        Check(world.TryJump(start, end, 1.6f, 3.5f, 3.5f, out var arc), "Jump crosses a supported gap");
        Check(Vector3.Distance(arc.PositionAt(arc.Duration), end) < 0.01f, "Ballistic jump lands on target");
        Check(!world.TryJump(start, end + Vector3.right * 3, 1.6f, 3.5f, 3.5f, out _), "Reject excessive jump distance");
        Check(!world.TryJump(start, end + Vector3.up * 2, 1.6f, 3.5f, 3.5f, out _), "Reject excessive jump height");
        var ceiling = Box(origin + new Vector3(0, 2.4f, 0), new Vector3(4, 0.3f, 6));
        Physics.SyncTransforms();
        Check(!world.TryJump(start, end, 1.6f, 3.5f, 3.5f, out _), "Low ceiling blocks jump arc");
        ceiling.SetActive(false); Physics.SyncTransforms();
        var search = new PathSearch(world, origin + Vector3.left * 2.5f,
            origin + Vector3.right * 2.5f, 0.3f, 1.6f, 3.5f, 3.5f);
        for (int i = 0; i < 1000 && search.Status == PathStatus.Searching; i++) search.Step();
        var route = new List<NavigationWaypoint>(); search.CopyRoute(route);
        Check(search.Status == PathStatus.Complete && route.Exists(p => p.RequiresJump), "A* includes a jump across gap");
    }

    private static void CheckDebrisGraph()
    {
        string graph = File.ReadAllText("Assets/VFX/BlockParticle.vfx");
        string block = System.Text.RegularExpressions.Regex.Match(graph,
            @"(?ms)^--- !u!114 &8926484042661616206\r?\n.*?(?=^---|\z)").Value;
        Check(block.Contains("m_SerializableObject: True"), "Player debris collection must be enabled");
        Check(graph.Contains("\"size\":{\"x\":1.2,\"y\":2.0,\"z\":1.2}"), "Collection volume matches player rather than a 10m box");
    }

    private static void CheckCancellation()
    {
        var host = new GameObject("Path cancellation check") { hideFlags = HideFlags.HideAndDontSave };
        temporary.Add(host);
        var service = host.AddComponent<EnemyPathService>(); service.Initialize(1);
        var actor = Object.Instantiate(Prefab("Swordsman").gameObject);
        actor.hideFlags = HideFlags.HideAndDontSave;
        temporary.Add(actor);
        var agent = actor.GetComponent<EnemyAgent>();
        agent.Initialize(null, service, new MeleeEnemyAttack(), 1);
        service.Request(agent); service.Request(agent);
        Check(service.PendingRequests == 1, "One queued request per enemy");
        agent.enabled = false;
        // Ordinary edit-mode components do not receive runtime lifecycle callbacks.
        actor.SendMessage("OnDisable", SendMessageOptions.DontRequireReceiver);
        Check(service.PendingRequests == 0, "Disabling enemy cancels queued request");
        agent.enabled = true; service.Request(agent);
        Check(service.PendingRequests == 1, "Re-enabled enemy can request a path");
        service.Cancel(agent);
        Check(service.PendingRequests == 0, "Explicit cancellation removes queue entry");
    }
}
