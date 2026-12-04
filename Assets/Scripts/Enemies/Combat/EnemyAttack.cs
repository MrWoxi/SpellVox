using SpellVox.Combat;
using UnityEngine;

namespace SpellVox.Enemies
{
    public interface IEnemyAttack
    {
        // A sensed target may be behind a wall: attacks must do their own obstruction check.
        bool CanAttack(EnemyAgent owner, PlayerCombatTarget target);
        bool TryAttack(EnemyAgent owner, PlayerCombatTarget target);
    }

    public sealed class MeleeEnemyAttack : IEnemyAttack
    {
        public bool CanAttack(EnemyAgent owner, PlayerCombatTarget target) =>
            !Physics.Linecast(owner.Eye, target.AimPoint, owner.WorldMask, QueryTriggerInteraction.Ignore);

        public bool TryAttack(EnemyAgent owner, PlayerCombatTarget target)
        {
            if (!CanAttack(owner, target)) return false;
            target.TakeDamage(new DamageInfo(owner.Definition.damage, Faction.Enemy, target.AimPoint));
            return true;
        }
    }

    public abstract class RangedEnemyAttack : IEnemyAttack
    {
        protected virtual bool CanBreak(Collider obstacle) => false;
        public bool CanAttack(EnemyAgent owner, PlayerCombatTarget target)
        {
            Vector3 from = owner.Eye;
            Vector3 direction = (target.AimPoint - from).normalized;
            bool blocked = Physics.Raycast(from, direction, out var hit,
                Vector3.Distance(from, target.AimPoint), owner.WorldMask, QueryTriggerInteraction.Ignore);
            return !blocked || CanBreak(hit.collider);
        }

        public bool TryAttack(EnemyAgent owner, PlayerCombatTarget target)
        {
            if (!CanAttack(owner, target)) return false;
            return Launch(owner, target, (target.AimPoint - owner.Eye).normalized);
        }

        protected abstract bool Launch(EnemyAgent owner, PlayerCombatTarget target, Vector3 direction);
    }

    public sealed class ArrowEnemyAttack : IEnemyAttack
    {
        private readonly EnemyProjectilePool arrows;
        public ArrowEnemyAttack(EnemyProjectilePool arrows) => this.arrows = arrows;

        private static bool TryAim(EnemyAgent owner, PlayerCombatTarget target, Vector3 from, Vector3 gravity,
            out Vector3 velocity, out float flightTime)
        {
            Vector3 aimPoint = target.AimPoint;
            float range = owner.Definition.attackRange;
            velocity = default;
            flightTime = 0;
            return owner.ArrowPrefab != null && (aimPoint - owner.Eye).sqrMagnitude <= range * range &&
                ArrowBallistics.TrySolve(aimPoint - from, gravity, owner.Definition.projectileSpeed, out velocity, out flightTime) &&
                !Physics.Linecast(from, aimPoint, owner.WorldMask, QueryTriggerInteraction.Ignore);
        }

        public bool CanAttack(EnemyAgent owner, PlayerCombatTarget target) =>
            TryAim(owner, target, owner.ArrowLaunchPosition, Physics.gravity, out _, out _);

        public bool TryAttack(EnemyAgent owner, PlayerCombatTarget target)
        {
            Vector3 from = owner.ArrowLaunchPosition;
            Vector3 gravity = Physics.gravity;
            if (!TryAim(owner, target, from, gravity, out var velocity, out float flightTime)) return false;
            velocity = ArrowBallistics.ApplySpread(velocity, Random.insideUnitCircle, owner.Definition.arrowSpreadDegrees);
            return arrows.Fire(owner.ArrowPrefab, from, velocity, gravity, flightTime + 0.5f,
                owner.Definition.damage, target, owner.WorldMask);
        }
    }

    public sealed class FireballEnemyAttack : RangedEnemyAttack
    {
        private readonly GameObject fireballPrefab;
        private readonly ChunkManager chunks;
        public FireballEnemyAttack(GameObject fireballPrefab, ChunkManager chunks)
        { this.fireballPrefab = fireballPrefab; this.chunks = chunks; }
        protected override bool CanBreak(Collider obstacle) => chunks != null &&
            obstacle.GetComponentInParent<ChunkRendererAsync>() != null;

        protected override bool Launch(EnemyAgent owner, PlayerCombatTarget target, Vector3 direction)
        {
            if (fireballPrefab == null) return false;
            GameObject spell = Object.Instantiate(fireballPrefab, owner.Eye, Quaternion.LookRotation(direction));
            // Same spell/prefab as the player, with a separate faction and weaker parameters.
            spell.layer = CombatLayers.EnemySpell;
            var data = spell.GetComponent<FireBallData>();
            data.Speed = owner.Definition.projectileSpeed;
            data.Radius = owner.Definition.destructionRadius;
            data.Force = owner.Definition.explosionForce;
            var explosion = spell.GetComponent<ExplosionDestroyed>();
            explosion.MainChunkManager = chunks;
            explosion.SourceFaction = Faction.Enemy;
            explosion.Damage = owner.Definition.damage;
            var effect = spell.GetComponent<FireBallEffect>();
            effect.Lifetime = owner.Definition.attackRange / data.Speed;
            effect.ConfigureEnemy(owner.WorldMask | (1 << target.gameObject.layer));
            var body = spell.GetComponent<Rigidbody>();
            // Enemy shots are aimed at the observed position, without ballistic compensation.
            // The player prefab's gravity would make a slow cast land before reaching that point.
            body.useGravity = false;
            body.linearVelocity = direction * data.Speed;
            return true;
        }
    }
}
