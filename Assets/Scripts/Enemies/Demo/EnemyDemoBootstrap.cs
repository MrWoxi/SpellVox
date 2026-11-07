using SpellVox.Combat;
using SpellVox.Enemies.Navigation;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SpellVox.Enemies
{
    // Explicitly installed in SampleScene. No global auto-spawn or scene-name hooks.
    public sealed class EnemyDemoBootstrap : MonoBehaviour
    {
        private const int EnemyLayer = CombatLayers.Enemy;
        private const int EnemySpellLayer = CombatLayers.EnemySpell;
        [SerializeField] private PlayerController player;
        [SerializeField] private ChunkManager chunks;
        [SerializeField] private GameObject playerFireballPrefab;
        [SerializeField] private EnemyDefinition swordsman, archer, mage;
        [SerializeField] private LayerMask worldMask = 1; // Existing terrain/obstacles use Default.
        [SerializeField, Min(1)] private int maximumEnemies = 32;
        private EnemyFactory factory;
        private EnemyPathService paths;
        private PlayerCombatTarget target;
        private PlayerWandInput wand;
        private Rigidbody playerBody;
        private bool panelOpen, playerWasEnabled, wandWasEnabled;
        private bool previousEnemySpellCollision, previousSpellCollision;
        private bool collisionRulesApplied;
        private string message = "";

        private void Start()
        {
            if (LayerMask.LayerToName(EnemyLayer) != "Enemy" || LayerMask.LayerToName(EnemySpellLayer) != "EnemySpell")
            { Debug.LogError("Enemy demo: reserve layers 12=Enemy and 13=EnemySpell before enabling the demo.", this); enabled = false; return; }
            if (player == null || swordsman == null || archer == null || mage == null)
            { Debug.LogError("Enemy demo: assign player and three definitions.", this); enabled = false; return; }
            target = player.GetComponent<PlayerCombatTarget>();
            if (target == null) target = player.gameObject.AddComponent<PlayerCombatTarget>();
            wand = player.GetComponent<PlayerWandInput>();
            playerBody = player.GetComponent<Rigidbody>();
            paths = gameObject.AddComponent<EnemyPathService>(); paths.Initialize(worldMask);
            var arrows = gameObject.AddComponent<EnemyProjectilePool>();
            factory = new EnemyFactory(transform, target, paths, arrows, playerFireballPrefab, chunks, worldMask);
            previousEnemySpellCollision = Physics.GetIgnoreLayerCollision(EnemyLayer, EnemySpellLayer);
            previousSpellCollision = Physics.GetIgnoreLayerCollision(EnemySpellLayer, EnemySpellLayer);
            Physics.IgnoreLayerCollision(EnemyLayer, EnemySpellLayer, true);
            Physics.IgnoreLayerCollision(EnemySpellLayer, EnemySpellLayer, true);
            collisionRulesApplied = true;
        }

        private void Update()
        {
            if (factory == null || Keyboard.current == null) return;
            if (Keyboard.current.f1Key.wasPressedThisFrame) SetPanel(!panelOpen);
            if (!panelOpen)
            {
                if (Keyboard.current.digit1Key.wasPressedThisFrame) Spawn(swordsman);
                if (Keyboard.current.digit2Key.wasPressedThisFrame) Spawn(archer);
                if (Keyboard.current.digit3Key.wasPressedThisFrame) Spawn(mage);
            }
        }

        private void SetPanel(bool open)
        {
            panelOpen = open;
            if (open)
            {
                playerWasEnabled = player.enabled;
                wandWasEnabled = wand != null && wand.enabled;
                player.enabled = false;
                if (wand != null) wand.enabled = false;
                if (playerBody != null) playerBody.linearVelocity = Vector3.zero;
            }
            else
            {
                player.enabled = playerWasEnabled;
                if (wand != null) wand.enabled = wandWasEnabled;
            }
            Cursor.lockState = open ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = open;
        }

        private void Spawn(EnemyDefinition definition)
        {
            if (factory.Count >= maximumEnemies) { message = "Enemy limit reached."; return; }
            Vector3 forward = player.transform.forward; forward.y = 0; forward.Normalize();
            // Search several nearby supports rather than spawning inside a wall or mid-air.
            for (int row = 0; row < 4; row++)
            for (int column = 0; column < 5; column++)
            {
                int side = column == 0 ? 0 : (column + 1) / 2 * (column % 2 == 1 ? 1 : -1);
                Vector3 near = target.Feet + forward * (7 + row * 1.5f) + player.transform.right * (side * 1.5f);
                if (Physics.Linecast(target.AimPoint, near + Vector3.up, worldMask,
                    QueryTriggerInteraction.Ignore)) continue;
                if (!paths.World.TryGround(near, 2, 12, out var feet)) continue;
                if (Physics.CheckCapsule(feet + Vector3.up * 0.35f, feet + Vector3.up * 1.45f,
                    0.45f, (1 << EnemyLayer) | (1 << player.gameObject.layer), QueryTriggerInteraction.Ignore)) continue;
                factory.Spawn(definition, feet); message = "Spawned: " + definition.kind; return;
            }
            message = "No safe ground ahead. Move to an open area and try again.";
        }

        private void OnGUI()
        {
            if (factory == null) return;
            GUI.Box(new Rect(12, 12, 450, panelOpen ? 265 : 90), "Enemy test controls");
            GUILayout.BeginArea(new Rect(24, 38, 425, panelOpen ? 230 : 64));
            GUILayout.Label("F1: spawn panel / mouse    |    1: swordsman  2: archer  3: mage");
            GUILayout.Label($"Enemies: {factory.Count}/{maximumEnemies}   Player hits: {target.HitCount} (no HP)");
            if (Time.time - target.LastHitTime < 0.4f) GUILayout.Label("HIT!");
            if (panelOpen)
            {
                if (GUILayout.Button("Spawn swordsman (red)")) Spawn(swordsman);
                if (GUILayout.Button("Spawn archer (green)")) Spawn(archer);
                if (GUILayout.Button("Spawn mage (purple)")) Spawn(mage);
                if (GUILayout.Button("Remove enemies")) factory.Clear();
                GUILayout.Label(message);
                GUILayout.Label("F1: return to game. AI continues while this panel is open.");
            }
            GUILayout.EndArea();
        }

        private void OnDisable()
        { if (panelOpen && player != null) SetPanel(false); }

        private void OnDestroy()
        {
            factory?.Dispose();
            if (!collisionRulesApplied) return;
            Physics.IgnoreLayerCollision(EnemyLayer, EnemySpellLayer, previousEnemySpellCollision);
            Physics.IgnoreLayerCollision(EnemySpellLayer, EnemySpellLayer, previousSpellCollision);
        }
    }
}
