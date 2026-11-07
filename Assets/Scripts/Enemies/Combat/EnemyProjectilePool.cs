using System.Collections.Generic;
using UnityEngine;

namespace SpellVox.Enemies
{
    // Arrows have no terrain-destruction dependency. Swept sphere tests avoid tunnelling.
    public sealed class EnemyProjectilePool : MonoBehaviour
    {
        private readonly Stack<EnemyArrow> free = new Stack<EnemyArrow>();
        private readonly List<EnemyArrow> all = new List<EnemyArrow>();
        private Material material;

        public bool Fire(Vector3 from, Vector3 direction, EnemyDefinition settings,
            PlayerCombatTarget target, int worldMask)
        {
            EnemyArrow arrow;
            if (free.Count > 0) arrow = free.Pop();
            else
            {
                // Bound the pool, including in-flight arrows.
                if (all.Count >= 64) return false;
                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = "Enemy arrow";
                go.layer = 2;
                go.transform.SetParent(transform);
                var collider = go.GetComponent<Collider>();
                collider.enabled = false;
                Destroy(collider);
                go.transform.localScale = new Vector3(0.07f, 0.07f, 0.6f);
                if (material == null)
                {
                    material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                    material.color = new Color(0.8f, 0.5f, 0.12f);
                }
                go.GetComponent<Renderer>().sharedMaterial = material;
                arrow = go.AddComponent<EnemyArrow>();
                all.Add(arrow);
            }
            arrow.Launch(this, from, direction, settings, target, worldMask);
            return true;
        }

        internal void Return(EnemyArrow arrow)
        { arrow.gameObject.SetActive(false); free.Push(arrow); }

        private void OnDestroy() { if (material != null) Destroy(material); }
    }
}
