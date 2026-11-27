using SpellVox.Combat;
using UnityEngine;

namespace SpellVox.Enemies
{
    public sealed class EnemyArrow : MonoBehaviour
    {
        private EnemyProjectilePool pool;
        private PlayerCombatTarget target;
        [SerializeField, Min(0.01f)] private float hitRadius = 0.08f;
        private Vector3 velocity, gravity;
        private float remaining, damage;
        private int mask;
        internal EnemyArrow SourcePrefab { get; private set; }

        internal void Launch(EnemyProjectilePool pool, EnemyArrow sourcePrefab, Vector3 position,
            Vector3 velocity, Vector3 gravity, float lifetime, float damage,
            PlayerCombatTarget target, int worldMask)
        {
            SourcePrefab = sourcePrefab;
            this.pool = pool; this.target = target; this.velocity = velocity; this.gravity = gravity;
            remaining = lifetime; this.damage = damage;
            mask = worldMask | (1 << target.gameObject.layer);
            transform.SetPositionAndRotation(position, Quaternion.LookRotation(velocity));
            gameObject.SetActive(true);
        }

        private void FixedUpdate()
        {
            if (pool == null) return;
            float dt = Mathf.Min(Time.fixedDeltaTime, remaining);
            Vector3 step = (velocity + gravity * (0.5f * dt)) * dt;
            float distance = step.magnitude;
            if (distance > 0 && Physics.SphereCast(transform.position, hitRadius, step / distance, out var hit, distance,
                mask, QueryTriggerInteraction.Ignore))
            {
                if (target != null && hit.collider.GetComponentInParent<PlayerCombatTarget>() == target)
                    target.TakeDamage(new DamageInfo(damage, Faction.Enemy, hit.point));
                pool.Return(this);
                return;
            }
            velocity += gravity * dt;
            transform.position += step;
            if (velocity.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.LookRotation(velocity);
            remaining -= dt;
            if (remaining <= 0) pool.Return(this);
        }
    }
}
