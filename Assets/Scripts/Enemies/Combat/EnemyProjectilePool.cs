using System.Collections.Generic;
using UnityEngine;

namespace SpellVox.Enemies
{
    // Arrows have no terrain-destruction dependency. Swept sphere tests avoid tunnelling.
    public sealed class EnemyProjectilePool : MonoBehaviour
    {
        private readonly Dictionary<EnemyArrow, Stack<EnemyArrow>> freeByPrefab = new();
        private int inFlight;

        public bool Fire(EnemyArrow prefab, Vector3 from, Vector3 velocity, Vector3 gravity, float lifetime, float damage,
            PlayerCombatTarget target, int worldMask)
        {
            if (prefab == null || inFlight >= 64) return false;
            if (!freeByPrefab.TryGetValue(prefab, out var free))
            {
                free = new Stack<EnemyArrow>();
                freeByPrefab.Add(prefab, free);
            }
            EnemyArrow arrow = free.Count > 0 ? free.Pop() : Instantiate(prefab, transform);
            inFlight++;
            arrow.Launch(this, prefab, from, velocity, gravity, lifetime, damage, target, worldMask);
            return true;
        }

        internal void Return(EnemyArrow arrow)
        {
            arrow.gameObject.SetActive(false);
            inFlight--;
            var free = freeByPrefab[arrow.SourcePrefab];
            if (free.Count < 16) free.Push(arrow);
            else Destroy(arrow.gameObject);
        }
    }
}
