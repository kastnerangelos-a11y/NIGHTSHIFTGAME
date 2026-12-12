using System.Collections;
using System.Collections.Generic;
using NightShift.Audio;
using NightShift.Interaction;
using NightShift.World;
using UnityEngine;
using UnityEngine.AI;

namespace NightShift.Shift
{
    /// <summary>
    /// How every person in the world gets from A to B: a NavMeshAgent on the baked navigation mesh. Nobody is moved by
    /// writing to their transform any more, so nobody can cross a wall, a shelf, a closed door or another person.
    ///  - destinations and spawn points are validated against the navmesh before use;
    ///  - doors: waits in front of a sliding door until it has opened, opens hinged doors, gives up at locked ones;
    ///  - stuck handling: detects lost progress, re-plans, waits for a temporary obstacle, and finally reports the
    ///    failure to the caller (who picks something else to do) - it never teleports through anything;
    ///  - the visible body is settled onto the real ground under the agent (kerbs, slopes).
    /// </summary>
    public class NpcMover : MonoBehaviour
    {
        public static readonly List<NpcMover> All = new List<NpcMover>();
        public enum Result { None, Reached, NoPath, Blocked }

        public NavMeshAgent Agent { get; private set; }
        public Result Last { get; private set; }
        /// <summary>What the mover is doing right now (debug overlay).</summary>
        public string State { get; private set; } = "idle";
        public bool Moving { get; private set; }
        public Vector3 Goal { get; private set; }
        public float WalkSpeed => walkSpeed;
        public bool OnNavMesh => Agent != null && Agent.isOnNavMesh;
        /// <summary>Longest stretch (seconds) this mover has spent waiting for something in its way.</summary>
        public float LongestWait { get; private set; }

        private float walkSpeed = 1.3f, height = 1.75f;
        private Transform visual;
        private float visualY, stepClock;
        private Transform player;
        private Characters.NpcAnimator anim;
        private static readonly RaycastHit[] groundHits = new RaycastHit[8];

        private void OnEnable() => All.Add(this);
        private void OnDisable() => All.Remove(this);

        /// <summary>
        /// Adds movement to a person standing at go.transform.position. The position is moved to the nearest point of the
        /// navmesh (within searchRadius); if there is none, the person is not activated as a walker and the failure is logged.
        /// </summary>
        public static NpcMover Attach(GameObject go, float walkSpeed, float height, Transform visual, float searchRadius = 3f)
        {
            var m = go.AddComponent<NpcMover>();
            m.walkSpeed = walkSpeed; m.height = height; m.visual = visual;
            m.anim = go.GetComponentInChildren<Characters.NpcAnimator>();
            if (m.anim) m.anim.Footstep += m.OnFootstep;
            if (!NavMesh.SamplePosition(go.transform.position, out var hit, searchRadius, NavMesh.AllAreas))
            {
                NavLog.Fail(go.name, "spawn point is not on or near the navmesh - person stays where they are", go.transform.position);
                return m;
            }
            go.transform.position = hit.position;
            var a = go.AddComponent<NavMeshAgent>();
            a.speed = walkSpeed; a.acceleration = 2.6f; a.angularSpeed = 170f;
            a.radius = 0.27f; a.height = height; a.baseOffset = 0f;
            a.stoppingDistance = 0.05f; a.autoBraking = true;
            a.obstacleAvoidanceType = ObstacleAvoidanceType.HighQualityObstacleAvoidance;
            a.avoidancePriority = Random.Range(35, 65);
            a.autoRepath = true; a.autoTraverseOffMeshLink = true;
            m.Agent = a;
            return m;
        }

        private void Start()
        {
            var pc = FindFirstObjectByType<Player.FirstPersonController>();
            if (pc) player = pc.transform;
        }

        // ------------------------------------------------------------------ going somewhere

        /// <summary>True if there is a complete path from here to target (a point near the navmesh).</summary>
        public bool CanReach(Vector3 target)
        {
            if (!OnNavMesh) return false;
            if (!NavMesh.SamplePosition(target, out var hit, 1.5f, NavMesh.AllAreas)) return false;
            var path = new NavMeshPath();
            return Agent.CalculatePath(hit.position, path) && path.status == NavMeshPathStatus.PathComplete;
        }

        /// <summary>Walks to target along the navmesh. Check <see cref="Last"/> afterwards.</summary>
        /// <param name="brake">false for an intermediate waypoint: keep walking through it.</param>
        public IEnumerator GoTo(Vector3 target, float arrive = 0.12f, bool brake = true, float timeout = 120f)
        {
            Last = Result.None; Goal = target;
            if (!OnNavMesh) { Last = Result.NoPath; NavLog.Fail(name, "not on the navmesh", transform.position); yield break; }
            if (!NavMesh.SamplePosition(target, out var hit, 1.5f, NavMesh.AllAreas))
            {
                Last = Result.NoPath; NavLog.Fail(name, "destination is not on the navmesh", target); yield break;
            }
            var path = new NavMeshPath();
            if (!Agent.CalculatePath(hit.position, path) || path.status != NavMeshPathStatus.PathComplete)
            {
                Last = Result.NoPath; NavLog.Fail(name, $"no complete path to destination ({path.status})", target); yield break;
            }
            // nobody walks off sideways or backwards: when the way leads somewhere else than the nose points, turn first
            var first = path.corners;
            if (first.Length > 1 && Agent.velocity.sqrMagnitude < 0.04f)
            {
                Vector3 dir = first[1] - transform.position; dir.y = 0f;
                if (dir.sqrMagnitude > 0.01f && Vector3.Angle(transform.forward, dir) > 50f)
                {
                    yield return Face(dir);
                    // the world has moved on while turning: plan again from here
                    if (Agent == null || !Agent.isOnNavMesh) { Last = Result.Blocked; yield break; }
                    path = new NavMeshPath();
                    if (!Agent.CalculatePath(hit.position, path) || path.status != NavMeshPathStatus.PathComplete)
                    {
                        Last = Result.NoPath; NavLog.Fail(name, $"no complete path to destination after turning ({path.status})", target); yield break;
                    }
                }
            }
            Agent.autoBraking = brake;
            Agent.speed = walkSpeed;
            if (!Agent.SetPath(path)) { Last = Result.NoPath; NavLog.Fail(name, "the path could not be taken", target); yield break; }
            Agent.isStopped = false;
            Moving = true;
            float t = 0f, lastProgress = 0f, best = float.MaxValue, waited = 0f; int replans = 0;
            while (true)
            {
                if (Agent == null || !Agent.isOnNavMesh) { Last = Result.Blocked; break; }
                if (Agent.pathPending) { yield return null; continue; }
                float remain = Remaining();
                if (remain <= arrive + Agent.stoppingDistance) { Last = Result.Reached; break; }

                // doors in the way
                var door = DoorAhead(out bool locked);
                if (door)
                {
                    if (locked)
                    {
                        Agent.isStopped = true; State = "locked door";
                        waited += Time.deltaTime;
                        if (waited > 6f) { Last = Result.Blocked; NavLog.Fail(name, "door is locked", transform.position); break; }
                    }
                    else { Agent.isStopped = true; State = "waiting for door"; waited += Time.deltaTime; }
                    LongestWait = Mathf.Max(LongestWait, waited);
                    lastProgress = t;
                }
                else
                {
                    if (Agent.isStopped) Agent.isStopped = false;
                    State = "walking"; waited = 0f;
                    // into a sharp corner people slow down and turn, they do not slide round it at full pace
                    Vector3 want = Agent.desiredVelocity; want.y = 0f;
                    float off = want.sqrMagnitude > 0.01f ? Vector3.Angle(transform.forward, want) : 0f;
                    // ...but only for corners of the way itself: next to somebody the sideways movement is stepping
                    // round them, and slowing down there leaves two people stuck in front of each other
                    bool company = false;
                    foreach (var o in All)
                        if (o != null && o != this && (o.transform.position - transform.position).sqrMagnitude < 1.5f * 1.5f) { company = true; break; }
                    Agent.speed = company ? walkSpeed : walkSpeed * Mathf.Lerp(1f, 0.5f, Mathf.InverseLerp(35f, 110f, off));
                    if (remain < best - 0.05f) { best = remain; lastProgress = t; }
                    else if (t - lastProgress > 2.5f)
                    {
                        // no progress: something is in the way
                        replans++;
                        if (replans <= 3)
                        {
                            NavLog.Recover(name, $"no progress for 2.5 s, re-planning ({replans})");
                            var again = new NavMeshPath();
                            if (Agent.CalculatePath(hit.position, again) && again.status == NavMeshPathStatus.PathComplete) Agent.SetPath(again);
                            else { Last = Result.NoPath; NavLog.Fail(name, "path became invalid", target); break; }
                        }
                        else if (replans <= 7)
                        {
                            State = "waiting"; NavLog.Recover(name, "waiting for the way to clear");
                            Agent.isStopped = true;
                            float w = 0f; while (w < 2f) { w += Time.deltaTime; yield return null; }
                            LongestWait = Mathf.Max(LongestWait, 2f * (replans - 3));
                            if (Agent != null && Agent.isOnNavMesh) Agent.isStopped = false;
                        }
                        else { Last = Result.Blocked; NavLog.Fail(name, "still blocked after re-planning and waiting", transform.position); break; }
                        lastProgress = t; best = float.MaxValue;
                    }
                }
                t += Time.deltaTime;
                if (t > timeout) { Last = Result.Blocked; NavLog.Fail(name, "timed out on the way", transform.position); break; }
                yield return null;
            }
            if (Last == Result.Reached)
            {
                // "arrived" is only true where the feet are: never report a walk that did not happen
                Vector3 gap = transform.position - hit.position; gap.y = 0f;
                if (gap.magnitude > arrive + 0.6f) { Last = Result.Blocked; NavLog.Fail(name, $"stopped {gap.magnitude:F1} m short of the destination after {t:F1} s", transform.position); }
            }
            if (Agent != null && Agent.isOnNavMesh)
            {
                if (brake || Last != Result.Reached) { Agent.ResetPath(); Agent.velocity = Vector3.zero; }
                Agent.isStopped = false;
            }
            Moving = false; State = "idle";
        }

        private float Remaining()
        {
            float r = Agent.remainingDistance;
            if (!float.IsInfinity(r)) return r;
            var c = Agent.path.corners; float sum = 0f;
            for (int i = 1; i < c.Length; i++) sum += Vector3.Distance(c[i - 1], c[i]);
            return sum > 0f ? sum : Vector3.Distance(transform.position, Goal);
        }

        /// <summary>Turns on the spot to face a direction: eases in and out, never snaps.</summary>
        public IEnumerator Face(Vector3 forward, float maxRate = 150f)
        {
            forward.y = 0;
            if (forward.sqrMagnitude < 1e-4f) yield break;
            var q = Quaternion.LookRotation(forward);
            bool hadRot = Agent != null && Agent.updateRotation;
            if (Agent != null) Agent.updateRotation = false;
            State = "turning";
            float rate = 0f;
            while (true)
            {
                float ang = Quaternion.Angle(transform.rotation, q);
                if (ang < 1.5f) break;
                float want = Mathf.Min(maxRate, 20f + ang * 3.2f);           // slows down into the final direction
                rate = Mathf.MoveTowards(rate, want, 420f * Time.deltaTime);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, q, rate * Time.deltaTime);
                yield return null;
            }
            if (Agent != null) Agent.updateRotation = hadRot;
            State = "idle";
        }

        // ------------------------------------------------------------------ doors

        private Component DoorAhead(out bool locked)
        {
            locked = false;
            Vector3 pos = transform.position;
            Vector3 heading = Agent.desiredVelocity.sqrMagnitude > 0.01f ? Agent.desiredVelocity.normalized : transform.forward;
            heading.y = 0;
            foreach (var d in AutoDoor.All)
            {
                var l = d.transform.InverseTransformPoint(pos);
                if (Mathf.Abs(l.x) > 1.35f || Mathf.Abs(l.z) > 1.25f || Mathf.Abs(l.y) > 2f) continue;
                // walking towards the door plane?
                float through = Vector3.Dot(heading, d.transform.forward) * -Mathf.Sign(l.z);
                if (through < 0.2f) continue;
                if (d.Locked) { locked = true; return d; }
                if (d.Open01 < 0.9f) return d;
            }
            foreach (var d in Door.All)
            {
                if (d.IsOpen && d.OpenAmount > 0.85f) continue;
                var b = d.ClosedBounds;
                var probe = pos + heading * 0.55f + Vector3.up * 1f;
                if ((b.ClosestPoint(probe) - probe).sqrMagnitude > 0.45f * 0.45f) continue;
                if (d.IsLocked) { locked = true; return d; }
                if (!d.IsOpen)
                {
                    anim?.Play("OpenDoor", 0.2f);
                    d.SetOpen(true);                                          // people open doors, they do not pass through them
                }
                return d;                                                     // wait until the leaf has swung clear
            }
            return null;
        }

        // ------------------------------------------------------------------ feet on the ground, footsteps

        private void LateUpdate()
        {
            if (visual == null) return;
            // the navmesh is an approximation of the floor; the body stands on the real surface under the agent
            Vector3 p = transform.position;
            int n = Physics.RaycastNonAlloc(p + Vector3.up * 0.6f, Vector3.down, groundHits, 1.2f, Weather.Shelter.SolidMask, QueryTriggerInteraction.Ignore);
            float best = float.MinValue;
            for (int i = 0; i < n; i++)
            {
                var c = groundHits[i].collider;
                if (c is CharacterController || c.attachedRigidbody != null || groundHits[i].normal.y < 0.5f) continue;
                float y = groundHits[i].point.y;
                if (Mathf.Abs(y - p.y) < 0.35f && y > best) best = y;
            }
            float target = best > float.MinValue ? best - p.y : 0f;
            visualY = Mathf.Lerp(visualY, target, 1f - Mathf.Exp(-12f * Time.deltaTime));
            var lp = visual.localPosition; lp.y = visualY; visual.localPosition = lp;

            if (anim == null && Agent != null && Agent.velocity.magnitude > 0.3f)
            {
                stepClock += Time.deltaTime * Agent.velocity.magnitude / 0.7f;
                if (stepClock >= 1f) { stepClock = 0f; OnFootstep(); }
            }
        }

        private void OnFootstep()
        {
            if (player != null && (player.position - transform.position).sqrMagnitude < 15f * 15f)
                SFX.Play(ProceduralAudio.Footstep(Random.Range(0, 4)), transform.position, 0.25f, 0.1f);
        }
    }
}
