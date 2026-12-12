using NightShift.Characters;
using NightShift.Interaction;
using UnityEngine;

namespace NightShift.Player
{
    /// <summary>
    /// The protagonist's body in first person (Resources/Characters/player, built by the Blender character pipeline).
    ///  - Looking down shows chest, arms, legs and feet; they walk with the same animation system as everybody else.
    ///  - The head is not drawn for the player's camera (so nothing clips into the view), but a second, shadow-only
    ///    copy keeps the complete silhouette for shadows.
    ///  - The hands act: the right hand reaches for whatever is used (doors, products, till, coffee machine, clock),
    ///    both hands hold carried things, one hand holds the phone, both hold the scooter's handlebars.
    /// There is no third-person view. Added automatically by FirstPersonController.
    /// </summary>
    public class PlayerBody : MonoBehaviour
    {
        const int BodyLayer = 2;                 // Ignore Raycast: the body never blocks interaction rays
        const float Back = 0.13f;                // the body stands slightly behind the eye point

        FirstPersonController fpc;
        PlayerInteractor interactor;
        Camera cam;
        GameObject visible, shadow;
        Animator anim, shadowAnim;
        NpcAnimator na, shadowNa;
        PlayerBodyIK ik;
        Transform head;
        Renderer[] visibleRenderers;
        bool sitting;
        float lookBack;

        public bool Built => visible != null;
        public Animator BodyAnimator => anim;
        /// <summary>0..1: how far the right hand is stretched out towards something right now (for tests).</summary>
        public float ReachWeight => ik ? ik.RightWeight : 0f;
        public float LeftWeight => ik ? ik.LeftWeight : 0f;

        void Start()
        {
            fpc = GetComponent<FirstPersonController>();
            interactor = GetComponent<PlayerInteractor>();
            cam = GetComponentInChildren<Camera>();
            var prefab = Resources.Load<GameObject>("Characters/player");
            if (prefab == null || cam == null) { enabled = false; return; }
            visible = Make(prefab, "PlayerBody", false);
            shadow = Make(prefab, "PlayerBodyShadow", true);
            anim = visible.GetComponentInChildren<Animator>();
            shadowAnim = shadow.GetComponentInChildren<Animator>();
            na = visible.GetComponentInChildren<NpcAnimator>();
            shadowNa = shadow.GetComponentInChildren<NpcAnimator>();
            if (anim && anim.isHuman) head = anim.GetBoneTransform(HumanBodyBones.Head);
            if (anim) { ik = anim.gameObject.AddComponent<PlayerBodyIK>(); ik.Init(this, anim, cam.transform, transform); }
            if (shadowAnim) { var sik = shadowAnim.gameObject.AddComponent<PlayerBodyIK>(); sik.Init(this, shadowAnim, cam.transform, transform); sik.follow = ik; }
            visibleRenderers = visible.GetComponentsInChildren<Renderer>(true);
        }

        GameObject Make(GameObject prefab, string name, bool shadowOnly)
        {
            var go = Instantiate(prefab, transform);
            go.name = name;
            go.transform.localPosition = new Vector3(0, 0, -Back);
            go.transform.localRotation = Quaternion.identity;
            foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = BodyLayer;
            var lg = go.GetComponentInChildren<LODGroup>();
            if (lg) lg.ForceLOD(shadowOnly ? 1 : 0);
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                r.shadowCastingMode = shadowOnly ? UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly : UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = !shadowOnly;
                if (r is SkinnedMeshRenderer s) s.updateWhenOffscreen = true;     // the camera sits inside the bounds
            }
            var face = go.GetComponentInChildren<NpcFace>();
            if (face) face.enabled = false;
            var n = go.GetComponentInChildren<NpcAnimator>();
            if (n) { n.mover = transform; n.lookWeight = 0f; }
            var a = go.GetComponentInChildren<Animator>();
            if (a) a.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            return go;
        }

        void Update()
        {
            if (!visible) return;
            bool riding = World.ScooterRide.Active != null && World.ScooterRide.Active.Riding;
            bool seated = riding || Mathf.Abs(fpc.SeatedOffset) > 0.05f;
            if (seated != sitting)
            {
                sitting = seated;
                foreach (var n in new[] { na, shadowNa })
                {
                    if (!n) continue;
                    if (sitting) n.Play("Sit", 0.2f); else n.StopLoop(0.2f);
                }
            }
            // crouching brings the eye down into the chest: the body is not drawn then (its shadow still is)
            bool show = !fpc.IsCrouching;
            if (visibleRenderers != null && visibleRenderers.Length > 0 && visibleRenderers[0] && visibleRenderers[0].enabled != show)
                foreach (var r in visibleRenderers) if (r) r.enabled = show;
            // bending the neck to look down brings the eyes forward of the chest: the body moves back under the
            // camera, so the view shows legs and feet instead of the inside of the collar
            float down = Mathf.Clamp01(-cam.transform.forward.y);
            lookBack = Mathf.Lerp(lookBack, 0.11f * down, 1f - Mathf.Exp(-10f * Time.deltaTime));
            visible.transform.localPosition = new Vector3(0, 0, -(Back + lookBack));
            bool carrying = interactor != null && interactor.Held != null;
            if (ik)
            {
                ik.riding = riding;
                ik.holding = carrying;
                ik.phone = Phone.PhoneUI.IsOpen;
                if (interactor != null && interactor.Focused != null && Input.GetKeyDown(KeyCode.E) && fpc.InputEnabled)
                    ik.Reach(interactor.Focused.transform.position);
            }
        }

        /// <summary>Stretch the right hand towards a point (used by the interactor and by tests).</summary>
        public void ReachFor(Vector3 worldPoint) { if (ik) ik.Reach(worldPoint); }

        void LateUpdate()
        {
            // no head in front of the eye: the first-person copy is headless, the shadow copy is complete
            if (head) head.localScale = Vector3.one * 0.0001f;
        }
    }

    /// <summary>Hand IK of the first-person body. Lives on the Animator's object (OnAnimatorIK is sent there).</summary>
    public class PlayerBodyIK : MonoBehaviour
    {
        PlayerBody body;
        Animator anim;
        Transform eye, root;
        public PlayerBodyIK follow;              // the shadow copy repeats the visible body's hands
        public bool riding, holding, phone;
        Vector3 reachPoint, rPos, lPos;
        float reachT = -1f, rW, lW;
        public float RightWeight => rW;
        public float LeftWeight => lW;
        public Vector3 RightTarget => rPos;
        public Vector3 LeftTarget => lPos;
        const float ReachTime = 0.75f;

        public void Init(PlayerBody b, Animator a, Transform eyeT, Transform rootT) { body = b; anim = a; eye = eyeT; root = rootT; }

        public void Reach(Vector3 worldPoint) { reachPoint = worldPoint; reachT = 0f; }

        void Update()
        {
            if (follow) return;
            float rTarget = 0f, lTarget = 0f;
            Vector3 r = rPos, l = lPos;
            if (riding)
            {
                r = root.TransformPoint(new Vector3(0.27f, 0.98f, 0.40f)); l = root.TransformPoint(new Vector3(-0.27f, 0.98f, 0.40f));
                rTarget = lTarget = 1f;
            }
            else if (holding)
            {
                r = eye.TransformPoint(new Vector3(0.17f, -0.36f, 0.36f)); l = eye.TransformPoint(new Vector3(-0.17f, -0.36f, 0.36f));
                rTarget = lTarget = 1f;
            }
            else if (phone)
            {
                r = eye.TransformPoint(new Vector3(0.10f, -0.24f, 0.30f));
                rTarget = 1f;
            }
            if (reachT >= 0f)
            {
                reachT += Time.deltaTime / ReachTime;
                float w = Mathf.Sin(Mathf.Clamp01(reachT) * Mathf.PI);
                // within arm's length of the right shoulder, towards the thing
                Vector3 shoulder = root.TransformPoint(new Vector3(0.18f, 1.42f, 0f));
                Vector3 d = reachPoint - shoulder;
                Vector3 hand = shoulder + Vector3.ClampMagnitude(d, 0.62f);
                r = rTarget > 0f ? Vector3.Lerp(r, hand, w) : hand;
                rTarget = Mathf.Max(rTarget, w);
                if (reachT >= 1f) reachT = -1f;
            }
            float k = 1f - Mathf.Exp(-12f * Time.deltaTime);
            rPos = rW < 0.02f ? r : Vector3.Lerp(rPos, r, 1f - Mathf.Exp(-25f * Time.deltaTime));
            lPos = lW < 0.02f ? l : Vector3.Lerp(lPos, l, 1f - Mathf.Exp(-25f * Time.deltaTime));
            rW = Mathf.Lerp(rW, rTarget, k);
            lW = Mathf.Lerp(lW, lTarget, k);
        }

        void OnAnimatorIK(int layer)
        {
            if (!anim) return;
            var src = follow ? follow : this;
            anim.SetIKPositionWeight(AvatarIKGoal.RightHand, src.rW);
            anim.SetIKPositionWeight(AvatarIKGoal.LeftHand, src.lW);
            if (src.rW > 0.01f)
            {
                anim.SetIKPosition(AvatarIKGoal.RightHand, src.rPos);
                anim.SetIKRotation(AvatarIKGoal.RightHand, Quaternion.LookRotation(eye.forward, eye.up) * Quaternion.Euler(0, 0, -80f));
                anim.SetIKRotationWeight(AvatarIKGoal.RightHand, src.rW * 0.7f);
            }
            else anim.SetIKRotationWeight(AvatarIKGoal.RightHand, 0f);
            if (src.lW > 0.01f)
            {
                anim.SetIKPosition(AvatarIKGoal.LeftHand, src.lPos);
                anim.SetIKRotation(AvatarIKGoal.LeftHand, Quaternion.LookRotation(eye.forward, eye.up) * Quaternion.Euler(0, 0, 80f));
                anim.SetIKRotationWeight(AvatarIKGoal.LeftHand, src.lW * 0.7f);
            }
            else anim.SetIKRotationWeight(AvatarIKGoal.LeftHand, 0f);
        }
    }
}
