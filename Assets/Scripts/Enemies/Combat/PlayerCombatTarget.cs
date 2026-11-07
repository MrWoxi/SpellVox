using SpellVox.Combat;
using System;
using UnityEngine;

namespace SpellVox.Enemies
{
    // Integration seam for the future player health system. Deliberately has no HP.
    public sealed class PlayerCombatTarget : MonoBehaviour, IDamageable
    {
        private Collider body;
        public Faction Faction => Faction.Player;
        public int HitCount { get; private set; }
        public float LastHitTime { get; private set; } = -100;
        public event Action<DamageInfo> HitReceived;
        public Vector3 AimPoint => body != null ? body.bounds.center : transform.position;
        public Vector3 Feet => body != null
            ? new Vector3(body.bounds.center.x, body.bounds.min.y, body.bounds.center.z)
            : transform.position;

        private void Awake() => body = GetComponent<Collider>();

        public void TakeDamage(DamageInfo damage)
        {
            if (damage.Source == Faction || damage.Amount <= 0) return;
            HitCount++;
            LastHitTime = Time.time;
            HitReceived?.Invoke(damage);
        }
    }
}
