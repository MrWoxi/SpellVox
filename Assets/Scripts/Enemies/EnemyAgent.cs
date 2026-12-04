using System.Collections.Generic;
using SpellVox.Enemies.Navigation;
using UnityEngine;

namespace SpellVox.Enemies
{
    public enum EnemyState { Patrol, Chase, Attack }

    [RequireComponent(typeof(CharacterController), typeof(EnemyHealth))]
    public sealed class EnemyAgent : MonoBehaviour
    {
        [SerializeField] private EnemyDefinition definition;
        [SerializeField] private EnemyArrow arrowPrefab;
        [SerializeField] private EnemyWeaponMotion weaponMotion;
        [SerializeField] private Transform arrowLaunchPoint;
        public EnemyDefinition Definition => definition;
        public EnemyArrow ArrowPrefab => arrowPrefab;
        public Vector3 ArrowLaunchPosition => arrowLaunchPoint != null ? arrowLaunchPoint.position : Eye;
        public bool IsInitialized => attack != null;
        public EnemyState State { get; private set; }
        public int WorldMask { get; private set; }
        public Vector3 Eye => transform.position + Vector3.up * 1.4f;
        public bool LastAttackSucceeded { get; private set; }
        private PlayerCombatTarget target;
        private CharacterController motor;
        private EnemyPerception perception;
        private EnemyPathService paths;
        private IEnemyAttack attack;
        private readonly List<NavigationWaypoint> route = new List<NavigationWaypoint>();
        private int waypoint;
        private Vector3 home, destination;
        private float nextThink, nextPath, nextAttack, nextPatrol, verticalSpeed;
        private float attackReleaseAt = float.PositiveInfinity;
        private bool pathPending, observed;
        private PathSearch search;
        private bool searchRunning;
        private bool jumping;
        private JumpArc jump;
        private float jumpTime, nextJump;
        public bool IsJumping => jumping;

        public void Initialize(PlayerCombatTarget target,
            EnemyPathService paths, IEnemyAttack attack, int worldMask)
        {
            this.target = target; this.paths = paths;
            this.attack = attack; WorldMask = worldMask;
            motor = GetComponent<CharacterController>();
            GetComponent<EnemyHealth>().Initialize(definition.health);
            perception = new EnemyPerception(definition, worldMask);
            home = destination = transform.position;
            nextThink = Time.time + Random.Range(0, 0.2f);
        }

        private void FixedUpdate()
        {
            if (Definition == null || target == null || !target.isActiveAndEnabled)
            {
                attackReleaseAt = float.PositiveInfinity;
                weaponMotion?.Stop();
                return;
            }
            if (jumping)
            {
                jumpTime = Mathf.Min(jump.Duration, jumpTime + Time.fixedDeltaTime);
                Vector3 delta = jump.PositionAt(jumpTime) - transform.position;
                CollisionFlags collision = motor.Move(delta);
                Face(jump.End - jump.Start);
                if ((collision & (CollisionFlags.Above | CollisionFlags.Sides)) != 0)
                {
                    // World may change in flight. Collision stops the jump; never teleport through it.
                    jumping = false; route.Clear(); nextPath = 0; verticalSpeed = 0;
                }
                else if (jumpTime >= jump.Duration)
                {
                    jumping = false; waypoint++; verticalSpeed = -2;
                    nextJump = Time.time + Definition.jumpCooldown;
                }
                return;
            }
            if (Time.time >= attackReleaseAt)
            {
                attackReleaseAt = float.PositiveInfinity;
                weaponMotion.ApplyReleasePose();
                LastAttackSucceeded = IsTargetInAttackRange() && attack.TryAttack(this, target);
            }
            if (Time.time >= nextThink && (weaponMotion == null || !weaponMotion.IsPlaying))
            {
                nextThink = Time.time + 0.2f;
                Think();
            }
            Vector3 movement = Vector3.zero;
            if (State != EnemyState.Attack && waypoint < route.Count)
            {
                NavigationWaypoint point = route[waypoint];
                Vector3 next = point.Position;
                Vector3 delta = next - transform.position;
                delta.y = 0;
                if (point.RequiresJump)
                {
                    if (motor.isGrounded && Time.time >= nextJump)
                    {
                        // Recheck both support and the complete arc against live geometry.
                        if (paths.World.TryGround(next, 0.2f, 0.3f, out var landing) &&
                            paths.World.TryJump(transform.position, landing, Definition.jumpHeight,
                                Definition.jumpDistance, Definition.moveSpeed, out jump))
                        { jumping = true; jumpTime = 0; return; }
                        route.Clear(); nextPath = 0;
                    }
                }
                else if (delta.sqrMagnitude < 0.12f) waypoint++;
                else
                {
                    Vector3 advance = delta.normalized * Mathf.Min(Definition.moveSpeed * Time.fixedDeltaTime, delta.magnitude);
                    Vector3 near = transform.position + advance;
                    // Validate against LIVE colliders even while a new route is queued.
                    if (paths.World.TryGround(near, PhysicsNavigationWorld.StepHeight, 1.1f, out var feet) &&
                        paths.World.CanTraverse(transform.position, feet))
                    {
                        movement = advance;
                        Face(delta);
                    }
                    else { route.Clear(); nextPath = 0; }
                }
            }
            if (State == EnemyState.Attack) Face(target.AimPoint - Eye);
            verticalSpeed = motor.isGrounded ? -2 : Mathf.Max(-25, verticalSpeed + Physics.gravity.y * Time.fixedDeltaTime);
            motor.Move(movement + Vector3.up * (verticalSpeed * Time.fixedDeltaTime));
        }

        private void Think()
        {
            observed = perception.Observe(transform, Eye, target);
            LastAttackSucceeded = false;
            if (observed && IsTargetInAttackRange())
            {
                // Between shots hold position only if the attack line is valid.
                if (attack.CanAttack(this, target))
                {
                    State = EnemyState.Attack;
                    if (Time.time >= nextAttack)
                    {
                        BeginAttack();
                    }
                    return;
                }
            }
            if (observed || perception.HasMemory)
            {
                State = EnemyState.Chase;
                destination = perception.LastKnownFeet;
            }
            else
            {
                State = EnemyState.Patrol;
                if (Time.time >= nextPatrol)
                {
                    nextPatrol = Time.time + Random.Range(3, 5);
                    Vector2 offset = Random.insideUnitCircle * Definition.patrolRadius;
                    if (paths.World.TryGround(home + new Vector3(offset.x, 0, offset.y), 2, 3, out var point))
                        destination = point;
                }
            }
            if (motor.isGrounded && !pathPending && Time.time >= nextPath &&
                (destination - transform.position).sqrMagnitude > 0.6f)
            {
                pathPending = true;
                nextPath = Time.time + 0.9f + Random.Range(0, 0.2f);
                paths.Request(this);
            }
        }

        private bool IsTargetInAttackRange()
        {
            float range = Definition.attackRange;
            return (target.AimPoint - Eye).sqrMagnitude <= range * range;
        }

        private void BeginAttack()
        {
            nextAttack = Time.time + Mathf.Max(0.1f, Definition.attackInterval);
            if (weaponMotion != null && weaponMotion.isActiveAndEnabled)
            {
                weaponMotion.Play();
                attackReleaseAt = Time.time + weaponMotion.ReleaseDelay;
            }
            else
            {
                LastAttackSucceeded = attack.TryAttack(this, target);
            }
        }

        public bool StepPathSearch()
        {
            if (jumping) { searchRunning = false; pathPending = false; return true; }
            if (!searchRunning)
            {
                if (search == null) search = new PathSearch(paths.World, transform.position, destination,
                    PathSearch.CellSize, Definition.jumpHeight, Definition.jumpDistance, Definition.moveSpeed);
                else search.Reset(transform.position, destination, PathSearch.CellSize,
                    Definition.jumpHeight, Definition.jumpDistance, Definition.moveSpeed);
                searchRunning = true;
            }
            search.Step();
            if (search.Status == PathStatus.Searching) return false;
            search.CopyRoute(route);
            waypoint = route.Count > 1 ? 1 : route.Count;
            searchRunning = false; pathPending = false;
            return true;
        }

        private void OnDisable()
        {
            attackReleaseAt = float.PositiveInfinity;
            weaponMotion?.Stop();
            if (paths != null) paths.Cancel(this);
            searchRunning = pathPending = jumping = false;
            route.Clear(); waypoint = 0; verticalSpeed = 0; nextPath = 0;
        }

        private void Face(Vector3 direction)
        {
            direction.y = 0;
            if (direction.sqrMagnitude < 0.001f) return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation,
                Quaternion.LookRotation(direction), 360 * Time.fixedDeltaTime);
        }

        private void OnDrawGizmosSelected()
        {
            if (Definition == null) return;
            Gizmos.color = Color.cyan; Gizmos.DrawWireSphere(Eye, Definition.visionRange);
            Gizmos.color = Color.yellow; Gizmos.DrawWireSphere(Eye, Definition.senseRange);
            Gizmos.color = Color.red; Gizmos.DrawWireSphere(Eye, Definition.attackRange);
            Vector3 left = Quaternion.AngleAxis(-Definition.visionAngle / 2, Vector3.up) * transform.forward;
            Vector3 right = Quaternion.AngleAxis(Definition.visionAngle / 2, Vector3.up) * transform.forward;
            Gizmos.DrawLine(Eye, Eye + left * Definition.visionRange);
            Gizmos.DrawLine(Eye, Eye + right * Definition.visionRange);
            Gizmos.color = Color.green;
            for (int i = waypoint; i + 1 < route.Count; i++)
                Gizmos.DrawLine(route[i].Position, route[i + 1].Position);
        }
    }
}
