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

        public EnemyAgent Spawn(EnemyAgent prefab, Vector3 feet)
        {
            Vector3 facing = Vector3.ProjectOnPlane(target.AimPoint - feet, Vector3.up);
            Quaternion rotation = facing.sqrMagnitude > 0.001f ? Quaternion.LookRotation(facing) : Quaternion.identity;
            EnemyAgent agent = Object.Instantiate(prefab, feet, rotation, root);
            Bind(agent);
            enemies.Add(agent);
            return agent;
        }

        public void Bind(EnemyAgent agent)
        {
            if (agent.IsInitialized) return;
            if (agent.Definition == null)
            {
                Debug.LogError("Assign an enemy definition on the prefab.", agent);
                return;
            }
            IEnemyAttack attack = agent.Definition.kind switch
            {
                EnemyKind.Archer => arrowsAttack,
                EnemyKind.Mage => fireballAttack,
                _ => melee
            };
            agent.Initialize(target, paths, attack, mask);
        }

        public void Clear()
        {
            foreach (var enemy in enemies)
                if (enemy != null) Object.Destroy(enemy.gameObject);
            enemies.Clear();
        }
    }
}
