using UnityEngine;

namespace NightShift.Characters
{
    /// <summary>Blinking (eyelid "Blink" shape key) and simple speech mouth movement ("MouthOpen" / "Smile").</summary>
    public class NpcFace : MonoBehaviour
    {
        public SkinnedMeshRenderer lids, head;
        public bool neverBlink;              // the ones who are not quite right
        int blink = -1, mouth = -1, smile = -1;
        float nextBlink, blinkT = -1f, talkUntil, talkPhase;

        public static NpcFace Find(Component c) => c ? c.GetComponentInChildren<NpcFace>() : null;

        void Start()
        {
            if (lids) blink = lids.sharedMesh.GetBlendShapeIndex("Blink");
            if (head) { mouth = head.sharedMesh.GetBlendShapeIndex("MouthOpen"); smile = head.sharedMesh.GetBlendShapeIndex("Smile"); }
            nextBlink = Time.time + Random.Range(1f, 4f);
        }

        /// <summary>Move the mouth for a while (called when the NPC's subtitle line is shown).</summary>
        public void Speak(float seconds) => talkUntil = Mathf.Max(talkUntil, Time.time + seconds);

        public void SetSmile(float w) { if (head && smile >= 0) head.SetBlendShapeWeight(smile, Mathf.Clamp01(w) * 100f); }

        void Update()
        {
            if (lids && blink >= 0 && !neverBlink)
            {
                if (blinkT < 0f && Time.time >= nextBlink) blinkT = 0f;
                if (blinkT >= 0f)
                {
                    blinkT += Time.deltaTime / 0.16f;
                    float w = blinkT < 0.5f ? blinkT * 2f : Mathf.Max(0f, 2f - blinkT * 2f);
                    lids.SetBlendShapeWeight(blink, w * 100f);
                    if (blinkT >= 1f)
                    {
                        blinkT = -1f;
                        lids.SetBlendShapeWeight(blink, 0f);
                        // occasionally a double blink
                        nextBlink = Time.time + (Random.value < 0.15f ? 0.25f : Random.Range(2.2f, 6f));
                    }
                }
            }
            if (head && mouth >= 0)
            {
                float target = 0f;
                if (Time.time < talkUntil)
                {
                    talkPhase += Time.deltaTime * Random.Range(9f, 14f);
                    target = Mathf.Abs(Mathf.Sin(talkPhase)) * (0.45f + 0.35f * Mathf.PerlinNoise(talkPhase * 0.3f, 0.5f));
                }
                float cur = head.GetBlendShapeWeight(mouth) / 100f;
                head.SetBlendShapeWeight(mouth, Mathf.Lerp(cur, target, 1f - Mathf.Exp(-18f * Time.deltaTime)) * 100f);
            }
        }
    }
}
