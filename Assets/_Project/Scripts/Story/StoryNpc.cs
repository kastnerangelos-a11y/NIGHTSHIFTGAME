using System.Collections;
using System.Collections.Generic;
using NightShift.Audio;
using NightShift.Player;
using NightShift.Shift;
using NightShift.UI;
using UnityEngine;

namespace NightShift.Story
{
    /// <summary>
    /// A named person outside the customer flow (Sandra at the handover, Walter on the pier): stands, idles,
    /// walks a route, and starts a conversation when the player comes close.
    /// </summary>
    public class StoryNpc : MonoBehaviour
    {
        public CustomerProfile Profile { get; private set; }
        public string Conversation;
        public float TalkRadius = 3.2f;
        public bool Talking { get; private set; }
        public bool Talked => !string.IsNullOrEmpty(Conversation) && NightShift.SaveSystem.SaveManager.HasFlag("talked_" + Conversation);
        public System.Action OnTalked;

        private Transform legL, legR, armL, armR, head, player;
        private float phase, idleSeed;
        private bool walking;
        private NpcBody body;
        public NpcBody Body => body;

        public static StoryNpc Spawn(CustomerProfile p, Vector3 pos, Quaternion rot, Material mat, string conversation)
        {
            var go = new GameObject("StoryNpc_" + p.name);
            go.layer = Customer.NpcLayer;
            go.transform.SetPositionAndRotation(pos, rot);
            var n = go.AddComponent<StoryNpc>();
            n.Profile = p; n.Conversation = conversation;
            var b = NpcBody.Build(go.transform, p, mat, Customer.NpcLayer);
            n.body = b;
            n.legL = b.legL; n.legR = b.legR; n.armL = b.armL; n.armR = b.armR; n.head = b.head;
            var col = go.AddComponent<CapsuleCollider>();
            col.height = p.height; col.radius = 0.24f; col.center = Vector3.up * p.height / 2;
            n.idleSeed = Random.value * 10f;
            return n;
        }

        private void Start()
        {
            var pc = FindFirstObjectByType<FirstPersonController>();
            if (pc) player = pc.transform;
        }

        private void Update()
        {
            if (!walking && head && (body == null || !body.Rigged)) head.localRotation = Quaternion.Euler(Mathf.Sin(Time.time * 0.3f + idleSeed) * 3f, Mathf.Sin(Time.time * 0.23f + idleSeed) * 18f, 0);
            if (Talking || walking || Talked || string.IsNullOrEmpty(Conversation) || player == null) return;
            if (DialogueUI.Active || HUD.ReaderOpen || PauseMenu.IsPaused) return;
            if (Vector3.Distance(player.position, transform.position) > TalkRadius) return;
            StartCoroutine(Talk());
        }

        private IEnumerator Talk()
        {
            Talking = true;
            var to = player.position - transform.position; to.y = 0;
            if (to.sqrMagnitude > 0.01f) yield return Face(to);
            var cam = Camera.main;
            if (body?.anim && cam) { body.anim.LookAt(cam.transform, 0.9f); body.anim.Play("Talk", 0.3f); }
            if (DialogueUI.Play(Conversation, transform))
                while (DialogueUI.Active) { body?.face?.Speak(0.2f); yield return null; }
            if (body?.anim) { body.anim.StopLoop(); body.anim.lookWeight = 0.3f; }
            Talking = false;
            OnTalked?.Invoke();
        }

        private NpcMover mover;
        public NpcMover Mover => mover;

        private NpcMover EnsureMover()
        {
            if (mover == null) mover = NpcMover.Attach(gameObject, Profile.walkSpeed, Profile.height, body != null ? body.root : null);
            return mover;
        }

        public IEnumerator Face(Vector3 forward)
        {
            // eased turn; works with or without a navmesh under the character
            forward.y = 0;
            if (forward.sqrMagnitude < 1e-4f) yield break;
            if (mover != null) { yield return mover.Face(forward); yield break; }
            var q = Quaternion.LookRotation(forward); float rate = 0f;
            while (true)
            {
                float ang = Quaternion.Angle(transform.rotation, q);
                if (ang < 1.5f) break;
                rate = Mathf.MoveTowards(rate, Mathf.Min(150f, 20f + ang * 3.2f), 420f * Time.deltaTime);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, q, rate * Time.deltaTime);
                yield return null;
            }
        }

        /// <summary>Walks through the given points on the navmesh (doors are opened, obstacles walked round).</summary>
        public IEnumerator Walk(List<Vector3> pts)
        {
            walking = true;
            var m = EnsureMover();
            for (int i = 0; i < pts.Count; i++)
            {
                bool last = i == pts.Count - 1;
                yield return m.GoTo(pts[i], last ? 0.15f : 0.5f, last);
                if (m.Last != NpcMover.Result.Reached)
                {
                    // could not get there: wait a little and try once more, then stay put rather than cross anything
                    yield return new WaitForSeconds(2f);
                    yield return m.GoTo(pts[i], last ? 0.15f : 0.5f, last);
                    if (m.Last != NpcMover.Result.Reached) break;
                }
            }
            walking = false;
        }

        private void LateUpdate()
        {
            // primitive fallback figure only
            if (body == null || body.Rigged || mover == null || mover.Agent == null) return;
            float sp = mover.Agent.velocity.magnitude;
            if (sp > 0.05f)
            {
                phase += Time.deltaTime * sp * 5.2f;
                float a = Mathf.Sin(phase) * 26f;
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
