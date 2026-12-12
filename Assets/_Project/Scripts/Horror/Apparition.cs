using System;
using NightShift.Audio;
using NightShift.Shift;
using UnityEngine;

namespace NightShift.Horror
{
    /// <summary>
    /// A figure that is only there for as long as the rules allow it. Built from the same primitives as the
    /// customers so it reads as a person at a distance. Rules:
    ///   VanishWhenSeen   - disappears after the player has looked straight at it for seenSeconds
    ///   VanishWhenUnseen - waits to be seen, then is gone the moment the player looks away
    ///   CctvOnly         - on a layer the player camera never renders; only the security cameras see it
    ///   Manual           - stays until the director removes it
    /// Also gone when the player gets closer than vanishDistance, or after lifetime seconds.
    /// </summary>
    public class Apparition : MonoBehaviour
    {
        public enum Mode { VanishWhenSeen, VanishWhenUnseen, CctvOnly, Manual }
        public const int CctvLayer = 30;

        public Mode mode = Mode.VanishWhenSeen;
        public float seenSeconds = 1.2f;
        public float vanishDistance = 0f;
        public float lifetime = 120f;
        public bool facePlayer = true;
        public bool stingOnVanish = true;
        public float scare = 0.3f;
        public event Action<Apparition> Vanished;

        public bool HasBeenSeen { get; private set; }
        public float SeenTime { get; private set; }
        public NpcBody Body { get; private set; }

        private Camera cam;
        private float born, unseenFor;
        private bool gone;

        /// <summary>The girl from the flyer: grey hoodie, dark jeans, long dark wet hair, bare feet, black eyes.</summary>
        public static CustomerProfile GirlProfile() => new CustomerProfile
        {
            name = "?",
            jacket = new Color(0.55f, 0.56f, 0.57f), pants = new Color(0.1f, 0.11f, 0.15f),
            skin = new Color(0.82f, 0.82f, 0.8f), hair = new Color(0.04f, 0.035f, 0.03f),
            height = 1.62f, longHair = true, slim = true, barefoot = true, strange = true,
        };

        public static Apparition Spawn(CustomerProfile look, Vector3 position, Quaternion rotation, Material mat, Mode mode, int layer = Customer.NpcLayer)
        {
            var go = new GameObject("Apparition_" + look.name);
            go.layer = layer;
            go.transform.SetPositionAndRotation(position, rotation);
            var a = go.AddComponent<Apparition>();
            a.mode = mode;
            a.Body = NpcBody.Build(go.transform, look, mat, mode == Mode.CctvOnly ? CctvLayer : layer);
            a.Body.StandStill();
            a.Body.head.localRotation = Quaternion.Euler(8f, 0f, 0f); // head slightly lowered
            return a;
        }

        private void Start()
        {
            born = Time.time;
            cam = Camera.main;
        }

        private void Update()
        {
            if (gone) return;
            if (cam == null) cam = Camera.main;
            if (cam == null) return;

            if (facePlayer)
            {
                var d = cam.transform.position - transform.position; d.y = 0;
                if (d.sqrMagnitude > 0.01f) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(d), 25f * Time.deltaTime);
            }

            if (lifetime > 0 && Time.time - born > lifetime) { Vanish(false); return; }
            float dist = Vector3.Distance(cam.transform.position, transform.position);
            if (vanishDistance > 0 && dist < vanishDistance) { Vanish(true); return; }
            if (mode == Mode.CctvOnly || mode == Mode.Manual) return;

            bool seen = IsVisibleTo(cam, transform.position + Vector3.up * 1.3f, 0.12f);
            if (seen) { HasBeenSeen = true; SeenTime += Time.deltaTime; unseenFor = 0f; Fear.Add(0.04f * Time.deltaTime); }
            else unseenFor += Time.deltaTime;

            if (mode == Mode.VanishWhenSeen && SeenTime >= seenSeconds) Vanish(true);
            else if (mode == Mode.VanishWhenUnseen && HasBeenSeen && unseenFor > 0.25f) Vanish(false);
        }

        /// <summary>Removes it. With a scare: sting + static flash; without: it is simply not there any more.</summary>
        public void Vanish(bool withScare)
        {
            if (gone) return;
            gone = true;
            if (withScare && scare > 0f) Fear.Scare(scare, stingOnVanish, true);
            else if (scare > 0f) Fear.Add(scare * 0.5f);
            Vanished?.Invoke(this);
            Destroy(gameObject);
        }

        /// <summary>
        /// True if point is inside the inner part of the viewport and nothing solid is between camera and point.
        /// Glass, triggers and NPCs don't block the view.
        /// </summary>
        public static bool IsVisibleTo(Camera cam, Vector3 point, float margin = 0.1f)
        {
            var vp = cam.WorldToViewportPoint(point);
            if (vp.z <= 0.1f || vp.x < margin || vp.x > 1 - margin || vp.y < margin * 0.5f || vp.y > 1 - margin * 0.5f) return false;
            var from = cam.transform.position;
            var dir = point - from;
            float dist = dir.magnitude;
            var hits = Physics.RaycastAll(from, dir / dist, dist - 0.3f, ~((1 << Customer.NpcLayer) | (1 << CctvLayer)), QueryTriggerInteraction.Ignore);
            foreach (var h in hits)
            {
                if (h.collider.name.IndexOf("Glass", StringComparison.OrdinalIgnoreCase) >= 0) continue;
                if (h.collider.GetComponentInParent<Player.FirstPersonController>() != null) continue;
                return false;
            }
            return true;
        }

        /// <summary>Something at your back: a whisper right behind the listener.</summary>
        public static void WhisperBehind(Transform listener, float volume = 0.7f)
        {
            SFX.PlayFar(ProceduralAudio.Whisper(), listener.position + Vector3.up * 1.6f - listener.forward * 0.8f, volume, 6f);
        }
    }
}
