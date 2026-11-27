using SpellVox.Combat;
using SpellVox.Enemies.Navigation;
using UnityEngine;

namespace SpellVox.Enemies
{
    // One encounter per scene. Supplies scene dependencies to placed and spawned prefabs.
    [DisallowMultipleComponent]
    public sealed class EnemyEncounter : MonoBehaviour
    {
        [SerializeField] private GameObject player;
        [SerializeField] private ChunkManager chunks;
        [SerializeField] private GameObject fireballPrefab;
        [SerializeField] private LayerMask worldMask = 1;
        public PlayerCombatTarget Target { get; private set; }
        public EnemyFactory Factory { get; private set; }
        public EnemyPathService Paths { get; private set; }
        public LayerMask WorldMask => worldMask;

        private static int activeEncounters;
        private static bool oldEnemySpellCollision, oldSpellCollision;
        private bool configured;

        private void Awake()
        {
            if (player == null || LayerMask.LayerToName(CombatLayers.Enemy) != "Enemy" ||
                LayerMask.LayerToName(CombatLayers.EnemySpell) != "EnemySpell")
            {
                Debug.LogError("Enemy encounter requires a player and the Enemy / EnemySpell layers.", this);
                enabled = false;
                return;
            }
            Target = player.GetComponent<PlayerCombatTarget>();
            if (Target == null) Target = player.AddComponent<PlayerCombatTarget>();
            Paths = gameObject.AddComponent<EnemyPathService>();
            Paths.Initialize(worldMask);
            var arrows = gameObject.AddComponent<EnemyProjectilePool>();
            Factory = new EnemyFactory(transform, Target, Paths, arrows, fireballPrefab, chunks, worldMask);
            // Collision settings are shared by additively loaded scenes.
            if (activeEncounters++ == 0)
            {
                oldEnemySpellCollision = Physics.GetIgnoreLayerCollision(CombatLayers.Enemy, CombatLayers.EnemySpell);
                oldSpellCollision = Physics.GetIgnoreLayerCollision(CombatLayers.EnemySpell, CombatLayers.EnemySpell);
                Physics.IgnoreLayerCollision(CombatLayers.Enemy, CombatLayers.EnemySpell, true);
                Physics.IgnoreLayerCollision(CombatLayers.EnemySpell, CombatLayers.EnemySpell, true);
            }
            configured = true;
        }

        private void Start()
        {
            foreach (GameObject root in gameObject.scene.GetRootGameObjects())
                foreach (EnemyAgent agent in root.GetComponentsInChildren<EnemyAgent>(true))
                    Factory.Bind(agent);
        }

        private void OnDestroy()
        {
            if (!configured || --activeEncounters != 0) return;
            Physics.IgnoreLayerCollision(CombatLayers.Enemy, CombatLayers.EnemySpell, oldEnemySpellCollision);
            Physics.IgnoreLayerCollision(CombatLayers.EnemySpell, CombatLayers.EnemySpell, oldSpellCollision);
        }
    }
}
