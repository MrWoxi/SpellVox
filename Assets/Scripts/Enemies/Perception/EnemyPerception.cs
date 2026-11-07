using UnityEngine;

namespace SpellVox.Enemies
{
    public sealed class EnemyPerception
    {
        private readonly EnemyDefinition settings;
        private readonly int worldMask;
        private float lastSeen = float.NegativeInfinity;
        public Vector3 LastKnownFeet { get; private set; }
        public bool HasMemory => Time.time - lastSeen <= settings.memorySeconds;

        public EnemyPerception(EnemyDefinition settings, int worldMask)
        { this.settings = settings; this.worldMask = worldMask; }

        public bool Observe(Transform observer, Vector3 eye, PlayerCombatTarget target)
        {
            Vector3 delta = target.AimPoint - eye;
            float distanceSquared = delta.sqrMagnitude;
            bool sensed = distanceSquared <= settings.senseRange * settings.senseRange;
            bool visible = distanceSquared <= settings.visionRange * settings.visionRange &&
                Vector3.Dot(observer.forward, delta.normalized) >=
                Mathf.Cos(settings.visionAngle * 0.5f * Mathf.Deg2Rad) &&
                !Physics.Linecast(eye, target.AimPoint, worldMask, QueryTriggerInteraction.Ignore);
            if (!sensed && !visible) return false;
            lastSeen = Time.time;
            LastKnownFeet = target.Feet;
            return true;
        }
    }
}
