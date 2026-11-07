using SpellVox.Combat;
using UnityEngine;

namespace SpellVox.Enemies
{
    public sealed class EnemyArrow : MonoBehaviour
    {
        private EnemyProjectilePool pool;
        private PlayerCombatTarget target;
        private Vector3 direction;
        private float speed, remaining, damage;
        private int mask;

        public void Launch(EnemyProjectilePool pool, Vector3 position, Vector3 direction,
            EnemyDefinition settings, PlayerCombatTarget target, int worldMask)
        {
            this.pool = pool; this.target = target; this.direction = direction;
            speed = settings.projectileSpeed; remaining = settings.attackRange; damage = settings.damage;
            mask = worldMask | (1 << target.gameObject.layer);
            transform.SetPositionAndRotation(position, Quaternion.LookRotation(direction));
            gameObject.SetActive(true);
        }

        private void FixedUpdate()
        {
            float distance = Mathf.Min(speed * Time.fixedDeltaTime, remaining);
            if (Physics.SphereCast(transform.position, 0.08f, direction, out var hit, distance,
                mask, QueryTriggerInteraction.Ignore))
            {
                if (target != null && hit.collider.GetComponentInParent<PlayerCombatTarget>() == target)
                    target.TakeDamage(new DamageInfo(damage, Faction.Enemy, hit.point));
                pool.Return(this);
                return;
            }
            transform.position += direction * distance;
            remaining -= distance;
            if (remaining <= 0) pool.Return(this);
        }
    }
}
