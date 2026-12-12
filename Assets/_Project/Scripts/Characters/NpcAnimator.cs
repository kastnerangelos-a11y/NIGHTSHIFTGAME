using UnityEngine;

namespace NightShift.Characters
{
    /// <summary>
    /// Drives a rigged Blender character (Humanoid avatar + NS_Npc controller).
    /// - Locomotion: speed is measured from how the owner transform actually moves, so existing movement code
    ///   (customers, story NPCs, neighbours) needs no changes; the walk clip is time-scaled to the ground speed
    ///   (1.16 m per cycle) so the feet do not slide.
    /// - Head: the legacy "head" dummy's local rotation is added on top of the animated head bone, and an optional
    ///   look target turns head and eyes towards the player during conversations (IK look-at).
    /// - Feet: foot IK keeps the soles on uneven ground while standing.
    /// - Gestures: Play("Pay") etc. cross-fades into one-shot or looping states.
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public class NpcAnimator : MonoBehaviour
    {
        // Ground speeds the gaits were authored for in Blender (ns_rig.GAITS: stride / cycle time)
        public const float SlowSpeed = 0.92f / 1.2f;      // WalkSlow: 0.92 m in 36 frames
        public const float WalkSpeed = 1.36f;             // Walk: 1.36 m in 30 frames
        public const float FastSpeed = 1.5f / (25f / 30f);// WalkFast: 1.5 m in 25 frames
        public const float CarrySpeed = 1.2f;             // CarryWalk: 1.2 m in 30 frames
        public const float ReferenceLeg = 0.8207f;        // hip-knee-ankle length of the skeleton the gaits were solved on

        static readonly int SpeedId = Animator.StringToHash("Speed");
        static readonly int TurnId = Animator.StringToHash("Turn");
        static readonly int LocoId = Animator.StringToHash("Locomotion");
        static readonly int CarryId = Animator.StringToHash("Carry");

        /// <summary>Raised at every heel strike of the walk (footstep sounds).</summary>
        public event System.Action Footstep;
        /// <summary>Smoothed ground speed in m/s and turning rate in degrees per second (debug overlay, tests).</summary>
        public float GroundSpeed => speed;
        public float TurnRate => turn;
        public string StateName { get; private set; } = "Locomotion";
        float turn, lastYaw, lastPhase, bodyScale = 1f;
        static readonly int AnimSpeedId = Animator.StringToHash("AnimSpeed");

        /// <summary>Transform whose movement defines the walking speed (the NPC root).</summary>
        public Transform mover;
        /// <summary>Legacy pivot: game code rotates it; the rotation is applied to the head bone.</summary>
        public Transform headDummy;
        /// <summary>When set, the NPC looks at this (usually the player camera).</summary>
        public Transform lookTarget;
        public float lookWeight = 0f;
        public bool footIK = true;
        public bool carrying;
        /// <summary>Riding something (bus, scooter): ignore the mover's speed.</summary>
        public bool passenger;

        Animator anim;
        Transform headBone;
        Vector3 lastPos;
        float speed, lookBlend;
        string loopState;

        void Awake()
        {
            anim = GetComponent<Animator>();
            anim.applyRootMotion = false;
            anim.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            headBone = anim.isHuman ? anim.GetBoneTransform(HumanBodyBones.Head) : null;
            if (mover == null) mover = transform.parent ? transform.parent : transform;
            lastPos = mover.position; lastYaw = mover.eulerAngles.y;
            // clips are authored on the 1.78 m reference skeleton: a smaller or larger body covers less or more ground per step
            bodyScale = 1f;
            if (anim.isHuman)
            {
                Transform hip = anim.GetBoneTransform(HumanBodyBones.LeftUpperLeg), knee = anim.GetBoneTransform(HumanBodyBones.LeftLowerLeg), ankle = anim.GetBoneTransform(HumanBodyBones.LeftFoot);
                if (hip && knee && ankle)
                    bodyScale = (Vector3.Distance(hip.position, knee.position) + Vector3.Distance(knee.position, ankle.position)) / Mathf.Max(0.01f, mover.lossyScale.y) / ReferenceLeg;
            }
            if (bodyScale < 0.3f || bodyScale > 3f) bodyScale = 1f;
            if (anim.isHuman)
            {
                footBones = new[] { anim.GetBoneTransform(HumanBodyBones.LeftFoot), anim.GetBoneTransform(HumanBodyBones.RightFoot) };
                if (!footBones[0] || !footBones[1]) footBones = null;
                skin = GetComponentInChildren<SkinnedMeshRenderer>();
                if (anim.avatar && Learned.TryGetValue(anim.avatar, out float known)) stride = known;
            }
            // de-synchronise idle breathing between NPCs
            anim.Update(Random.Range(0f, 3f));
        }

        void Update()
        {
            var p = mover.position;
            var d = p - lastPos; d.y = 0f;
            lastPos = p;
            float inst = Time.deltaTime > 1e-5f ? d.magnitude / Time.deltaTime : 0f;
            if (inst > 6f || passenger) inst = 0f;      // teleport / riding, not walking
            speed = Mathf.Lerp(speed, inst, 1f - Mathf.Exp(-18f * Time.deltaTime));
            float yaw = mover.eulerAngles.y;
            float yawRate = Time.deltaTime > 1e-5f ? Mathf.Abs(Mathf.DeltaAngle(lastYaw, yaw)) / Time.deltaTime : 0f;
            lastYaw = yaw;
            if (yawRate > 720f) yawRate = 0f;            // teleport
            turn = Mathf.Lerp(turn, yawRate, 1f - Mathf.Exp(-8f * Time.deltaTime));

            // speed in the clips' own scale; between the authored speeds the blend itself matches the ground,
            // outside that range the playback rate makes up the difference
            float s = speed < 0.06f ? 0f : speed / Mathf.Max(0.5f, bodyScale * stride * mover.lossyScale.y);
            // Setting off and coming to a stop: blending the standing pose into the walk would drag the feet (the walk's
            // steps under a body moving at half their speed). Instead the slow walk itself is played slower, small steps
            // at the real ground speed, and the standing pose only comes in over the last 0.3 m/s.
            const float Creep = 0.3f;
            float blend = s >= SlowSpeed ? Mathf.Min(s, FastSpeed) : s >= Creep ? SlowSpeed : SlowSpeed * (s / Creep);
            float rate = s > FastSpeed ? Mathf.Min(s / FastSpeed, 1.5f) : s >= SlowSpeed ? 1f : Mathf.Max(s, Creep) / SlowSpeed;
            anim.SetFloat(SpeedId, blend);
            // turning on the spot: the feet are held on the ground and re-placed by real steps (see PlantFeet), so the
            // stepping-in-place clip is only used where that is not possible (foot IK switched off)
            anim.SetFloat(TurnId, footIK ? 0f : Mathf.Clamp01((turn - 25f) / 70f) * Mathf.Clamp01(1f - s / 0.5f));
            normSpeed = s;
            anim.SetFloat(AnimSpeedId, rate);
            if (s > 0.3f && loopState != null) StopLoop();

            var st = anim.GetCurrentAnimatorStateInfo(0);
            bool loco = st.shortNameHash == LocoId || st.shortNameHash == CarryId;
            // setting off while a gesture (picking up, paying, pushing a door) is still playing: the legs must walk now
            if (!loco && loopState == null && s > 0.3f && !anim.IsInTransition(0))
                anim.CrossFadeInFixedTime(carrying ? "Carry" : "Locomotion", 0.18f, 0);
            inLoco = loco && !anim.IsInTransition(0);
            locoNow = loco;
            cyclePhase = Mathf.Repeat(st.normalizedTime, 1f);
            StateName = loco ? (st.shortNameHash == CarryId ? "Carry" : "Locomotion") : (loopState ?? "gesture");
            if (loco && s > 0.35f)
            {
                float ph = Mathf.Repeat(st.normalizedTime, 1f);           // 0 = left heel strike, 0.5 = right
                if ((lastPhase > 0.9f && ph < 0.1f) || (lastPhase < 0.5f && ph >= 0.5f)) Footstep?.Invoke();
                lastPhase = ph;
            }
            lookBlend = Mathf.MoveTowards(lookBlend, lookTarget ? lookWeight : 0f, Time.deltaTime * 1.5f);
        }

        // ---- stride calibration ---------------------------------------------------------------------------------
        // How far a body really steps depends on its proportions and on how the clip is retargeted to it, not only on
        // its leg length. So every figure checks itself while it walks: the foot that carries the weight must stand
        // still on the ground, i.e. move backwards under the body exactly as fast as the body moves forwards. Where
        // it does not, the playback speed is corrected until it does. Learned once per character model.
        static readonly System.Collections.Generic.Dictionary<Avatar, float> Learned = new System.Collections.Generic.Dictionary<Avatar, float>();
        Transform[] footBones; Renderer skin;
        readonly Vector3[] footPrev = new Vector3[2];
        bool footPrevOk, inLoco; float cyclePhase;
        float stride = 1f, calFeet, calGround, calTime;
        /// <summary>Learned correction of the step length for this body (1 = as the leg length predicts).</summary>
        public float StrideCorrection => stride;

        /// <param name="lw">Where the clip itself puts the left foot this frame (world), before any foot planting.</param>
        void CalibrateStride(Vector3 lw, Vector3 rw)
        {
            if (footBones == null) return;
            float dt = Time.deltaTime;
            bool ok = dt > 1e-5f && speed > 0.6f && turn < 30f && inLoco && (skin == null || skin.isVisible);
            Vector3 l = mover.InverseTransformPoint(lw), r = mover.InverseTransformPoint(rw);
            if (ok && footPrevOk)
            {
                // only while a sole is flat on the ground (the gaits are authored with the left heel landing at phase 0
                // and the sole flat from 0.10 to 0.36 of the cycle; the right foot half a cycle later)
                int sup = cyclePhase > 0.13f && cyclePhase < 0.33f ? 0 : cyclePhase > 0.63f && cyclePhase < 0.83f ? 1 : -1;
                if (sup >= 0)
                {
                    float vz = ((sup == 0 ? l : r).z - footPrev[sup].z) / dt;
                    calFeet += -vz * dt; calGround += speed * dt; calTime += dt;
                }
                if (calTime > 0.5f)
                {
                    float ratio = calFeet / Mathf.Max(0.01f, calGround);   // > 1: the feet run faster than the ground passes
                    if (ratio > 0.6f && ratio < 1.6f)
                    {
                        stride = Mathf.Clamp(stride * Mathf.Lerp(1f, ratio, 0.6f), 0.75f, 1.35f);
                        if (anim.avatar) Learned[anim.avatar] = stride;
                    }
                    calFeet = calGround = calTime = 0f;
                }
            }
            footPrev[0] = l; footPrev[1] = r; footPrevOk = ok;
        }

        void LateUpdate()
        {
            if (headBone && headDummy)
            {
                var q = headDummy.localRotation;
                if (q != Quaternion.identity)
                {
                    // dummy rotations are authored in the NPC's local frame (x = nod, y = turn)
                    var e = q.eulerAngles;
                    var root = mover;
                    headBone.rotation = Quaternion.AngleAxis(Norm(e.y), root.up) * Quaternion.AngleAxis(Norm(e.x), root.right) * headBone.rotation;
                }
            }
        }

        const int IkMask = ~((1 << 2) | (1 << 5) | (1 << 30));
        readonly float[] footOff = new float[2];
        float bodyDrop;

        static float Norm(float a) { a %= 360f; return a > 180f ? a - 360f : a; }

        void OnAnimatorIK(int layer)
        {
            if (lookBlend > 0.001f && lookTarget)
            {
                anim.SetLookAtWeight(lookBlend, 0.15f, 0.8f, 1f, 0.6f);
                anim.SetLookAtPosition(lookTarget.position);
            }
            else anim.SetLookAtWeight(0f);

            if (!footIK || !anim.isHuman) return;
            var clipL = anim.GetIKPosition(AvatarIKGoal.LeftFoot); var clipR = anim.GetIKPosition(AvatarIKGoal.RightFoot);
            CalibrateStride(clipL, clipR);
            PlantFeet(clipL, clipR);
            // Feet on the real ground, standing and walking: each foot goal keeps its height above the flat plane the clip
            // was authored on and is moved by how much the ground under it differs from that plane (slopes, kerbs, steps).
            float baseY = transform.position.y;
            float lowest = 0f;
            for (int i = 0; i < 2; i++)
            {
                var g = i == 0 ? AvatarIKGoal.LeftFoot : AvatarIKGoal.RightFoot;
                var clip = i == 0 ? clipL : clipR;
                var pos = clip + plantOff[i];
                var rot = Quaternion.AngleAxis(plantYaw[i], Vector3.up) * anim.GetIKRotation(g);
                if (Physics.Raycast(new Vector3(pos.x, baseY + 0.5f, pos.z), Vector3.down, out var hit, 1.0f, IkMask, QueryTriggerInteraction.Ignore)
                    && !(hit.collider is CharacterController) && hit.normal.y >= 0.6f && Mathf.Abs(hit.point.y - baseY) <= 0.3f)
                {
                    footOff[i] = Mathf.Lerp(footOff[i], hit.point.y - baseY, 1f - Mathf.Exp(-18f * Time.deltaTime));
                    // the sole tilts with the ground only while it is near it
                    float near = Mathf.Clamp01(1f - (clip.y - baseY - 0.09f) / 0.08f);
                    rot = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(Vector3.up, hit.normal), 0.7f * near) * rot;
                }
                lowest = Mathf.Min(lowest, footOff[i]);
                anim.SetIKPositionWeight(g, 1f);
                anim.SetIKPosition(g, pos + Vector3.up * (footOff[i] + plantLift[i]));
                anim.SetIKRotationWeight(g, 1f);
                anim.SetIKRotation(g, rot);
            }
            // going downhill the lower foot must still reach: let the hips follow it
            bodyDrop = Mathf.Lerp(bodyDrop, lowest, 1f - Mathf.Exp(-10f * Time.deltaTime));
            if (bodyDrop < -0.005f) anim.bodyPosition += Vector3.up * bodyDrop;
        }

        // ---- foot planting --------------------------------------------------------------------------------------
        // A foot that carries weight stays where it was put down, whatever the body does above it: speeding up, braking,
        // walking a curve, turning on the spot, a gesture. The clips only match the ground at their own steady speed
        // straight ahead; everything else used to show as sliding. Each foot has an offset from where the clip puts it:
        //  - walking, sole flat: the foot is held at the spot where it landed;
        //  - walking, heel landing / rolling off the toes: the clip's own roll is kept, only the part of the body's
        //    movement the clip does not account for (sideways drift, turning, speed not yet matched) is taken out;
        //  - walking, foot in the air: the offset fades, so the next step lands where the clip wants it;
        //  - standing (and gestures): both feet are held; once the body has turned or shifted too far over them, one
        //    foot after the other takes a real step to where it belongs.
        readonly Vector3[] plantOff = new Vector3[2], plantAnchor = new Vector3[2];
        readonly float[] plantYaw = new float[2], plantLift = new float[2];
        readonly bool[] plantHeld = new bool[2];
        Matrix4x4 plantPrev; float plantPrevYaw, plantLastTime = -1f, plantStill, normSpeed;
        bool plantStanding, locoNow;
        int stepFoot = -1; float stepT, stepYawFrom; Vector3 stepFrom;
        const float StanceEnd = 0.62f, FlatFrom = 0.11f, FlatTo = 0.35f;   // of the cycle, from this foot's heel strike (ns_rig.foot_path)
        const float MaxReach = 0.30f, MaxTwist = 55f, StepTime = 0.36f;

        void PlantFeet(Vector3 clipL, Vector3 clipR)
        {
            float dt = Time.deltaTime;
            var now = mover.localToWorldMatrix; float yaw = mover.eulerAngles.y;
            Vector3 moved = (Vector3)now.GetColumn(3) - (Vector3)plantPrev.GetColumn(3); moved.y = 0f;
            // first frame, back in view after being culled, carried somewhere else, riding: nothing to hold on to
            if (plantLastTime < 0f || Time.time - plantLastTime > 0.25f || dt <= 1e-5f || moved.sqrMagnitude > 0.25f || passenger)
            {
                for (int i = 0; i < 2; i++) { plantOff[i] = Vector3.zero; plantYaw[i] = plantLift[i] = 0f; plantHeld[i] = false; }
                stepFoot = -1; plantStanding = false;
                plantPrev = now; plantPrevYaw = yaw; plantLastTime = Time.time;
                return;
            }
            float dYaw = Mathf.DeltaAngle(plantPrevYaw, yaw);
            bool walking = locoNow && loopState == null && normSpeed >= 0.3f;
            Vector3 fwd = mover.forward; fwd.y = 0f; fwd.Normalize();
            if (walking)
            {
                plantStanding = false; stepFoot = -1;
                for (int i = 0; i < 2; i++)
                {
                    var clip = i == 0 ? clipL : clipR;
                    float ph = i == 0 ? cyclePhase : Mathf.Repeat(cyclePhase + 0.5f, 1f);
                    plantLift[i] *= Mathf.Exp(-20f * dt);
                    if (ph > FlatFrom && ph < FlatTo)
                    {
                        if (!plantHeld[i]) { plantAnchor[i] = clip + plantOff[i]; plantHeld[i] = true; }
                        plantOff[i] = plantAnchor[i] - clip; plantYaw[i] -= dYaw;
                    }
                    else
                    {
                        plantHeld[i] = false;
                        if (ph < StanceEnd)
                        {
                            // how the body's own movement carried this point of it since the last frame, less the
                            // walking forwards that the clip already shows as the foot moving back under the body
                            Vector3 carried = clip - plantPrev.MultiplyPoint3x4(mover.InverseTransformPoint(clip));
                            plantOff[i] -= carried - fwd * (speed * dt); plantYaw[i] -= dYaw;
                        }
                        else { float k = Mathf.Exp(-14f * dt); plantOff[i] *= k; plantYaw[i] *= k; }
                    }
                }
            }
            else
            {
                if (!plantStanding)
                {
                    plantStanding = true; stepFoot = -1; plantStill = 0f;
                    plantAnchor[0] = clipL + plantOff[0]; plantAnchor[1] = clipR + plantOff[1];
                    plantHeld[0] = plantHeld[1] = true;
                }
                bool busy = moved.magnitude / dt > 0.05f || Mathf.Abs(dYaw) / dt > 5f;
                plantStill = busy ? 0f : plantStill + dt;
                for (int i = 0; i < 2; i++)
                {
                    var clip = i == 0 ? clipL : clipR;
                    if (i == stepFoot)
                    {
                        stepT += dt / StepTime;
                        // lift first, then move, then put down: the sole does not travel while it is on the floor
                        float u = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.18f, 0.82f, stepT));
                        Vector3 lead = moved / dt * 0.12f;                       // a body still moving: step ahead of it
                        plantOff[i] = Vector3.Lerp(stepFrom, lead, u);
                        plantYaw[i] = Mathf.Lerp(stepYawFrom, 0f, u);
                        plantLift[i] = Mathf.Sin(Mathf.PI * Mathf.Clamp01(stepT)) * 0.055f;
                        if (stepT >= 1f) { plantAnchor[i] = clip + plantOff[i]; plantLift[i] = 0f; stepFoot = -1; }
                    }
                    else
                    {
                        plantOff[i] = plantAnchor[i] - clip; plantYaw[i] -= dYaw;
                        plantLift[i] *= Mathf.Exp(-20f * dt);
                    }
                }
                if (stepFoot < 0)
                {
                    // how far each foot is from where the body wants it: metres, a twisted foot counted as 4 mm per degree
                    float e0 = Flat(plantOff[0]) + Mathf.Abs(plantYaw[0]) * 0.004f, e1 = Flat(plantOff[1]) + Mathf.Abs(plantYaw[1]) * 0.004f;
                    int worst = e0 >= e1 ? 0 : 1; float e = Mathf.Max(e0, e1);
                    if (e > 0.15f || (plantStill > 0.35f && e > 0.06f))
                    {
                        stepFoot = worst; stepT = 0f; stepFrom = plantOff[worst]; stepYawFrom = plantYaw[worst];
                    }
                }
            }
            for (int i = 0; i < 2; i++)
            {
                plantOff[i].y = 0f;
                var clip = i == 0 ? clipL : clipR;
                // a leg is only so long: past that the foot has to give (and is anchored again where it then is)
                if (plantOff[i].sqrMagnitude > MaxReach * MaxReach)
                {
                    plantOff[i] = plantOff[i].normalized * MaxReach;
                    if (plantHeld[i] && i != stepFoot) plantAnchor[i] = clip + plantOff[i];
                }
                plantYaw[i] = Mathf.Clamp(plantYaw[i], -MaxTwist, MaxTwist);
            }
            plantPrev = now; plantPrevYaw = yaw; plantLastTime = Time.time;
        }

        static float Flat(Vector3 v) => Mathf.Sqrt(v.x * v.x + v.z * v.z);

        /// <summary>One-shot gesture (PickUp, PlaceItems, Pay, LookAround, OpenDoor) or looping state (Talk, Phone, Wait, Browse, Sit).</summary>
        public void Play(string state, float fade = 0.25f)
        {
            if (!anim || !anim.HasState(0, Animator.StringToHash(state))) return;
            anim.CrossFadeInFixedTime(state, fade, 0);
            loopState = IsLoop(state) ? state : null;
        }

        public void StopLoop(float fade = 0.3f)
        {
            if (loopState == null || !anim) return;
            loopState = null;
            anim.CrossFadeInFixedTime(carrying ? "Carry" : "Locomotion", fade, 0);
        }

        public bool Looping(string state) => loopState == state;

        public static bool IsLoop(string s) => s == "Talk" || s == "Phone" || s == "Wait" || s == "Browse" || s == "Sit";

        public void LookAt(Transform target, float weight = 1f) { lookTarget = target; lookWeight = weight; }

        public void SetCarrying(bool on)
        {
            carrying = on;
            if (!anim) return;
            anim.CrossFadeInFixedTime(on ? "Carry" : "Locomotion", 0.3f, 0);
        }
    }
}
