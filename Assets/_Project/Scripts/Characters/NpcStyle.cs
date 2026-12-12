using UnityEngine;

namespace NightShift.Characters
{
    /// <summary>
    /// The posture a character carries on top of the shared animation clips (values from
    /// BlenderSource/Characters/Python/animation_manager.py): Frau Kälin stoops, Zgraggen keeps his chin up, the
    /// man in the green raincoat does not swing his arms. Applied after animation and foot IK, so feet stay planted.
    /// </summary>
    [DefaultExecutionOrder(200)]
    public class NpcStyle : MonoBehaviour
    {
        public float lean, head, tilt;
        [Range(0f, 1.3f)] public float arms = 1f;
        public float pace = 1f;

        Animator anim;
        NpcAnimator na;
        Transform spine, chest, neck, headBone, armL, armR, foreL, foreR;
        Quaternion armL0, armR0;

        void Start()
        {
            anim = GetComponent<Animator>();
            na = GetComponent<NpcAnimator>();
            if (!anim || !anim.isHuman) { enabled = false; return; }
            spine = anim.GetBoneTransform(HumanBodyBones.Spine);
            chest = anim.GetBoneTransform(HumanBodyBones.Chest);
            neck = anim.GetBoneTransform(HumanBodyBones.Neck);
            headBone = anim.GetBoneTransform(HumanBodyBones.Head);
            armL = anim.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            armR = anim.GetBoneTransform(HumanBodyBones.RightUpperArm);
        }

        void LateUpdate()
        {
            if (!anim) return;
            var right = transform.right;
            if (Mathf.Abs(lean) > 0.01f)
            {
                if (spine) spine.rotation = Quaternion.AngleAxis(lean * 0.5f, right) * spine.rotation;
                if (chest) chest.rotation = Quaternion.AngleAxis(lean * 0.5f, right) * chest.rotation;
                // the head stays level over a bent back
                if (neck) neck.rotation = Quaternion.AngleAxis(-lean * 0.6f, right) * neck.rotation;
            }
            if (headBone && (Mathf.Abs(head) > 0.01f || Mathf.Abs(tilt) > 0.01f))
                headBone.rotation = Quaternion.AngleAxis(head, right) * Quaternion.AngleAxis(tilt, transform.forward) * headBone.rotation;
            if ((arms < 0.99f || arms > 1.01f) && (na == null || na.StateName == "Locomotion"))
            {
                // scale the arm swing about the body's side-to-side axis: 0 = arms hang still
                Damp(armL, right); Damp(armR, right);
            }
        }

        void Damp(Transform arm, Vector3 right)
        {
            if (!arm) return;
            // swing = how far the upper arm points forward/backward of straight down
            Vector3 dir = arm.GetChild(0) ? (arm.GetChild(0).position - arm.position).normalized : -transform.up;
            Vector3 flat = Vector3.ProjectOnPlane(dir, right);
            float swing = Vector3.SignedAngle(-transform.up, flat, right);
            arm.rotation = Quaternion.AngleAxis(swing * (arms - 1f), right) * arm.rotation;
        }
    }
}
