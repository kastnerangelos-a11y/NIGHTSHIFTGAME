using UnityEngine;

namespace NightShift.Characters
{
    /// <summary>
    /// The face of a Blender character: blinking, a resting expression, mood expressions that fade in and out,
    /// and speech (viseme shape keys V_AA / V_E / V_O / V_U / V_MBP / V_FV when the mesh has them, otherwise the
    /// plain "MouthOpen" key). Shape key names come from BlenderSource/Characters/Python/face_builder.py.
    /// </summary>
    public class NpcFace : MonoBehaviour
    {
        public SkinnedMeshRenderer lids, head;
        public bool neverBlink;              // the ones who are not quite right
        [Tooltip("Expression the face returns to (from the character registry), e.g. Friendly 0.35.")]
        public string[] restNames = new string[0];
        public float[] restWeights = new float[0];

        public static readonly string[] Expressions = { "Smile", "Friendly", "Tired", "Confused", "Nervous", "Surprised", "Concerned", "Annoyed", "Stare", "Grin" };
        static readonly string[] Visemes = { "V_AA", "V_E", "V_O", "V_U", "V_MBP", "V_FV" };

        int blink = -1, mouth = -1;
        int[] exprIdx, visIdx;
        float[] exprCur, exprTarget, visCur;
        float nextBlink, blinkT = -1f, talkUntil, talkPhase, moodUntil, nextViseme;
        int viseme = -1;
        bool hasVisemes;

        public static NpcFace Find(Component c) => c ? c.GetComponentInChildren<NpcFace>() : null;

        void Awake() => Init();

        void Init()
        {
            if (exprIdx != null) return;
            var m = head ? head.sharedMesh : null;
            if (lids) blink = lids.sharedMesh.GetBlendShapeIndex("Blink");
            mouth = m ? m.GetBlendShapeIndex("MouthOpen") : -1;
            exprIdx = new int[Expressions.Length]; exprCur = new float[Expressions.Length]; exprTarget = new float[Expressions.Length];
            for (int i = 0; i < Expressions.Length; i++) exprIdx[i] = m ? m.GetBlendShapeIndex(Expressions[i]) : -1;
            visIdx = new int[Visemes.Length]; visCur = new float[Visemes.Length];
            for (int i = 0; i < Visemes.Length; i++) { visIdx[i] = m ? m.GetBlendShapeIndex(Visemes[i]) : -1; hasVisemes |= visIdx[i] >= 0; }
            ApplyRest();
            for (int i = 0; i < exprCur.Length; i++) exprCur[i] = exprTarget[i];
            nextBlink = Time.time + Random.Range(1f, 4f);
        }

        void ApplyRest()
        {
            for (int i = 0; i < exprTarget.Length; i++) exprTarget[i] = 0f;
            for (int k = 0; k < restNames.Length && k < restWeights.Length; k++)
            {
                int i = System.Array.IndexOf(Expressions, restNames[k]);
                if (i >= 0) exprTarget[i] = restWeights[k];
            }
        }

        public bool Has(string expression) { Init(); int i = System.Array.IndexOf(Expressions, expression); return i >= 0 && exprIdx[i] >= 0; }

        /// <summary>Move the mouth for a while (called when the NPC's subtitle line is shown).</summary>
        public void Speak(float seconds) => talkUntil = Mathf.Max(talkUntil, Time.time + seconds);

        /// <summary>Show an expression for some seconds, then return to the resting face.</summary>
        public void Express(string expression, float weight = 1f, float seconds = 3f)
        {
            Init();
            ApplyRest();
            int i = System.Array.IndexOf(Expressions, expression);
            if (i >= 0) exprTarget[i] = Mathf.Clamp01(weight);
            moodUntil = Time.time + seconds;
        }

        public void SetSmile(float w)
        {
            Init();
            exprTarget[0] = Mathf.Clamp01(w);
            moodUntil = float.MaxValue;
        }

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
            if (!head) return;
            if (moodUntil > 0f && Time.time > moodUntil) { moodUntil = 0f; ApplyRest(); }
            float k = 1f - Mathf.Exp(-6f * Time.deltaTime);
            for (int i = 0; i < exprIdx.Length; i++)
            {
                if (exprIdx[i] < 0 || Mathf.Abs(exprCur[i] - exprTarget[i]) < 0.002f) continue;
                exprCur[i] = Mathf.Lerp(exprCur[i], exprTarget[i], k);
                head.SetBlendShapeWeight(exprIdx[i], exprCur[i] * 100f);
            }
            bool talking = Time.time < talkUntil;
            float open = 0f;
            if (talking)
            {
                talkPhase += Time.deltaTime * Random.Range(9f, 14f);
                open = Mathf.Abs(Mathf.Sin(talkPhase)) * (0.45f + 0.35f * Mathf.PerlinNoise(talkPhase * 0.3f, 0.5f));
                if (hasVisemes && Time.time >= nextViseme)
                {
                    viseme = Random.Range(0, Visemes.Length);
                    nextViseme = Time.time + Random.Range(0.07f, 0.16f);
                }
            }
            else viseme = -1;
            float kv = 1f - Mathf.Exp(-22f * Time.deltaTime);
            if (hasVisemes)
            {
                for (int i = 0; i < visIdx.Length; i++)
                {
                    if (visIdx[i] < 0) continue;
                    float t = i == viseme ? 0.55f + 0.4f * open : 0f;
                    if (visCur[i] < 0.002f && t == 0f) continue;
                    visCur[i] = Mathf.Lerp(visCur[i], t, kv);
                    head.SetBlendShapeWeight(visIdx[i], visCur[i] * 100f);
                }
                open *= 0.35f;          // the visemes shape the mouth; the jaw only adds a little
            }
            if (mouth >= 0)
            {
                float cur = head.GetBlendShapeWeight(mouth) / 100f;
                if (cur > 0.002f || open > 0f)
                    head.SetBlendShapeWeight(mouth, Mathf.Lerp(cur, open, 1f - Mathf.Exp(-18f * Time.deltaTime)) * 100f);
            }
        }
    }
}
