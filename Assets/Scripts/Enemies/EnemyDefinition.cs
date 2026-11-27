using UnityEngine;

namespace SpellVox.Enemies
{
    public enum EnemyKind { Swordsman, Archer, Mage }

    [CreateAssetMenu(menuName = "SpellVox/Enemy definition")]
    public sealed class EnemyDefinition : ScriptableObject
    {
        public EnemyKind kind;
        [Min(1)] public float health = 3;
        [Min(0.1f)] public float moveSpeed = 3;
        [Min(0)] public float jumpHeight = 1.6f;
        [Min(0)] public float jumpDistance = 3.5f;
        [Min(0)] public float jumpCooldown = 0.6f;
        [Min(0.1f)] public float attackRange = 1.8f;
        [Min(0.1f)] public float attackInterval = 1;
        [Min(0.1f)] public float damage = 1;
        [Min(1)] public float visionRange = 28;
        [Range(1, 360)] public float visionAngle = 120;
        [Min(0)] public float senseRange = 5;
        [Min(0)] public float memorySeconds = 4;
        [Min(0)] public float patrolRadius = 5;
        [Min(1)] public float projectileSpeed = 18;
        [Range(0, 15)] public float arrowSpreadDegrees = 3;
        [Min(0.1f)] public float destructionRadius = 1.75f;
        [Min(0)] public float explosionForce = 5;
    }
}
