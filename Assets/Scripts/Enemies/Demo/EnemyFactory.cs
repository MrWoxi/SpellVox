using SpellVox.Combat;
using System.Collections.Generic;
using SpellVox.Enemies.Navigation;
using UnityEngine;

namespace SpellVox.Enemies
{
    public sealed class EnemyFactory
    {
        private readonly Transform root;
        private readonly PlayerCombatTarget target;
        private readonly EnemyPathService paths;
        private readonly IEnemyAttack melee, arrowsAttack, fireballAttack;
        private readonly int mask;
        private readonly Dictionary<EnemyDefinition, Material> materials = new Dictionary<EnemyDefinition, Material>();
        private readonly List<EnemyAgent> enemies = new List<EnemyAgent>();
        public int Count { get { enemies.RemoveAll(e => e == null); return enemies.Count; } }

        public EnemyFactory(Transform root, PlayerCombatTarget target, EnemyPathService paths,
            EnemyProjectilePool arrows, GameObject fireball, ChunkManager chunks, int mask)
        {
            this.root = root; this.target = target; this.paths = paths; this.mask = mask;
            melee = new MeleeEnemyAttack();
            arrowsAttack = new ArrowEnemyAttack(arrows);
            fireballAttack = new FireballEnemyAttack(fireball, chunks);
        }

        public EnemyAgent Spawn(EnemyDefinition settings, Vector3 feet)
        {
            var go = new GameObject(settings.kind.ToString());
            go.layer = CombatLayers.Enemy;
            go.transform.SetParent(root);
            go.transform.position = feet;
            Vector3 facing = target.AimPoint - feet; facing.y = 0;
            if (facing.sqrMagnitude > 0.001f) go.transform.rotation = Quaternion.LookRotation(facing);
            var motor = go.AddComponent<CharacterController>();
            motor.height = PhysicsNavigationWorld.Height;
            motor.radius = PhysicsNavigationWorld.Radius;
            motor.center = Vector3.up * (motor.height * 0.5f);
            motor.stepOffset = PhysicsNavigationWorld.StepHeight;
            motor.slopeLimit = 45;
            motor.skinWidth = 0.03f;
            motor.minMoveDistance = 0;
            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "Visual (replace with model)";
            body.layer = go.layer;
            body.transform.SetParent(go.transform, false);
            body.transform.localPosition = Vector3.up * 0.9f;
            body.transform.localScale = new Vector3(0.7f, 0.9f, 0.7f);
            var collider = body.GetComponent<Collider>(); collider.enabled = false; Object.Destroy(collider);
            if (!materials.TryGetValue(settings, out var material))
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                material.color = settings.color; materials.Add(settings, material);
            }
            body.GetComponent<Renderer>().sharedMaterial = material;
            var agent = go.AddComponent<EnemyAgent>();
            IEnemyAttack attack = settings.kind == EnemyKind.Swordsman ? melee :
                settings.kind == EnemyKind.Archer ? arrowsAttack : fireballAttack;
            agent.Initialize(settings, target, paths, attack, mask);
            enemies.Add(agent);
            return agent;
        }

        public void Clear()
        { foreach (var enemy in enemies) if (enemy != null) Object.Destroy(enemy.gameObject); enemies.Clear(); }

        public void Dispose()
        { foreach (var material in materials.Values) Object.Destroy(material); materials.Clear(); }
    }
}
