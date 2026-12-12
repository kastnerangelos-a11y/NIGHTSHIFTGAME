using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using NightShift.Characters;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace NightShift.EditorTools
{
    /// <summary>
    /// Imports the Blender characters (BlenderSource/scripts/build_characters.py, build_anims.py):
    ///   • every Characters/&lt;id&gt;.fbx becomes a Humanoid (explicit bone mapping: bones carry Unity's human names),
    ///   • materials are generated from &lt;id&gt;.json (albedo / normal / smoothness) and remapped by name,
    ///   • Anims/NS_Anims.fbx provides the shared clips (retargeted onto every avatar),
    ///   • NS_Npc.controller: Locomotion blend tree (Idle ↔ Walk, time-scaled to ground speed), Carry, gestures,
    ///   • Resources/Characters/&lt;id&gt;.prefab with Animator + NpcAnimator + NpcFace, used by NpcBody at runtime.
    /// Batch: -executeMethod NightShift.EditorTools.CharacterAssets.Build
    /// </summary>
    public static class CharacterAssets
    {
        public const string Dir = "Assets/_Project/Art/Models/Characters";
        const string AnimFbx = Dir + "/Anims/NS_Anims.fbx";
        const string AnimMeta = Dir + "/Anims/NS_Anims.json";
        const string AnimRig = Dir + "/Anims/NS_AnimRig.fbx";
        const string MatDir = Dir + "/Materials";
        const string ControllerPath = Dir + "/NS_Npc.controller";
        public const string PrefabDir = "Assets/_Project/Resources/Characters";

        [MenuItem("NightShift/Characters/Import Blender Characters")]
        public static void Build()
        {
            AssetDatabase.Refresh();
            Directory.CreateDirectory(MatDir);
            Directory.CreateDirectory(PrefabDir);
            ImportTextures();
            var fbxs = Directory.GetFiles(Dir, "*.fbx").Select(p => p.Replace('\\', '/')).OrderBy(p => p)
                .Where(p => File.Exists(Path.ChangeExtension(p, ".json"))).ToList();
            foreach (var fbx in fbxs) ImportModel(fbx);
            // the clip library borrows a character's avatar so both sides share exactly the same T-pose definition
            // (Anims/NS_AnimRig.fbx is the skeleton the clips were authored on; the cast itself may use other proportions)
            string refFbx = File.Exists(AnimRig) ? AnimRig : fbxs.FirstOrDefault(p => p.EndsWith("/office.fbx")) ?? fbxs.FirstOrDefault();
            if (refFbx == AnimRig) MakeHumanoid(AnimRig, false).SaveAndReimport();
            var refAvatar = refFbx != null ? AssetDatabase.LoadAllAssetsAtPath(refFbx).OfType<Avatar>().FirstOrDefault() : null;
            ImportAnimations(refAvatar);
            var ctrl = BuildController();
            var report = new StringBuilder("[Characters] import report\n");
            foreach (var fbx in fbxs)
                report.AppendLine(BuildCharacter(fbx, ctrl));
            AssetDatabase.SaveAssets();
            Debug.Log(report.ToString());
        }

        // ------------------------------------------------------------------ textures

        static void ImportTextures()
        {
            foreach (var p in Directory.GetFiles(Dir + "/Textures", "*.png").Select(x => x.Replace('\\', '/')))
            {
                var ti = AssetImporter.GetAtPath(p) as TextureImporter;
                if (ti == null) continue;
                bool normal = p.EndsWith("_Normal.png");
                bool dirty = false;
                if (normal && ti.textureType != TextureImporterType.NormalMap) { ti.textureType = TextureImporterType.NormalMap; dirty = true; }
                if (!ti.mipmapEnabled) { ti.mipmapEnabled = true; dirty = true; }
                if (ti.anisoLevel < 4) { ti.anisoLevel = 4; dirty = true; }
                if (dirty) ti.SaveAndReimport();
            }
        }

        // ------------------------------------------------------------------ humanoid setup

        /// <summary>Local rotations that put an A-pose skeleton (MakeHuman bind pose) into Unity's T-pose: arms and fingers
        /// straight out to the sides, thumbs diagonally forward, legs straight down.</summary>
        static Dictionary<string, Quaternion> TPose(GameObject model)
        {
            var inst = Object.Instantiate(model);
            inst.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var all = inst.GetComponentsInChildren<Transform>(true).GroupBy(t => t.name).ToDictionary(g => g.Key, g => g.First());
            Transform T(string n) => all.TryGetValue(n, out var t) ? t : null;
            var res = new Dictionary<string, Quaternion>();
            var la = T("LeftUpperArm"); var ra = T("RightUpperArm");
            if (la && ra)
            {
                Vector3 right = (ra.position - la.position); right.y = 0; right.Normalize();
                Vector3 fwd = Vector3.Cross(right, Vector3.up).normalized;
                void Aim(string bone, string child, Vector3 dir)
                {
                    var b = T(bone); var c = T(child);
                    if (!b || !c) return;
                    var cur = (c.position - b.position).normalized;
                    b.rotation = Quaternion.FromToRotation(cur, dir.normalized) * b.rotation;
                }
                foreach (var (S, side) in new[] { ("Left", -right), ("Right", right) })
                {
                    Aim(S + "UpperArm", S + "LowerArm", side);
                    Aim(S + "LowerArm", S + "Hand", side);
                    Aim(S + "Hand", S + "MiddleProximal", side);
                    foreach (var f in new[] { "Index", "Middle", "Ring", "Little" })
                    {
                        Aim(S + f + "Proximal", S + f + "Intermediate", side);
                        Aim(S + f + "Intermediate", S + f + "Distal", side);
                    }
                    Aim(S + "ThumbProximal", S + "ThumbIntermediate", side + fwd);
                    Aim(S + "ThumbIntermediate", S + "ThumbDistal", side + fwd);
                    Aim(S + "UpperLeg", S + "LowerLeg", Vector3.down);
                    Aim(S + "LowerLeg", S + "Foot", Vector3.down);
                }
                foreach (var t in inst.GetComponentsInChildren<Transform>(true))
                    if (t != inst.transform) res[t.name] = t.localRotation;
            }
            Object.DestroyImmediate(inst);
            return res;
        }

        static HumanDescription Describe(GameObject model, GameObject poseRef = null, bool enforceTPose = false)
        {
            // optional: take the bind-pose rotations from another model with the same skeleton (positions stay this model's)
            var refRot = enforceTPose ? TPose(model) : new Dictionary<string, Quaternion>();
            if (poseRef)
                foreach (var t in poseRef.GetComponentsInChildren<Transform>(true))
                    if (t != poseRef.transform) refRot[t.name] = t.localRotation;
            var names = new HashSet<string>(model.GetComponentsInChildren<Transform>(true).Select(t => t.name));
            var human = new List<HumanBone>();
            foreach (var hn in HumanTrait.BoneName)
            {
                string bone = hn.Replace(" ", "");                 // "Left Thumb Proximal" -> "LeftThumbProximal"
                if (!names.Contains(bone)) continue;
                var hb = new HumanBone { humanName = hn, boneName = bone };
                hb.limit.useDefaultValues = true;
                human.Add(hb);
            }
            var skel = model.GetComponentsInChildren<Transform>(true)
                .Select(t => new SkeletonBone
                {
                    name = t.name, position = t.localPosition, scale = t.localScale,
                    rotation = refRot.TryGetValue(t.name, out var q) ? q : t.localRotation,
                }).ToArray();
            return new HumanDescription
            {
                human = human.ToArray(), skeleton = skel,
                upperArmTwist = 0.5f, lowerArmTwist = 0.5f, upperLegTwist = 0.5f, lowerLegTwist = 0.5f,
                armStretch = 0.05f, legStretch = 0.05f, feetSpacing = 0f, hasTranslationDoF = false,
            };
        }

        static ModelImporter MakeHumanoid(string path, bool importAnim, GameObject poseRef = null, bool enforceTPose = false)
        {
            var imp = (ModelImporter)AssetImporter.GetAtPath(path);
            imp.globalScale = 1f;
            imp.useFileScale = true;
            imp.importCameras = false;
            imp.importLights = false;
            imp.importBlendShapes = true;
            imp.importNormals = ModelImporterNormals.Import;
            imp.importTangents = ModelImporterTangents.CalculateMikk;
            imp.importAnimation = importAnim;
            // first pass as Generic to read the hierarchy in bind pose
            imp.animationType = ModelImporterAnimationType.Generic;
            imp.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
            imp.SaveAndReimport();
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            imp.animationType = ModelImporterAnimationType.Human;
            imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            imp.humanDescription = Describe(go, poseRef, enforceTPose);
            if (importAnim)
            {
                // diagnostics: does the clip library's default pose match the characters' T-pose?
                if (poseRef)
                {
                    var a = go.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "LeftUpperArm");
                    var b = poseRef.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "LeftUpperArm");
                    var h1 = go.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Hips");
                    var h2 = poseRef.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Hips");
                    if (a && b) Debug.Log($"[Characters] T-pose check LeftUpperArm: anims {a.localRotation.eulerAngles} vs character {b.localRotation.eulerAngles}; " +
                                          $"hips {h1?.localPosition} vs {h2?.localPosition}");
                }
            }
            return imp;
        }

        // ------------------------------------------------------------------ animation library

        static void ImportAnimations(Avatar source)
        {
            if (!File.Exists(AnimFbx)) { Debug.LogWarning("[Characters] no animation library at " + AnimFbx); return; }
            var meta = File.Exists(AnimMeta) ? MiniJson.Parse(File.ReadAllText(AnimMeta)) as Dictionary<string, object> : null;
            GameObject refModel = null;
            if (source != null) refModel = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GetAssetPath(source));
            var imp = MakeHumanoid(AnimFbx, true, refModel);
            imp.materialImportMode = ModelImporterMaterialImportMode.None;
            imp.animationCompression = ModelImporterAnimationCompression.Off;   // the gaits are baked per frame so planted feet stay planted
            imp.SaveAndReimport();
            var clips = new List<ModelImporterClipAnimation>();
            foreach (var take in imp.defaultClipAnimations)
            {
                string name = take.takeName.Split('|').Last();
                bool loop = true;
                if (meta != null && meta.TryGetValue(name, out var m) && m is Dictionary<string, object> md && md.TryGetValue("loop", out var l)) loop = (bool)l;
                take.name = name;
                take.loopTime = loop;
                take.loopPose = false;
                take.lockRootRotation = true;  take.keepOriginalOrientation = true;
                take.lockRootHeightY = true;   take.keepOriginalPositionY = true;
                take.lockRootPositionXZ = true; take.keepOriginalPositionXZ = true;
                take.heightFromFeet = false;
                clips.Add(take);
            }
            imp.clipAnimations = clips.ToArray();
            imp.SaveAndReimport();
        }

        static Dictionary<string, AnimationClip> Clips() =>
            AssetDatabase.LoadAllAssetsAtPath(AnimFbx).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview"))
                .GroupBy(c => c.name).ToDictionary(g => g.Key, g => g.First());

        // ------------------------------------------------------------------ controller

        static AnimatorController BuildController()
        {
            var clips = Clips();
            AssetDatabase.DeleteAsset(ControllerPath);
            var ctrl = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            ctrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
            ctrl.AddParameter(new AnimatorControllerParameter { name = "AnimSpeed", type = AnimatorControllerParameterType.Float, defaultFloat = 1f });
            var layers = ctrl.layers;
            layers[0].iKPass = true;
            ctrl.layers = layers;
            var sm = ctrl.layers[0].stateMachine;
            AnimationClip C(string n) => clips.TryGetValue(n, out var c) ? c : null;

            ctrl.AddParameter("Turn", AnimatorControllerParameterType.Float);
            // Speed (m/s, x) against Turn (0..1, y): standing, stepping round on the spot, strolling, walking, hurrying.
            // Each gait sits at the speed it was authored for, so the feet match the ground without stretching time.
            var loco = ctrl.CreateBlendTreeInController("Locomotion", out var tree, 0);
            tree.blendType = BlendTreeType.FreeformCartesian2D;
            tree.blendParameter = "Speed"; tree.blendParameterY = "Turn";
            if (C("Idle")) tree.AddChild(C("Idle"), new Vector2(0f, 0f));
            if (C("TurnStep")) tree.AddChild(C("TurnStep"), new Vector2(0f, 1f));
            if (C("WalkSlow")) tree.AddChild(C("WalkSlow"), new Vector2(NpcAnimator.SlowSpeed, 0f));
            if (C("Walk")) tree.AddChild(C("Walk"), new Vector2(NpcAnimator.WalkSpeed, 0f));
            if (C("WalkFast")) tree.AddChild(C("WalkFast"), new Vector2(NpcAnimator.FastSpeed, 0f));
            loco.speedParameterActive = true;
            loco.speedParameter = "AnimSpeed";
            loco.iKOnFeet = true;          // feet follow the authored foot paths on every body size
            sm.defaultState = loco;

            if (C("CarryWalk"))
            {
                var carry = sm.AddState("Carry");
                var bt = new BlendTree { name = "Carry", blendParameter = "Speed", useAutomaticThresholds = false, hideFlags = HideFlags.HideInHierarchy };
                AssetDatabase.AddObjectToAsset(bt, ctrl);
                bt.children = new[]
                {
                    new ChildMotion { motion = C("CarryWalk"), threshold = 0f, timeScale = 0.0001f },   // frozen: standing, holding the box
                    new ChildMotion { motion = C("CarryWalk"), threshold = NpcAnimator.CarrySpeed, timeScale = 1f },
                };
                carry.motion = bt;
                carry.iKOnFeet = true;
                carry.speedParameterActive = true;
                carry.speedParameter = "AnimSpeed";
            }
            foreach (var n in new[] { "Talk", "Phone", "Wait", "Browse", "Sit", "PickUp", "PlaceItems", "Pay", "LookAround", "OpenDoor" })
            {
                var clip = C(n);
                if (!clip) continue;
                var st = sm.AddState(n);
                st.motion = clip;
                if (!NpcAnimator.IsLoop(n))
                {
                    var t = st.AddTransition(loco);
                    t.hasExitTime = true; t.exitTime = 0.9f; t.duration = 0.25f; t.hasFixedDuration = true;
                }
            }
            EditorUtility.SetDirty(ctrl);
            return ctrl;
        }

        // ------------------------------------------------------------------ characters

        static Dictionary<string, object> Manifest(string fbx) =>
            MiniJson.Parse(File.ReadAllText(Path.ChangeExtension(fbx, ".json"))) as Dictionary<string, object>;

        static Dictionary<string, object> Materials(string fbx) => Manifest(fbx)["materials"] as Dictionary<string, object>;

        /// <summary>Characters from the MakeHuman-based pipeline (BlenderSource/Characters/Python) carry a resting face
        /// in their manifest; their bind pose is an A-pose.</summary>
        static bool IsNewPipeline(Dictionary<string, object> man) => man.ContainsKey("rest_face");

        static void ImportModel(string fbx)
        {
            var mats = Materials(fbx);
            var imp = MakeHumanoid(fbx, false, null, IsNewPipeline(Manifest(fbx)));
            imp.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            imp.materialLocation = ModelImporterMaterialLocation.InPrefab;
            foreach (var kv in mats)
            {
                var mat = MakeMaterial(kv.Key, kv.Value as Dictionary<string, object>);
                imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), kv.Key), mat);
            }
            imp.SaveAndReimport();
        }

        static string BuildCharacter(string fbx, AnimatorController ctrl)
        {
            string id = Path.GetFileNameWithoutExtension(fbx);
            var mats = Materials(fbx);
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
            var root = new GameObject(id);
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(model);
            inst.transform.SetParent(root.transform, false);
            var anim = inst.GetComponent<Animator>() ?? inst.AddComponent<Animator>();
            var avatar = AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<Avatar>().FirstOrDefault();
            anim.avatar = avatar;
            anim.runtimeAnimatorController = ctrl;
            anim.applyRootMotion = false;
            string note = "";
            if (avatar == null || !avatar.isValid || !avatar.isHuman) note += " INVALID AVATAR";

            // orientation: the face must point along +Z
            var headB = anim.GetBoneTransform(HumanBodyBones.Head);
            var eyeL = anim.GetBoneTransform(HumanBodyBones.LeftEye);
            var eyeR = anim.GetBoneTransform(HumanBodyBones.RightEye);
            if (headB && eyeL && eyeR)
            {
                var eyes = (eyeL.position + eyeR.position) * 0.5f;
                if (eyes.z - headB.position.z < 0f) { inst.transform.localRotation = Quaternion.Euler(0, 180f, 0); note += " (rotated 180)"; }
                var lx = inst.transform.InverseTransformPoint(eyeL.position).x;
                bool mirrored = inst.transform.localRotation == Quaternion.identity ? eyeL.position.x > eyeR.position.x
                                                                                      : eyeL.position.x < eyeR.position.x;
                if (mirrored) note += " WARNING left/right mirrored";
            }

            foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
            {
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                r.receiveShadows = true;
                if (r is SkinnedMeshRenderer smr) { smr.updateWhenOffscreen = false; smr.skinnedMotionVectors = false; }
            }
            var na = inst.AddComponent<NpcAnimator>();
            na.mover = root.transform;
            var face = inst.AddComponent<NpcFace>();
            foreach (var smr in inst.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (smr.name.EndsWith("_Lids")) face.lids = smr;
                else if (smr.name.EndsWith("_Head")) face.head = smr;
                else if (smr.name.EndsWith("_Body") && smr.sharedMesh && smr.sharedMesh.GetBlendShapeIndex("Blink") >= 0) { face.lids = smr; face.head = smr; }
            }
            var man = Manifest(fbx);
            if (man.TryGetValue("never_blink", out var nbv) && nbv is bool nb) face.neverBlink = nb;
            if (man.TryGetValue("rest_face", out var rf) && rf is Dictionary<string, object> rest)
            {
                face.restNames = rest.Keys.ToArray();
                face.restWeights = rest.Values.Select(F).ToArray();
            }
            var styles = File.Exists(Dir + "/movement_styles.json") ? MiniJson.Parse(File.ReadAllText(Dir + "/movement_styles.json")) as Dictionary<string, object> : null;
            if (styles != null && styles.TryGetValue(id, out var sv) && sv is Dictionary<string, object> sd)
            {
                var st = inst.AddComponent<NpcStyle>();
                st.lean = F(sd["lean"]); st.head = F(sd["head"]); st.tilt = F(sd["tilt"]); st.arms = F(sd["arms"]); st.pace = F(sd["pace"]);
            }
            // level of detail: <mesh>_LOD1 / _LOD2 are decimated copies without shape keys
            var rends = inst.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            var l1 = rends.Where(r => r.name.EndsWith("_LOD1")).Cast<Renderer>().ToArray();
            var l2 = rends.Where(r => r.name.EndsWith("_LOD2")).Cast<Renderer>().ToArray();
            if (l1.Length > 0)
            {
                var l0 = rends.Where(r => !r.name.EndsWith("_LOD1") && !r.name.EndsWith("_LOD2")).Cast<Renderer>().ToArray();
                var lg = inst.AddComponent<LODGroup>();
                var lods = new List<LOD> { new LOD(0.42f, l0), new LOD(l2.Length > 0 ? 0.16f : 0.004f, l1) };
                if (l2.Length > 0) lods.Add(new LOD(0.004f, l2));
                lg.SetLODs(lods.ToArray());
                lg.fadeMode = LODFadeMode.None;
                lg.RecalculateBounds();
            }
            var b = new Bounds(root.transform.position, Vector3.zero);
            foreach (var r in inst.GetComponentsInChildren<Renderer>(true)) b.Encapsulate(r.bounds);
            string prefab = $"{PrefabDir}/{id}.prefab";
            PrefabUtility.SaveAsPrefabAsset(root, prefab);
            Object.DestroyImmediate(root);
            int unmapped = 0;
            foreach (var r in model.GetComponentsInChildren<Renderer>(true))
                foreach (var m in r.sharedMaterials) if (m == null || !m.name.StartsWith(id)) unmapped++;
            return $"  {id}: height {b.size.y:0.00} m, width {b.size.x:0.00} m, {mats.Count} materials, unmapped {unmapped}, " +
                   $"avatar {(avatar && avatar.isHuman ? "humanoid" : "-")}{note} -> {prefab}";
        }

        static Material MakeMaterial(string name, Dictionary<string, object> d)
        {
            string path = $"{MatDir}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) { mat = new Material(Shader.Find("Standard")); AssetDatabase.CreateAsset(mat, path); }
            string mode = d.TryGetValue("mode", out var mo) ? mo as string : "opaque";
            bool twoSided = d.TryGetValue("twoSided", out var ts) && ts is bool tb && tb;
            bool cut = mode == "cutout" || twoSided;
            mat.shader = cut ? Shader.Find("NightShift/CharacterTwoSided") : Shader.Find("Standard");
            if (cut)
            {
                mat.SetFloat("_Cutoff", mode == "cutout" ? (d.TryGetValue("cutoff", out var co) ? F(co) : 0.4f) : 0.01f);
                mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
            }
            else if (mode == "fade")
            {
                mat.SetFloat("_Mode", 2f);
                mat.SetOverrideTag("RenderType", "Transparent");
                mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                mat.SetInt("_ZWrite", 0);
                mat.DisableKeyword("_ALPHATEST_ON"); mat.EnableKeyword("_ALPHABLEND_ON"); mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            }
            else
            {
                mat.SetFloat("_Mode", 0f);
                mat.SetOverrideTag("RenderType", "");
                mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One);
                mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.Zero);
                mat.SetInt("_ZWrite", 1);
                mat.DisableKeyword("_ALPHABLEND_ON");
                mat.renderQueue = -1;
            }
            var col = d["color"] as List<object>;
            var c = new Color(F(col[0]), F(col[1]), F(col[2]), 1f);
            string albedo = d.TryGetValue("albedo", out var a) ? a as string : null;
            string normal = d.TryGetValue("normal", out var n) ? n as string : null;
            var alb = string.IsNullOrEmpty(albedo) ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(albedo);
            var nrm = string.IsNullOrEmpty(normal) ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(normal);
            // albedo maps already carry the colour (they are linear-correct sRGB PNGs): tint white
            mat.SetColor("_Color", alb ? Color.white : c.gamma);
            mat.SetTexture("_MainTex", alb);
            if (nrm) { mat.SetTexture("_BumpMap", nrm); mat.EnableKeyword("_NORMALMAP"); mat.SetFloat("_BumpScale", 1f); }
            else { mat.SetTexture("_BumpMap", null); mat.DisableKeyword("_NORMALMAP"); }
            mat.SetFloat("_Glossiness", Mathf.Clamp01(F(d["smoothness"])) * 0.85f);
            mat.SetFloat("_Metallic", F(d["metallic"]));
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static float F(object o) => o is double dd ? (float)dd : o is long l ? l : o is int i2 ? i2 : 0f;

        // ------------------------------------------------------------------ tiny JSON reader (objects, arrays, numbers, strings, bools, null)

        static class MiniJson
        {
            public static object Parse(string s) { int i = 0; return Val(s, ref i); }
            static void Ws(string s, ref int i) { while (i < s.Length && char.IsWhiteSpace(s[i])) i++; }
            static object Val(string s, ref int i)
            {
                Ws(s, ref i);
                char ch = s[i];
                if (ch == '{')
                {
                    var d = new Dictionary<string, object>(); i++;
                    while (true)
                    {
                        Ws(s, ref i); if (s[i] == '}') { i++; return d; }
                        var k = Str(s, ref i); Ws(s, ref i); i++; // ':'
                        d[k] = Val(s, ref i); Ws(s, ref i);
                        if (s[i] == ',') i++;
                    }
                }
                if (ch == '[')
                {
                    var l = new List<object>(); i++;
                    while (true)
                    {
                        Ws(s, ref i); if (s[i] == ']') { i++; return l; }
                        l.Add(Val(s, ref i)); Ws(s, ref i);
                        if (s[i] == ',') i++;
                    }
                }
                if (ch == '"') return Str(s, ref i);
                if (s.Substring(i).StartsWith("true")) { i += 4; return true; }
                if (s.Substring(i).StartsWith("false")) { i += 5; return false; }
                if (s.Substring(i).StartsWith("null")) { i += 4; return null; }
                int st = i;
                while (i < s.Length && "+-0123456789.eE".IndexOf(s[i]) >= 0) i++;
                return double.Parse(s.Substring(st, i - st), System.Globalization.CultureInfo.InvariantCulture);
            }
            static string Str(string s, ref int i)
            {
                var sb = new StringBuilder(); i++;
                while (s[i] != '"')
                {
                    if (s[i] == '\\') { i++; char e = s[i]; sb.Append(e == 'n' ? '\n' : e == 't' ? '\t' : e == 'u' ? (char)System.Convert.ToInt32(s.Substring(i + 1, 4), 16) : e); if (e == 'u') i += 4; }
                    else sb.Append(s[i]);
                    i++;
                }
                i++;
                return sb.ToString();
            }
        }
    }
}
