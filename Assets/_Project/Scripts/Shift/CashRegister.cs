using System.Collections;
using System.Text;
using NightShift.Audio;
using NightShift.Interaction;
using NightShift.UI;
using UnityEngine;

namespace NightShift.Shift
{
    /// <summary>
    /// The till. With a customer at the counter: [E] scans their items one by one (beep), then takes payment.
    /// Both screens (staff side and the customer pole display) are world-space text.
    /// After 03:00, with the shop empty, it is also where you count the cash.
    /// </summary>
    public class CashRegister : Interactable
    {
        public static CashRegister Instance { get; private set; }

        [SerializeField] private TextMesh staffScreen;
        [SerializeField] private TextMesh customerScreen;
        [SerializeField] private Transform drawer;
        [Tooltip("How far and where the drawer moves when it opens (its parent's local space).")]
        [SerializeField] private Vector3 drawerSlide = new Vector3(0, 0, -0.28f);

        public Customer Current { get; private set; }
        public bool Busy => Current != null;

        private int scanned;
        private bool counting;
        private float idleAt = -1f;

        private void Awake() => Instance = this;
        private void Start() => Idle();

        private float Total
        {
            get { float t = 0; if (Current != null) for (int i = 0; i < scanned; i++) t += Current.Basket[i].price; return t; }
        }

        public void CustomerArrived(Customer c) { Current = c; scanned = 0; idleAt = -1f; Show(); }
        public void CustomerLeft(Customer c) { if (Current == c) { Current = null; Idle(); } }

        private bool CanCount
        {
            get
            {
                var s = ShiftManager.Instance;
                return s != null && s.ClockedIn && ShiftManager.ShiftMinutes >= 300 && !s.IsDone("count") && Customer.All.Count == 0;
            }
        }

        public override string Prompt
        {
            get
            {
                if (counting) return "Counting...";
                if (Current != null && Current.AtCounter)
                    return scanned < Current.Basket.Count ? $"Scan: {Current.Basket[scanned].name}" : $"Take payment  (CHF {Total:0.00})";
                if (CanCount) return "Count the till";
                return "Till";
            }
        }

        public override bool CanInteract(PlayerInteractor interactor) => !counting;

        public override void Interact(PlayerInteractor interactor)
        {
            if (Current != null && Current.AtCounter)
            {
                if (scanned < Current.Basket.Count) { scanned++; SFX.Play(ProceduralAudio.Beep(), transform.position, 0.45f, 0.01f); Show(); }
                else TakePayment();
                return;
            }
            if (CanCount) { StartCoroutine(Count(interactor)); return; }
            if (Customer.All.Count > 0 && ShiftManager.ShiftMinutes >= 300 && ShiftManager.Instance != null && !ShiftManager.Instance.IsDone("count"))
                HUD.Notify("Not with customers in the shop.");
            else
                HUD.Notify("No one at the counter. The screen saver shows the Rigi in pixels.");
        }

        private void TakePayment()
        {
            var c = Current;
            float total = Total;
            var sb = new StringBuilder();
            if (c.Profile.paysCash)
            {
                float given = total <= 10 ? 10 : total <= 20 ? 20 : total <= 50 ? 50 : 100;
                sb.Append($"TOTAL  CHF {total,7:0.00}\nBAR    CHF {given,7:0.00}\nRÜCKGELD   {given - total,7:0.00}");
                SFX.Play(ProceduralAudio.Till(), transform.position, 0.6f);
                if (drawer) StartCoroutine(Drawer());
            }
            else
            {
                sb.Append($"TOTAL  CHF {total,7:0.00}\nKARTE  ... kontaktlos\nZAHLUNG OK");
                SFX.Play(ProceduralAudio.Beep(), transform.position, 0.4f, 0f);
            }
            if (staffScreen) staffScreen.text = sb.ToString();
            if (customerScreen) customerScreen.text = "MERCI!\nAUF WIEDERSEHEN";
            c.MarkServed();
            ShiftManager.Instance?.CustomerServed();
            Current = null;
            idleAt = Time.time + 5f;
        }

        private IEnumerator Drawer()
        {
            var closed = drawer.localPosition;
            var open = closed + drawerSlide;
            for (float t = 0; t < 0.15f; t += Time.deltaTime) { drawer.localPosition = Vector3.Lerp(closed, open, t / 0.15f); yield return null; }
            yield return new WaitForSeconds(2.2f);
            for (float t = 0; t < 0.3f; t += Time.deltaTime) { drawer.localPosition = Vector3.Lerp(open, closed, t / 0.3f); yield return null; }
            drawer.localPosition = closed;
            SFX.Play(ProceduralAudio.Click(), transform.position, 0.5f);
        }

        private IEnumerator Count(PlayerInteractor interactor)
        {
            counting = true;
            interactor.Controller.SetInputEnabled(false);
            if (drawer) StartCoroutine(Drawer());
            SFX.Play(ProceduralAudio.Till(), transform.position, 0.5f);
            if (staffScreen) staffScreen.text = "TILL COUNT\nCOUNTING...";
            yield return HUD.Fade(0.85f, 0.8f);
            yield return new WaitForSeconds(1.8f);
            yield return HUD.Fade(0f, 0.8f);
            interactor.Controller.SetInputEnabled(true);
            counting = false;
            ShiftManager.Instance?.Progress("count");
            HUD.Notify("CHF 1,284.50 in the drawer. The printout says 1,234.50. Fifty francs too much. You count again. Still fifty too much.");
            if (staffScreen) staffScreen.text = "TILL COUNT\nDIFFERENCE +50.00";
            idleAt = Time.time + 8f;
        }

        private void Update()
        {
            if (idleAt > 0f && Time.time > idleAt && Current == null && !counting) { idleAt = -1f; Idle(); }
        }

        private void Show()
        {
            if (Current == null) { Idle(); return; }
            var sb = new StringBuilder();
            int from = Mathf.Max(0, scanned - 4);
            for (int i = from; i < scanned; i++)
            {
                var it = Current.Basket[i];
                string n = it.name.Length > 22 ? it.name.Substring(0, 22) : it.name;
                sb.Append($"{n,-22} {it.price,6:0.00}\n");
            }
            if (scanned == 0) sb.Append("Artikel scannen...\n");
            sb.Append($"\nTOTAL CHF {Total,15:0.00}");
            if (staffScreen) staffScreen.text = sb.ToString();
            if (customerScreen)
                customerScreen.text = scanned > 0 ? $"{Current.Basket[scanned - 1].name}\nCHF {Total:0.00}" : "GRÜEZI";
        }

        private void Idle()
        {
            if (staffScreen) staffScreen.text = "RIGIBLICK  TILL 1\n\nReady.";
            if (customerScreen) customerScreen.text = "RIGIBLICK\nWillkommen";
        }

        /// <summary>Smoke test helper: rings up and takes payment for the waiting customer.</summary>
        public bool DebugServeCurrent()
        {
            if (Current == null || !Current.AtCounter) return false;
            while (scanned < Current.Basket.Count) { scanned++; }
            TakePayment();
            return true;
        }
    }
}
