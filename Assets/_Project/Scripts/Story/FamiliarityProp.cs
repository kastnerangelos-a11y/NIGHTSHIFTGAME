using UnityEngine;

namespace NightShift.Story
{
    /// <summary>
    /// A prop that is subtly different on the nights where its change key is active (DailyChanges):
    /// moved, turned, hidden, or only there that night. You only notice because it is always the same otherwise.
    /// </summary>
    public class FamiliarityProp : MonoBehaviour
    {
        public string changeKey;
        public enum Kind { Move, ShowOnlyWhenActive, HideWhenActive }
        public Kind kind = Kind.Move;
        public Vector3 changedLocalPosition;
        public Vector3 changedLocalEuler;

        public bool Applied { get; private set; }

        private Vector3 originalPos, originalEuler;
        private bool stored;

        private void Awake() { originalPos = transform.localPosition; originalEuler = transform.localEulerAngles; stored = true; }

        private void Start() => Apply(DailyChanges.IsActive(changeKey));

        public void Apply(bool active)
        {
            Applied = active;
            switch (kind)
            {
                case Kind.Move:
                    if (active) { transform.localPosition = changedLocalPosition; transform.localEulerAngles = changedLocalEuler; }
                    else if (stored) { transform.localPosition = originalPos; transform.localEulerAngles = originalEuler; }
                    break;
                case Kind.ShowOnlyWhenActive: gameObject.SetActive(active); break;
                case Kind.HideWhenActive: gameObject.SetActive(!active); break;
            }
        }
    }
}
