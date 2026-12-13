using UnityEngine;

namespace NightShift.World
{
    /// <summary>
    /// A movable part of an environment asset (door, drawer, lid, flap). The pivot is the transform's origin, set on
    /// the real hinge or slide axis in Blender. Opening turns it about <see cref="axis"/> by <see cref="angle"/>
    /// degrees and / or moves it by <see cref="slide"/> (both in the part's parent space).
    /// </summary>
    public class EnvPart : MonoBehaviour
    {
        public string partName;
        public Vector3 axis = Vector3.up;
        public float angle;
        public Vector3 slide;
        public float duration = 0.55f;

        Quaternion closedRot;
        Vector3 closedPos;
        bool captured;
        float t, target;

        public bool IsOpen => target > 0.5f;
        /// <summary>0 = closed, 1 = fully open.</summary>
        public float Openness => t;

        void Awake() { Capture(); enabled = false; }

        void Capture()
        {
            if (captured) return;
            closedRot = transform.localRotation;
            closedPos = transform.localPosition;
            captured = true;
        }

        public void SetOpen(bool open, bool instant = false) => SetOpenness(open ? 1f : 0f, instant);

        /// <summary>Opens the part partially (0..1), e.g. a drawer that is only pulled half way.</summary>
        public void SetOpenness(float amount, bool instant = false)
        {
            Capture();
            target = Mathf.Clamp01(amount);
            if (instant || !Application.isPlaying) { t = target; Apply(); enabled = false; }
            else enabled = true;
        }

        public void Toggle() => SetOpen(!IsOpen);

        void Update()
        {
            t = Mathf.MoveTowards(t, target, Time.deltaTime / Mathf.Max(0.05f, duration));
            Apply();
            if (Mathf.Approximately(t, target)) enabled = false;
        }

        void Apply()
        {
            float s = Mathf.SmoothStep(0f, 1f, t);
            transform.localRotation = closedRot * Quaternion.AngleAxis(angle * s, axis);
            transform.localPosition = closedPos + slide * s;
        }
    }
}
