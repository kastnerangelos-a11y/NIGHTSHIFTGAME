using UnityEngine;

namespace NightShift.Shift
{
    /// <summary>
    /// A person in the world. Uses the rigged, animated Blender character (Resources/Characters/&lt;id&gt;.prefab, built by
    /// CharacterAssets) and falls back to a primitive figure only if that prefab is missing.
    /// The legL/legR/armL/armR/head transforms stay as pivots so older behaviour code keeps working: with a rigged model
    /// the limb pivots are ignored (the Animator walks), and the head pivot's rotation is applied to the real head bone.
    /// </summary>
    public class NpcBody
    {
        public Transform root, legL, legR, armL, armR, head;
        public NightShift.Characters.NpcAnimator anim;
        public NightShift.Characters.NpcFace face;
        public bool Rigged => anim != null;

        // anonymous customers of the random pool: ordinary people of the cast (BlenderSource/Characters/Python)
        static readonly string[] GenericPool = { "urs", "mirjam", "hana", "nico", "dario", "selin" };

        /// <summary>Which Blender character plays this profile (ids from character_registry.py).</summary>
        public static string ModelFor(CustomerProfile p)
        {
            if (!string.IsNullOrEmpty(p.model)) return p.model;
            string n = (p.name ?? "").ToLowerInvariant();
            if (n.Contains("sandra")) return "sandra";
            if (n.Contains("marco")) return "marco";
            if (n.Contains("zgraggen")) return "zgraggen";
            if (n.Contains("raincoat") || n.Contains("walter")) return "walter";
            if (n.Contains("grey coat")) return "greycoat";
            if (n.Contains("kälin") || n.Contains("kaelin")) return "kaelin";
            if (n.Contains("reto")) return "reto";
            if (n.Contains("ulrich") || n.Contains("bühler")) return "ulrich";
            if (n.Contains("goran")) return "goran";
            if (n.Contains("jasmin")) return "jasmin";
            if (n.Contains("lorry") || n.Contains("baker")) return "bruno";
            if (p.longHair && p.barefoot) return "lea";
            if (n.Contains("tradesman")) return "dario";
            if (n.Contains("nurse")) return "selin";
            if (n.Contains("jogger")) return "nico";
            int h = 0; foreach (char ch in n) h = h * 31 + ch;
            return GenericPool[Mathf.Abs(h) % GenericPool.Length];
        }
        static readonly System.Collections.Generic.Dictionary<string, GameObject> cache = new System.Collections.Generic.Dictionary<string, GameObject>();

        static GameObject Prefab(string id)
        {
            if (!cache.TryGetValue(id, out var go)) { go = Resources.Load<GameObject>("Characters/" + id); cache[id] = go; }
            return go;
        }

        /// <param name="layer">Layer for every part (2 = NPC / ignore raycast, 30 = CCTV-only).</param>
        public static NpcBody Build(Transform parent, CustomerProfile p, Material mat, int layer = Customer.NpcLayer)
        {
            var prefab = Prefab(ModelFor(p));
            if (prefab != null) return BuildRigged(parent, p, prefab, layer);
            return BuildPrimitive(parent, p, mat, layer);
        }

        static NpcBody BuildRigged(Transform parent, CustomerProfile p, GameObject prefab, int layer)
        {
            var b = new NpcBody();
            var go = Object.Instantiate(prefab, parent, false);
            go.name = "Body";
            // the model is built at its true height; profiles may ask for a slightly different one
            float modelH = 1.75f;
            var na = go.GetComponentInChildren<NightShift.Characters.NpcAnimator>();
            var anim = go.GetComponentInChildren<Animator>();
            if (anim && anim.isHuman)
            {
                var hd = anim.GetBoneTransform(HumanBodyBones.Head);
                if (hd) modelH = Mathf.Max(1.2f, hd.position.y - go.transform.position.y + 0.12f);
            }
            // characters of the MakeHuman pipeline are modelled at their true height (they carry a LODGroup)
            float s = go.GetComponentInChildren<LODGroup>() ? 1f : Mathf.Clamp(p.height / modelH, 0.92f, 1.08f);
            go.transform.localScale = Vector3.one * s;
            foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer;
            b.root = go.transform;
            Transform Pivot(string n) { var t = new GameObject(n).transform; t.SetParent(parent, false); t.gameObject.layer = layer; return t; }
            b.legL = Pivot("HipL"); b.legR = Pivot("HipR"); b.armL = Pivot("ShoulderL"); b.armR = Pivot("ShoulderR");
            b.head = Pivot("HeadPivot");
            b.anim = na;
            b.face = go.GetComponentInChildren<NightShift.Characters.NpcFace>();
            if (na) { na.mover = parent; na.headDummy = b.head; }
            if (p.strange)
            {
                // the quiet ones: black eyes, they never blink
                if (b.face) b.face.neverBlink = true;
                foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                {
                    var mats = r.sharedMaterials;
                    for (int i = 0; i < mats.Length; i++)
                        if (mats[i] && (mats[i].name.EndsWith("_Eye") || mats[i].name.EndsWith("_Eyes")))
                        {
                            var mpb = new MaterialPropertyBlock();
                            r.GetPropertyBlock(mpb, i);
                            mpb.SetColor("_Color", new Color(0.02f, 0.02f, 0.02f));
                            r.SetPropertyBlock(mpb, i);
                        }
                }
            }
            return b;
        }

        static NpcBody BuildPrimitive(Transform parent, CustomerProfile p, Material mat, int layer)
        {
            var b = new NpcBody();
            float s = p.height / 1.76f;
            var root = new GameObject("Body").transform; root.SetParent(parent, false); root.localScale = Vector3.one * s;
            root.gameObject.layer = layer;
            b.root = root;
            Transform Part(string n, PrimitiveType t, Transform par, Vector3 pos, Vector3 scale, Color c, Vector3? euler = null)
            {
                var g = GameObject.CreatePrimitive(t);
                g.name = n; g.layer = layer;
                Object.Destroy(g.GetComponent<Collider>());
                g.transform.SetParent(par, false);
                g.transform.localPosition = pos; g.transform.localScale = scale;
                if (euler.HasValue) g.transform.localEulerAngles = euler.Value;
                var r = g.GetComponent<Renderer>();
                r.sharedMaterial = mat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                var mpb = new MaterialPropertyBlock(); mpb.SetColor("_Color", c); r.SetPropertyBlock(mpb);
                return g.transform;
            }
            Transform Pivot(string n, Vector3 pos) { var t = new GameObject(n).transform; t.SetParent(root, false); t.localPosition = pos; t.gameObject.layer = layer; return t; }

            b.legL = Pivot("HipL", new Vector3(-0.1f, 0.9f, 0)); b.legR = Pivot("HipR", new Vector3(0.1f, 0.9f, 0));
            Color shoe = p.barefoot ? p.skin * 0.92f : new Color(0.08f, 0.08f, 0.08f);
            foreach (var leg in new[] { b.legL, b.legR })
            {
                Part("Leg", PrimitiveType.Cube, leg, new Vector3(0, -0.43f, 0), new Vector3(0.15f, 0.86f, 0.17f), p.pants);
                Part("Shoe", PrimitiveType.Cube, leg, new Vector3(0, -0.86f, 0.05f), new Vector3(p.barefoot ? 0.1f : 0.14f, 0.07f, p.barefoot ? 0.22f : 0.27f), shoe);
            }
            Part("Hips", PrimitiveType.Cube, root, new Vector3(0, 0.93f, 0), new Vector3(0.38f, 0.16f, 0.22f), p.pants);
            Part("Torso", PrimitiveType.Cube, root, new Vector3(0, 1.2f, 0), new Vector3(p.slim ? 0.36f : 0.44f, 0.56f, p.slim ? 0.2f : 0.25f), p.jacket);
            Part("Collar", PrimitiveType.Cube, root, new Vector3(0, 1.47f, 0), new Vector3(0.3f, 0.06f, 0.2f), p.jacket * 0.85f);
            if (!p.slim) Part("Zip", PrimitiveType.Cube, root, new Vector3(0, 1.2f, 0.126f), new Vector3(0.02f, 0.52f, 0.005f), p.jacket * 0.6f);
            if (p.longCoat) // raincoat skirt down to the knees
                Part("CoatSkirt", PrimitiveType.Cube, root, new Vector3(0, 0.72f, 0), new Vector3(0.46f, 0.5f, 0.27f), p.jacket * 0.95f);
            float shoulder = p.slim ? 0.25f : 0.29f;
            b.armL = Pivot("ShoulderL", new Vector3(-shoulder, 1.44f, 0)); b.armR = Pivot("ShoulderR", new Vector3(shoulder, 1.44f, 0));
            foreach (var arm in new[] { b.armL, b.armR })
            {
                Part("Arm", PrimitiveType.Cube, arm, new Vector3(0, -0.3f, 0), new Vector3(p.slim ? 0.1f : 0.12f, 0.6f, p.slim ? 0.11f : 0.13f), p.jacket);
                Part("Hand", PrimitiveType.Sphere, arm, new Vector3(0, -0.64f, 0), new Vector3(0.09f, 0.11f, 0.09f), p.skin);
            }
            Part("Neck", PrimitiveType.Cylinder, root, new Vector3(0, 1.52f, 0), new Vector3(0.1f, 0.05f, 0.1f), p.skin);
            b.head = Pivot("Head", new Vector3(0, 1.66f, 0));
            var head = b.head;
            Part("Skull", PrimitiveType.Sphere, head, Vector3.zero, new Vector3(0.21f, 0.25f, 0.23f), p.skin);
            Part("Nose", PrimitiveType.Cube, head, new Vector3(0, -0.01f, 0.115f), new Vector3(0.03f, 0.05f, 0.04f), p.skin * 0.95f);
            Color eye = p.strange ? new Color(0.01f, 0.01f, 0.01f) : new Color(0.1f, 0.08f, 0.06f);
            float eyeSize = p.strange ? 0.042f : 0.025f;
            Part("EyeL", PrimitiveType.Sphere, head, new Vector3(-0.045f, 0.025f, 0.1f), Vector3.one * eyeSize, eye);
            Part("EyeR", PrimitiveType.Sphere, head, new Vector3(0.045f, 0.025f, 0.1f), Vector3.one * eyeSize, eye);
            Part("Mouth", PrimitiveType.Cube, head, new Vector3(0, -0.065f, 0.105f), new Vector3(0.06f, 0.01f, 0.01f), p.skin * 0.7f);
            if (p.hood) Part("Hood", PrimitiveType.Sphere, head, new Vector3(0, 0.02f, -0.025f), new Vector3(0.26f, 0.29f, 0.28f), p.jacket * 0.9f);
            else if (p.beanie) Part("Beanie", PrimitiveType.Sphere, head, new Vector3(0, 0.07f, -0.01f), new Vector3(0.225f, 0.17f, 0.24f), p.hair);
            else if (p.cap)
            {
                Part("Cap", PrimitiveType.Sphere, head, new Vector3(0, 0.07f, -0.005f), new Vector3(0.22f, 0.15f, 0.235f), p.hair);
                Part("Visor", PrimitiveType.Cube, head, new Vector3(0, 0.05f, 0.14f), new Vector3(0.18f, 0.015f, 0.1f), p.hair);
            }
            else Part("Hair", PrimitiveType.Sphere, head, new Vector3(0, 0.05f, -0.02f), new Vector3(0.225f, 0.21f, 0.235f), p.hair);
            if (p.longHair)
            {
                // straight, wet-looking hair down past the shoulders, and two strands hanging over the face
                Part("HairBack", PrimitiveType.Cube, head, new Vector3(0, -0.16f, -0.08f), new Vector3(0.22f, 0.42f, 0.07f), p.hair);
                Part("HairSideL", PrimitiveType.Cube, head, new Vector3(-0.1f, -0.1f, 0f), new Vector3(0.04f, 0.32f, 0.16f), p.hair);
                Part("HairSideR", PrimitiveType.Cube, head, new Vector3(0.1f, -0.1f, 0f), new Vector3(0.04f, 0.32f, 0.16f), p.hair);
                Part("StrandL", PrimitiveType.Cube, head, new Vector3(-0.035f, -0.02f, 0.117f), new Vector3(0.03f, 0.2f, 0.01f), p.hair);
                Part("StrandR", PrimitiveType.Cube, head, new Vector3(0.05f, -0.04f, 0.116f), new Vector3(0.025f, 0.16f, 0.01f), p.hair);
            }
            if (p.glasses)
            {
                Part("GlassL", PrimitiveType.Cube, head, new Vector3(-0.045f, 0.025f, 0.118f), new Vector3(0.05f, 0.035f, 0.005f), new Color(0.05f, 0.05f, 0.05f));
                Part("GlassR", PrimitiveType.Cube, head, new Vector3(0.045f, 0.025f, 0.118f), new Vector3(0.05f, 0.035f, 0.005f), new Color(0.05f, 0.05f, 0.05f));
            }
            return b;
        }

        /// <summary>Arms hanging straight, legs together: the way people never stand.</summary>
        public void StandStill()
        {
            if (anim) { anim.footIK = true; return; }
            legL.localRotation = legR.localRotation = Quaternion.identity;
            armL.localRotation = armR.localRotation = Quaternion.identity;
        }
    }
}
