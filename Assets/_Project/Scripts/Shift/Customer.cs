using System.Collections;
using System.Collections.Generic;
using NightShift.Audio;
using NightShift.Player;
using NightShift.UI;
using NightShift.World;
using UnityEngine;

namespace NightShift.Shift
{
    /// <summary>
    /// A customer: walks in on the navmesh, browses, joins the line, waits at the counter for the player to ring
    /// them up, then leaves (on foot or back to their car). Every step is a planned path; nothing is crossed.
    /// </summary>
    public class Customer : MonoBehaviour
    {
        public static readonly List<Customer> All = new List<Customer>();
        public const int NpcLayer = 2; // Ignore Raycast: interaction and ground rays pass through NPCs
        private static readonly int GroundMask = ~(1 << NpcLayer);

        public CustomerProfile Profile { get; private set; }
        public List<ShopItem> Basket { get; private set; }
        public bool AtCounter { get; private set; }
        public bool Served { get; private set; }
        public CustomerCar Car { get; private set; }

        private Transform legL, legR, armL, armR, head;
        private NpcBody body;
        private float phase;
        private Transform player;

        private void OnEnable() => All.Add(this);
        private void OnDisable() => All.Remove(this);

        public void MarkServed() => Served = true;

        // ------------------------------------------------------------------ spawning

        public static Customer Spawn(CustomerProfile p, Vector3 position, Quaternion rotation, Material mat, CustomerCar car)
        {
            var go = new GameObject("Customer_" + p.name);
            go.layer = NpcLayer;
            go.transform.SetPositionAndRotation(position, rotation);
            var c = go.AddComponent<Customer>();
            c.Profile = p; c.Car = car;
            c.Basket = new List<ShopItem>();
            if (p.fuelLitres > 0) c.Basket.Add(ShopCatalog.Fuel(p.pump, p.fuelLitres));
            foreach (var id in p.basket) if (ShopCatalog.Items.TryGetValue(id, out var it)) c.Basket.Add(it);
            c.BuildBody(mat);
            var col = go.AddComponent<CapsuleCollider>();
            col.height = p.height; col.radius = 0.24f; col.center = Vector3.up * p.height / 2;
            return c;
        }

        private void BuildBody(Material mat)
        {
            var b = NpcBody.Build(transform, Profile, mat, NpcLayer);
            body = b;
            legL = b.legL; legR = b.legR; armL = b.armL; armR = b.armR; head = b.head;
        }

        // ------------------------------------------------------------------ behaviour

        private NpcMover mover;
        public NpcMover Mover => mover;
        /// <summary>What this customer is doing (debug overlay, tests).</summary>
        public string Stage { get; private set; } = "arriving";
        /// <summary>True once the whole visit ran to its end (served or not) and the customer is on the way out.</summary>
        public bool Leaving { get; private set; }

        // people waiting for the till, front first; slot 0 stands at the "Queue" point, the rest line up behind
        private static readonly List<Customer> Line = new List<Customer>();
        private const float LineSpacing = 0.85f;
        public static int QueueLength => Line.Count;
        private static Customer tillOwner;

        private static Vector3 LineSlot(ShopNav nav, int i)
        {
            var q = nav.Get("Queue");
            if (!q) return nav.P("Queue");
            var back = -q.forward; back.y = 0; back.Normalize();
            var p = q.position + back * (LineSpacing * i);
            return UnityEngine.AI.NavMesh.SamplePosition(p, out var hit, 0.8f, UnityEngine.AI.NavMesh.AllAreas) ? hit.position : q.position;
        }

        private IEnumerator Start()
        {
            var pc = FindFirstObjectByType<FirstPersonController>();
            if (pc) player = pc.transform;
            var nav = ShopNav.Instance;
            if (nav == null) { Destroy(gameObject); yield break; }
            var p = Profile;
            // everyone walks a little differently
            mover = NpcMover.Attach(gameObject, p.walkSpeed * Random.Range(0.92f, 1.08f), p.height, body.root);
            if (!mover.OnNavMesh) { Leaving = true; yield return new WaitForSeconds(1f); FinishDeparture(); yield break; }
            Vector3 origin = transform.position;

            // into the shop: the only way in is the sliding door, and the navmesh knows it
            Stage = "walking in";
            yield return mover.GoTo(nav.P("DoorIn"));
            if (mover.Last != NpcMover.Result.Reached)
            {
                // closed or blocked: stand there a moment like anyone would, then give up and go
                Stage = "cannot get in";
                yield return mover.GoTo(nav.P("DoorOut"));                   // up to the door, as far as one can get
                var inside = nav.P("DoorIn") - transform.position;
                yield return mover.Face(inside);
                body.anim?.Play("LookAround", 0.3f);
                yield return new WaitForSeconds(4f);
                yield return mover.GoTo(nav.P("DoorIn"));
                if (mover.Last != NpcMover.Result.Reached) { yield return Depart(nav, origin); yield break; }
            }

            // browse
            Stage = "browsing";
            var spots = nav.All("Browse");
            for (int i = 0; i < p.browseStops && spots.Count > 0; i++)
            {
                var spot = spots[Random.Range(0, spots.Count)];
                spots.Remove(spot);
                yield return mover.GoTo(spot.position);
                if (mover.Last != NpcMover.Result.Reached) continue;        // someone is in the way: try another shelf
                yield return mover.Face(spot.forward);
                body.anim?.Play("Browse", 0.35f);
                float look = Random.Range(3f, 6f);
                for (float t = 0; t < look; t += Time.deltaTime)
                {
                    head.localRotation = Quaternion.Euler(Mathf.Sin(t * 0.9f) * 6f + 8f, Mathf.Sin(t * 0.6f) * 35f, 0);
                    yield return null;
                }
                head.localRotation = Quaternion.identity;
                if (body.anim) { body.anim.StopLoop(); body.anim.Play("PickUp", 0.2f); yield return new WaitForSeconds(1.6f); }
            }

            // queue: join the line, move up as it shortens, step to the counter when it is free
            Stage = "queueing";
            var reg = CashRegister.Instance;
            Line.Add(this);
            int slot = -1; float idleFor = 0f, nextFidget = Random.Range(4f, 9f);
            while (true)
            {
                int mine = Line.IndexOf(this);
                bool counterFree = (reg == null || !reg.Busy) && (tillOwner == null || tillOwner == this);
                if (mine == 0 && counterFree) break;
                int want = counterFree ? mine - 1 : mine;                   // the front of the line waits at slot 0 while someone is being served
                want = Mathf.Max(0, want);
                if (want != slot)
                {
                    slot = want;
                    body.anim?.StopLoop();
                    yield return mover.GoTo(LineSlot(nav, slot));
                    var q = nav.Get("Queue");
                    if (q) yield return mover.Face(q.forward);
                    idleFor = 0f;
                }
                // waiting: look around, check the phone, shift weight - not all at once and not all the same
                idleFor += Time.deltaTime;
                if (idleFor > nextFidget && body.anim)
                {
                    idleFor = 0f; nextFidget = Random.Range(6f, 13f);
                    float r = Random.value;
                    body.anim.Play(r < 0.4f ? "LookAround" : r < 0.7f ? "Wait" : "Phone", 0.4f);
                }
                yield return null;
            }
            Line.Remove(this);
            tillOwner = this;                                           // the till is mine until I turn to leave
            body.anim?.StopLoop();
            Stage = "to counter";
            yield return mover.GoTo(nav.P("Counter"));
            if (mover.Last != NpcMover.Result.Reached)
            {
                yield return new WaitForSeconds(2f);
                yield return mover.GoTo(nav.P("Counter"));
                if (mover.Last != NpcMover.Result.Reached) { yield return Depart(nav, origin); yield break; }
            }
            yield return mover.Face(nav.Get("Counter") ? nav.Get("Counter").forward : transform.forward);

            Stage = "at counter";
            AtCounter = true;
            reg?.CustomerArrived(this);
            if (body.anim)
            {
                body.anim.Play("PlaceItems", 0.2f);
                var cam = Camera.main;
                if (cam && !p.strange) body.anim.LookAt(cam.transform, 0.85f);
                else if (cam) body.anim.LookAt(cam.transform, 1f);       // they stare
            }
            bool talk = !string.IsNullOrEmpty(p.conversation) && Story.DialogueDatabase.Exists(p.conversation)
                        && !SaveSystem.SaveManager.HasFlag("talked_" + p.conversation);
            if (!talk)
            {
                Say(p.greeting);
                if (!string.IsNullOrEmpty(p.request)) { yield return new WaitForSeconds(2.2f); Say(p.request, 5f); }
            }

            float waited = 0f; bool nagged = false; float shift = Random.Range(7f, 14f);
            while (!Served && waited < p.patience)
            {
                // regulars talk to you once you're behind the till
                if (talk && player != null && Vector3.Distance(player.position, transform.position) < 3.4f && !DialogueUI.Active && !HUD.ReaderOpen)
                {
                    if (DialogueUI.Play(p.conversation, transform))
                    {
                        talk = false;
                        body.anim?.Play("Talk", 0.3f);
                        while (DialogueUI.Active) { body.face?.Speak(0.2f); yield return null; }
                        body.anim?.StopLoop();
                        waited = Mathf.Min(waited, p.patience * 0.3f);
                    }
                }
                waited += Time.deltaTime;
                if (!nagged && waited > p.patience * 0.45f && !DialogueUI.Active) { nagged = true; Say(p.nag); }
                if (!p.strange && body.anim && waited > shift && !DialogueUI.Active)
                {
                    shift = waited + Random.Range(9f, 17f);
                    body.anim.Play(Random.value < 0.5f ? "Wait" : "LookAround", 0.5f);   // shifts weight, glances round
                }
                if (!p.strange && !body.Rigged) head.localRotation = Quaternion.Euler(0, Mathf.Sin(Time.time * 0.4f) * 20f, 0);
                yield return null;
            }
            AtCounter = false;
            head.localRotation = Quaternion.identity;
            if (body.anim) { body.anim.StopLoop(); body.anim.lookWeight = 0f; }
            if (Served && body.anim) { body.anim.Play("Pay", 0.2f); yield return new WaitForSeconds(2.4f); }
            if (!Served)
            {
                Say(p.angry);
                reg?.CustomerLeft(this);
                ShiftManager.Instance?.CustomerWalkedOut();
            }
            else
            {
                yield return new WaitForSeconds(0.8f);
                if (string.IsNullOrEmpty(p.conversation)) Say(p.farewell);
            }
            yield return Depart(nav, origin);
        }

        private void OnDestroy() { Line.Remove(this); if (tillOwner == this) tillOwner = null; }

        /// <summary>Out through the door and back to the car, or away down the road they came from.</summary>
        private IEnumerator Depart(ShopNav nav, Vector3 origin)
        {
            Leaving = true; Stage = "leaving";
            Line.Remove(this);
            if (tillOwner == this) tillOwner = null;
            if (Car != null)
            {
                for (int tries = 0; tries < 4; tries++)
                {
                    yield return mover.GoTo(Car.DoorPoint, 0.35f);
                    if (mover.Last == NpcMover.Result.Reached) break;
                    Stage = "waiting to leave";
                    yield return new WaitForSeconds(3f);
                }
                if (mover.Last != NpcMover.Result.Reached) NavLog.Fail(name, "could not get back to the car; getting in from where they stand", transform.position);
                Car.CustomerReturned();
                Destroy(gameObject);
                yield break;
            }
            for (int tries = 0; tries < 4; tries++)
            {
                yield return mover.GoTo(origin, 0.4f);
                if (mover.Last == NpcMover.Result.Reached) break;
                Stage = "waiting to leave";
                yield return new WaitForSeconds(3f);
            }
            FinishDeparture();
        }

        /// <summary>Nobody vanishes in front of the player: gone only once out of sight or far away.</summary>
        private void FinishDeparture()
        {
            StartCoroutine(Vanish());
            IEnumerator Vanish()
            {
                Stage = "gone";
                float t = 0f;
                var cam = Camera.main;
                while (t < 90f && cam != null)
                {
                    var to = transform.position + Vector3.up - cam.transform.position;
                    bool far = to.magnitude > 45f;
                    bool behind = Vector3.Dot(cam.transform.forward, to.normalized) < 0.2f;
                    bool hidden = Physics.Linecast(cam.transform.position, transform.position + Vector3.up * 1.2f, Weather.Shelter.SolidMask, QueryTriggerInteraction.Ignore);
                    if (far || behind || hidden) break;
                    t += 0.25f; yield return new WaitForSeconds(0.25f);
                }
                Destroy(gameObject);
            }
        }
        private void Say(string line, float seconds = 4f)
        {
            if (string.IsNullOrEmpty(line)) return;
            if (player != null && Vector3.Distance(player.position, transform.position) > 14f) return;
            HUD.Subtitle(Profile.name, line, seconds);
            body?.face?.Speak(Mathf.Min(seconds, 0.6f + line.Length * 0.055f));
        }

        private void Update()
        {
            // primitive fallback figure only (no rigged model): swing the limbs with the real walking speed
            if (body == null || body.Rigged || mover == null || mover.Agent == null) return;
            float speed = mover.Agent.velocity.magnitude;
            if (speed > 0.05f)
            {
                phase += Time.deltaTime * speed * 5.2f;
                float a = Mathf.Sin(phase) * 28f;
                legL.localRotation = Quaternion.Euler(a, 0, 0); legR.localRotation = Quaternion.Euler(-a, 0, 0);
                armL.localRotation = Quaternion.Euler(-a * 0.7f, 0, 3f); armR.localRotation = Quaternion.Euler(a * 0.7f, 0, -3f);
            }
            else
            {
                legL.localRotation = legR.localRotation = Quaternion.identity;
                armL.localRotation = Quaternion.Euler(0, 0, 3f); armR.localRotation = Quaternion.Euler(0, 0, -3f);
            }
        }
    }
}
