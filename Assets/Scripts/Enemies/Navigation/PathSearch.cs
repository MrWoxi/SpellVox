using System.Collections.Generic;
using UnityEngine;

namespace SpellVox.Enemies.Navigation
{
    public enum PathStatus { Searching, Complete, Unreachable, BudgetExceeded }

    // Incremental A*: Step expands ONE node. No Unity objects or async worker threads here.
    public sealed class PathSearch
    {
        public const float CellSize = 1.25f;
        private const int MaxNodes = 768;
        private const float MaxDistance = 45;
        private readonly INavigationWorld world;
        private Vector3 goal;
        private Vector3 origin;
        private float goalRadius;
        private float jumpHeight, jumpDistance, speed;
        private readonly Dictionary<Vector3Int, Node> nodes = new Dictionary<Vector3Int, Node>();
        private readonly List<Entry> heap = new List<Entry>();
        private readonly List<Node> pool = new List<Node>();
        private int usedNodes;
        private Node end;
        public PathStatus Status { get; private set; } = PathStatus.Searching;

        private sealed class Node
        {
            public Vector3 Position;
            public float Cost = float.PositiveInfinity;
            public Node Parent;
            public bool Closed;
            public bool Jump;
        }
        private readonly struct Entry
        {
            public readonly Node Node;
            public readonly float Score;
            public Entry(Node node, float score) { Node = node; Score = score; }
        }

        public PathSearch(INavigationWorld world, Vector3 start, Vector3 goal, float goalRadius,
            float jumpHeight = 0, float jumpDistance = 0, float speed = 3)
        {
            this.world = world;
            Reset(start, goal, goalRadius, jumpHeight, jumpDistance, speed);
        }

        // Retain dictionaries, heap capacity and node objects between requests.
        public void Reset(Vector3 start, Vector3 goal, float goalRadius,
            float jumpHeight = 0, float jumpDistance = 0, float speed = 3)
        {
            nodes.Clear(); heap.Clear(); usedNodes = 0; end = null;
            Status = PathStatus.Searching;
            this.goal = goal;
            this.goalRadius = Mathf.Max(0.3f, goalRadius);
            this.jumpHeight = jumpHeight; this.jumpDistance = jumpDistance; this.speed = speed;
            origin = start;
            if (!world.TryGround(start, 0.5f, 2, out var feet))
            { Status = PathStatus.Unreachable; return; }
            Node first = Acquire(feet); first.Cost = 0;
            nodes.Add(Key(feet), first);
            Push(new Entry(first, Heuristic(feet)));
        }

        private Node Acquire(Vector3 position)
        {
            if (usedNodes == pool.Count) pool.Add(new Node());
            Node node = pool[usedNodes++];
            node.Position = position; node.Cost = float.PositiveInfinity;
            node.Parent = null; node.Closed = false; node.Jump = false;
            return node;
        }

        private Vector3Int Key(Vector3 p) => new Vector3Int(
            Mathf.RoundToInt((p.x - origin.x) / CellSize), Mathf.RoundToInt(p.y * 2),
            Mathf.RoundToInt((p.z - origin.z) / CellSize));

        private float Heuristic(Vector3 p) => Mathf.Max(0, Vector3.Distance(p, goal) - goalRadius);

        public void Step()
        {
            if (Status != PathStatus.Searching) return;
            Node current = null;
            while (heap.Count > 0 && current == null)
            {
                Node candidate = Pop().Node;
                if (!candidate.Closed) current = candidate;
            }
            if (current == null) { Status = PathStatus.Unreachable; return; }
            current.Closed = true;
            if (Vector3.Distance(current.Position, goal) <= goalRadius)
            { end = current; Status = PathStatus.Complete; return; }

            for (int dx = -1; dx <= 1; dx++)
            for (int dz = -1; dz <= 1; dz++)
            for (int span = 1; span <= 2; span++)
            {
                if (dx == 0 && dz == 0) continue;
                bool canJump = jumpHeight > 0 && world is IJumpNavigationWorld;
                if (span > 1 && (!canJump || (dx != 0 && dz != 0))) continue;
                Vector3 near = current.Position + new Vector3(dx * CellSize * span, 0, dz * CellSize * span);
                if ((near - origin).sqrMagnitude > MaxDistance * MaxDistance ||
                    !world.TryGround(near, canJump ? jumpHeight : PhysicsNavigationWorld.StepHeight,
                        canJump ? jumpHeight : 1.1f, out var next)) continue;
                bool jump = span > 1 || !world.CanTraverse(current.Position, next);
                // A walkable two-cell transition is cheaper as two ordinary edges.
                // Avoid twelve arc casts for every flat-ground neighbour.
                if (span > 1 && world.TryGround((current.Position + next) * 0.5f,
                    PhysicsNavigationWorld.StepHeight, 1.1f, out var middle) &&
                    world.CanTraverse(current.Position, middle) && world.CanTraverse(middle, next)) continue;
                if (jump && (!canJump || !((IJumpNavigationWorld)world).TryJump(current.Position,
                    next, jumpHeight, jumpDistance, speed, out _))) continue;
                // Do not cut diagonal corners across holes or disconnected supports.
                if (!jump && dx != 0 && dz != 0 &&
                    (!world.TryGround(current.Position + new Vector3(dx * CellSize, 0, 0), PhysicsNavigationWorld.StepHeight, 1.1f, out var sideA) ||
                     !world.TryGround(current.Position + new Vector3(0, 0, dz * CellSize), PhysicsNavigationWorld.StepHeight, 1.1f, out var sideB) ||
                     !world.CanTraverse(current.Position, sideA) || !world.CanTraverse(current.Position, sideB))) continue;
                Vector3Int key = Key(next);
                if (!nodes.TryGetValue(key, out Node node))
                {
                    if (nodes.Count >= MaxNodes) { Status = PathStatus.BudgetExceeded; return; }
                    node = Acquire(next);
                    nodes.Add(key, node);
                }
                float cost = current.Cost + Vector3.Distance(current.Position, next) + (jump ? 2 : 0);
                if (node.Closed || cost >= node.Cost) continue;
                node.Cost = cost;
                node.Parent = current;
                node.Jump = jump;
                Push(new Entry(node, cost + Heuristic(next)));
            }
        }

        public void CopyPath(List<Vector3> destination)
        {
            destination.Clear();
            if (Status != PathStatus.Complete) return;
            for (Node n = end; n != null; n = n.Parent) destination.Add(n.Position);
            destination.Reverse();
        }

        public void CopyRoute(List<NavigationWaypoint> destination)
        {
            destination.Clear();
            if (Status != PathStatus.Complete) return;
            for (Node n = end; n != null; n = n.Parent)
                destination.Add(new NavigationWaypoint(n.Position, n.Jump));
            destination.Reverse();
        }

        private void Push(Entry entry)
        {
            int i = heap.Count;
            heap.Add(entry);
            while (i > 0)
            {
                int parent = (i - 1) / 2;
                if (heap[parent].Score <= entry.Score) break;
                heap[i] = heap[parent]; i = parent;
            }
            heap[i] = entry;
        }

        private Entry Pop()
        {
            Entry result = heap[0];
            Entry last = heap[heap.Count - 1];
            heap.RemoveAt(heap.Count - 1);
            if (heap.Count == 0) return result;
            int i = 0;
            while (i * 2 + 1 < heap.Count)
            {
                int child = i * 2 + 1;
                if (child + 1 < heap.Count && heap[child + 1].Score < heap[child].Score) child++;
                if (last.Score <= heap[child].Score) break;
                heap[i] = heap[child]; i = child;
            }
            heap[i] = last;
            return result;
        }
    }
}
