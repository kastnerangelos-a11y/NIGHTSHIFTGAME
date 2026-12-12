using System.Collections;
using NightShift.Apartment;
using NightShift.Audio;
using NightShift.Player;
using NightShift.SaveSystem;
using NightShift.UI;
using UnityEngine;
using UnityEngine.UI;

namespace NightShift.Story
{
    /// <summary>
    /// New game, Night 1: Robin wakes in the armchair in front of the TV (weather forecast, rain on the window).
    /// Looking around and standing up are taught by doing; the phone buzzes in the bedroom with Marco's message;
    /// the game's title fades in the first time Robin looks out of the living-room window.
    /// Apartment scene, [Managers].
    /// </summary>
    public class OpeningSequence : MonoBehaviour
    {
        public static OpeningSequence Instance { get; private set; }
        public static bool Running { get; private set; }

        [SerializeField] private Vector3 wakePosition = new Vector3(1.05f, 0.05f, 5.55f);   // edge of the bed
        [SerializeField] private float wakeYaw = 115f;
        [SerializeField] private Vector3 windowPoint = new Vector3(3.2f, 1.5f, 7f);

        private CanvasGroup titleGroup;
        private bool titleShown;
        private float sinceStand = -1f;

        private void Awake() { Instance = this; BuildTitle(); }
        private void OnDestroy() { if (Instance == this) { Instance = null; Running = false; } }

        /// <summary>
        /// Focused restructure: wake up, the phone buzzes (Marco: shift at 22:00), stand up, take the keys, leave.
        /// No TV, no chores. About fifteen seconds before you have control.
        /// </summary>
        public IEnumerator Play()
        {
            Running = true;
            var player = FindFirstObjectByType<FirstPersonController>();

            // sitting on the edge of the bed, just woken up
            if (player)
            {
                player.Teleport(wakePosition, wakeYaw);
                player.SeatedOffset = 0.62f;
                player.SpeedMultiplier = 0f;
            }
            yield return HUD.Fade(1f, 0.05f);
            yield return new WaitForSeconds(0.8f);
            yield return HUD.Fade(0.5f, 1.4f);
            yield return HUD.Fade(0.9f, 0.4f);
            yield return HUD.Fade(0f, 1.8f);
            if (player) player.SetInputEnabled(true);

            // the phone buzzes in your pocket
            SFX.Play2D(ProceduralAudio.PhoneBuzz(), 0.6f);
            MessageDirector_SendFirst();
            Journal.Discover("p_marco", silent: true);
            yield return new WaitForSeconds(1.0f);
            ControlHints.Show("phone", ControlHints.Key("Tab") + "  Read the message", 8f);
            yield return WaitOr(() => NightShift.Phone.PhoneUI.IsOpen, 6f);
            yield return WaitOr(() => !NightShift.Phone.PhoneUI.IsOpen, 20f);

            ControlHints.Show("move", ControlHints.Key("W A S D") + "  Get up", 10f);
            yield return WaitOr(() => Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.D), 12f);

            // stand up
            if (player)
            {
                SFX.Play2D(ProceduralAudio.Cloth(), 0.4f);
                for (float t = 0; t < 1f; t += Time.deltaTime / 0.8f)
                {
                    player.SeatedOffset = Mathf.Lerp(0.62f, 0f, Mathf.SmoothStep(0f, 1f, t));
                    yield return null;
                }
                player.SeatedOffset = 0f;
                player.SpeedMultiplier = 1f;
            }
            HUD.Notify("21:15. Keys from the bowl by the door, then off to the Rigiblick.");
            SaveManager.SetFlag("opening_done");
            sinceStand = 0f;
            Running = false;
        }
        private void Update()
        {
            if (sinceStand < 0f || titleShown) return;
            sinceStand += Time.deltaTime;
            var cam = Camera.main;
            if (cam == null) return;
            // the title appears the first time you look out of the window (or after a minute, wherever you are)
            var to = windowPoint - cam.transform.position;
            bool looking = to.magnitude < 3.2f && Vector3.Angle(cam.transform.forward, to) < 25f;
            if (looking || sinceStand > 60f) { titleShown = true; StartCoroutine(TitleReveal()); }
        }

        private IEnumerator TitleReveal()
        {
            SFX.Play2D(ProceduralAudio.Drone(), 0.14f);
            for (float t = 0; t < 1f; t += Time.deltaTime / 3f) { titleGroup.alpha = Mathf.SmoothStep(0f, 1f, t); yield return null; }
            titleGroup.alpha = 1f;
            yield return new WaitForSeconds(3.5f);
            for (float t = 0; t < 1f; t += Time.deltaTime / 3f) { titleGroup.alpha = 1f - Mathf.SmoothStep(0f, 1f, t); yield return null; }
            titleGroup.alpha = 0f;
            SaveManager.SetFlag("title_revealed");
        }

        private float lookAccum;
        private bool LookedAround()
        {
            lookAccum += Mathf.Abs(Input.GetAxisRaw("Mouse X")) + Mathf.Abs(Input.GetAxisRaw("Mouse Y"));
            return lookAccum > 25f;
        }

        private static IEnumerator WaitOr(System.Func<bool> done, float timeout)
        {
            for (float t = 0; t < timeout && !done(); t += Time.deltaTime) yield return null;
        }

        private static void BuzzPhone()
        {
            foreach (var p in FindObjectsByType<BelongingPickup>(FindObjectsSortMode.None))
                if (p.Belonging == Belongings.Phone && p.gameObject.activeInHierarchy)
                { SFX.PlayFar(ProceduralAudio.PhoneBuzz(), p.transform.position, 0.8f, 14f); return; }
            SFX.Play2D(ProceduralAudio.PhoneBuzz(), 0.5f);
        }

        private static void MessageDirector_SendFirst() => NightShift.Phone.MessageDirector.Send("n1_marco");

        private void BuildTitle()
        {
            var canvas = UIKit.Canvas(transform, "Title Canvas", 40);
            var col = new GameObject("Title", typeof(RectTransform)).GetComponent<RectTransform>();
            col.SetParent(canvas.transform, false);
            col.anchorMin = col.anchorMax = new Vector2(0.5f, 0.5f); col.sizeDelta = new Vector2(1600, 300);
            titleGroup = col.gameObject.AddComponent<CanvasGroup>();
            titleGroup.alpha = 0f;
            var t = UIKit.Label(col, "N I G H T     S H I F T", 78, 1600, TextAnchor.MiddleCenter, new Color(0.9f, 0.88f, 0.8f));
            t.rectTransform.anchoredPosition = new Vector2(0, 30); t.rectTransform.sizeDelta = new Vector2(1600, 100);
            t.GetComponent<Shadow>().effectDistance = new Vector2(3, -3);
            var s = UIKit.Label(col, "Merlischachen  ·  December", 20, 1000, TextAnchor.MiddleCenter, new Color(0.62f, 0.6f, 0.53f));
            s.rectTransform.anchoredPosition = new Vector2(0, -40);
        }
    }
}
