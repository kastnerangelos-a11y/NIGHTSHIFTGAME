using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static NightShift.EditorTools.BuildKit;

namespace NightShift.EditorTools.Village
{
    /// <summary>
    /// What grows and what people put around their gardens: branching winter trees, layered spruces, rough grass
    /// on the terrain, and the garden edges along the streets (thuja and hornbeam hedges, picket and board fences,
    /// low walls). Everything obeys the placement rules of VillageSpace.
    /// </summary>
    public static partial class VillageBuilder
    {
        // ------------------------------------------------------------------ trees

        private static void Limb(MeshBuilder mb, Material m, Vector3 a, Vector3 b, float ra, float rb, int sides)
        {
            var d = (b - a).normalized;
            var x = Vector3.Cross(d, Mathf.Abs(d.y) < 0.95f ? Vector3.up : Vector3.right).normalized;
            var y = Vector3.Cross(x, d);
            float len = (b - a).magnitude;
            for (int i = 0; i < sides; i++)
            {
                float a0 = i * Mathf.PI * 2 / sides, a1 = (i + 1) * Mathf.PI * 2 / sides;
                Vector3 o0 = x * Mathf.Cos(a0) + y * Mathf.Sin(a0), o1 = x * Mathf.Cos(a1) + y * Mathf.Sin(a1);
                float u0 = (float)i / sides, u1 = (float)(i + 1) / sides;
                mb.QuadN(m, a + o0 * ra, b + o0 * rb, b + o1 * rb, a + o1 * ra, o0, o0, o1, o1,
                    new Vector2(u0, 0), new Vector2(u0, len), new Vector2(u1, len), new Vector2(u1, 0));
            }
        }

        /// <summary>Recursive bare crown. Returns the height reached.</summary>
        private static void Bough(MeshBuilder mb, Material bark, System.Random r, Vector3 from, Vector3 dir, float len, float rad, int depth, float spread, float droop)
        {
            float R() => (float)r.NextDouble();
            int sides = depth >= 4 ? 6 : depth == 3 ? 5 : depth == 2 ? 4 : 3;
            // a slight kink in the thicker limbs so nothing is ruler-straight
            var to = from + dir * len;
            if (depth >= 2)
            {
                var mid = from + dir * (len * 0.5f) + new Vector3(R() - 0.5f, (R() - 0.5f) * 0.4f, R() - 0.5f) * (len * 0.14f);
                Limb(mb, bark, from, mid, rad, rad * 0.86f, sides);
                Limb(mb, bark, mid, to, rad * 0.86f, rad * 0.7f, sides);
            }
            else Limb(mb, bark, from, to, rad, rad * 0.45f, sides);
            if (depth == 0) return;
            int kids = depth >= 3 ? 3 : 2 + (R() < 0.45f ? 1 : 0);
            float turn = R() * 360f;
            for (int k = 0; k < kids; k++)
            {
                // leader keeps going up; side limbs fan out around it
                bool leader = k == 0 && depth >= 2;
                float tilt = leader ? (R() - 0.5f) * 18f : spread * (0.7f + R() * 0.6f);
                var axis = Vector3.Cross(dir, Mathf.Abs(dir.y) < 0.95f ? Vector3.up : Vector3.right).normalized;
                var d = Quaternion.AngleAxis(turn + k * 360f / kids + (R() - 0.5f) * 40f, dir) * (Quaternion.AngleAxis(tilt, axis) * dir);
                d = (d + Vector3.down * droop * (leader ? 0f : 1f) + Vector3.up * 0.12f).normalized;
                float l = len * (leader ? 0.82f : 0.62f + R() * 0.2f);
                var start = leader ? to : Vector3.Lerp(from, to, 0.55f + R() * 0.45f);
                Bough(mb, bark, r, start, d, l, rad * (leader ? 0.7f : 0.55f), depth - 1, spread, droop);
            }
        }

        private static GameObject SaveTree(string name, MeshBuilder mb, float colRadius, float colHeight)
        {
            var mesh = mb.ToMesh(name, out var mats);
            AssetDatabase.CreateAsset(mesh, $"{ModelDir}/{name}.asset");
            var go = new GameObject(name);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterials = mats;
            var col = go.AddComponent<CapsuleCollider>(); col.radius = colRadius; col.height = colHeight; col.center = Vector3.up * colHeight * 0.5f;
            EnsureFolder("Assets/_Project/Prefabs/Environment");
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, $"Assets/_Project/Prefabs/Environment/{name}.prefab");
            Object.DestroyImmediate(go);
            Debug.Log($"[Night Shift] Tree {name}: {mesh.triangles.Length / 3} triangles, height {mesh.bounds.max.y:F1} m.");
            return prefab;
        }

        private static Material BarkMat(string name, Color tint)
        {
            var m = PBRKit.Get(name, "Bark", tint, 1f, 0.6f);
            m.enableInstancing = true;
            return m;
        }

        /// <summary>Old standard fruit tree (Hochstamm): short trunk, wide gnarled crown, bare in December.</summary>
        private static GameObject FruitTreePrefab()
        {
            var bark = BarkMat("PBR_BarkFruit", new Color(0.8f, 0.74f, 0.68f));
            var mb = new MeshBuilder(); var r = new System.Random(311);
            Limb(mb, bark, new Vector3(0, -0.4f, 0), new Vector3(0.05f, 1.0f, 0.03f), 0.24f, 0.17f, 7);
            Bough(mb, bark, r, new Vector3(0.05f, 1.0f, 0.03f), new Vector3(0.08f, 1f, -0.05f).normalized, 1.5f, 0.17f, 4, 52f, 0.1f);
            return SaveTree("FruitTree", mb, 0.25f, 3f);
        }

        /// <summary>Tall village tree (lime / maple): long trunk, upright crown.</summary>
        private static GameObject TallTreePrefab()
        {
            var bark = BarkMat("PBR_BarkLime", new Color(0.62f, 0.6f, 0.58f));
            var mb = new MeshBuilder(); var r = new System.Random(977);
            Limb(mb, bark, new Vector3(0, -0.4f, 0), new Vector3(0, 2.6f, 0), 0.34f, 0.25f, 8);
            Bough(mb, bark, r, new Vector3(0, 2.6f, 0), Vector3.up, 3.0f, 0.25f, 5, 36f, 0.02f);
            return SaveTree("TallTree", mb, 0.34f, 4f);
        }

        /// <summary>Norway spruce: bare lower trunk, tiers of drooping, ragged skirts that narrow to the tip.</summary>
        private static GameObject SprucePrefab()
        {
            var bark = BarkMat("PBR_BarkSpruce", new Color(0.55f, 0.45f, 0.4f));
            var needles = PBRKit.Get("PBR_SpruceNeedles", "Hedge", new Color(0.42f, 0.62f, 0.5f), 0.6f, 0.5f);
            needles.enableInstancing = true;
            var mb = new MeshBuilder(); var r = new System.Random(521);
            float R() => (float)r.NextDouble();
            const float top = 14.5f;
            Limb(mb, bark, new Vector3(0, -0.4f, 0), new Vector3(0, top - 1.2f, 0), 0.24f, 0.04f, 7);
            const int tiers = 9;
            for (int i = 0; i < tiers; i++)
            {
                float f = (float)i / (tiers - 1);
                float y = Mathf.Lerp(2.0f, top - 2.2f, f);
                float rad = Mathf.Lerp(3.3f, 0.75f, Mathf.Pow(f, 0.85f));
                float rise = Mathf.Lerp(2.6f, 2.4f, f);
                float yaw = R() * 6.28f;
                const int pts = 11;
                var rim = new Vector3[pts];
                for (int k = 0; k < pts; k++)
                {
                    float a = yaw + k * Mathf.PI * 2 / pts;
                    float rr = rad * (k % 2 == 0 ? 1f : 0.62f) * (0.88f + R() * 0.24f);
                    rim[k] = new Vector3(Mathf.Cos(a) * rr, y - (k % 2 == 0 ? 0.55f : 0.1f) * (1f - f * 0.5f) - R() * 0.2f, Mathf.Sin(a) * rr);
                }
                var tip = new Vector3(0, y + rise, 0); var under = new Vector3(0, y + 0.5f, 0);
                for (int k = 0; k < pts; k++)
                {
                    var p0 = rim[k]; var p1 = rim[(k + 1) % pts];
                    mb.Tri(needles, p0, tip, p1, new Vector2(0, 0), new Vector2(0.5f, 1.4f), new Vector2(1, 0));
                    mb.Tri(needles, p1, under, p0, new Vector2(0, 0), new Vector2(0.5f, 1f), new Vector2(1, 0));
                }
            }
            // leader shoot
            mb.Tri(needles, new Vector3(0.25f, top - 1.3f, 0), new Vector3(0, top, 0), new Vector3(-0.12f, top - 1.3f, 0.22f), Vector2.zero, new Vector2(0.5f, 1), Vector2.right);
            mb.Tri(needles, new Vector3(-0.12f, top - 1.3f, 0.22f), new Vector3(0, top, 0), new Vector3(-0.12f, top - 1.3f, -0.22f), Vector2.zero, new Vector2(0.5f, 1), Vector2.right);
            mb.Tri(needles, new Vector3(-0.12f, top - 1.3f, -0.22f), new Vector3(0, top, 0), new Vector3(0.25f, top - 1.3f, 0), Vector2.zero, new Vector2(0.5f, 1), Vector2.right);
            return SaveTree("Spruce", mb, 0.3f, 4f);
        }

        // ------------------------------------------------------------------ rough grass on the terrain

        private static List<(Vector2 a, Vector2 b)> railLines;
        private static float RailDist(Vector2 p)
        {
            if (railLines == null)
            {
                railLines = new List<(Vector2, Vector2)>();
                foreach (var w in map.Ways)
                {
                    if (w.Tag("railway") == null) continue;
                    var pts = map.WayXZ(w);
                    for (int i = 0; i + 1 < pts.Count; i++) railLines.Add((pts[i], pts[i + 1]));
                }
            }
            float best = float.MaxValue;
            foreach (var (a, b) in railLines) best = Mathf.Min(best, SegDist(a, b, p, out _));
            return best;
        }

        private static Texture2D GrassTuftTexture()
        {
            const string path = "Assets/_Project/Art/Textures/T_GrassTuft_v2.png";
            if (!System.IO.File.Exists(path))
            {
                const int S = 128;
                var px = new Color[S * S];
                for (int i = 0; i < px.Length; i++) px[i] = new Color(0.2f, 0.26f, 0.1f, 0f);
                var r = new System.Random(77);
                for (int b = 0; b < 22; b++)
                {
                    float x0 = 14 + (float)r.NextDouble() * 100f, lean = ((float)r.NextDouble() - 0.5f) * 46f;
                    float hgt = 50 + (float)r.NextDouble() * 72f, w0 = 2.2f + (float)r.NextDouble() * 2.2f;
                    bool dry = r.NextDouble() < 0.3;
                    var tipC = dry ? new Color(0.5f, 0.46f, 0.24f) : new Color(0.3f, 0.42f, 0.16f);
                    var baseC = dry ? new Color(0.24f, 0.22f, 0.1f) : new Color(0.1f, 0.17f, 0.06f);
                    float shade = 0.75f + (float)r.NextDouble() * 0.4f;
                    for (int y = 0; y < hgt; y++)
                    {
                        float t = y / hgt;
                        float cx = x0 + lean * t * t, w = w0 * (1f - t * 0.92f);
                        for (int x = Mathf.FloorToInt(cx - w - 1); x <= Mathf.CeilToInt(cx + w + 1); x++)
                        {
                            if (x < 0 || x >= S) continue;
                            float a = Mathf.Clamp01(w - Mathf.Abs(x - cx) + 0.5f);
                            if (a <= 0f) continue;
                            var c = Color.Lerp(baseC, tipC, t) * shade; c.a = 1f;
                            var old = px[y * S + x];
                            px[y * S + x] = a >= old.a ? new Color(c.r, c.g, c.b, Mathf.Max(a, old.a)) : old;
                        }
                    }
                }
                var tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
                tex.SetPixels(px); tex.Apply();
                System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            }
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            if (imp.wrapMode != TextureWrapMode.Clamp || !imp.alphaIsTransparency)
            {
                imp.wrapMode = TextureWrapMode.Clamp; imp.alphaIsTransparency = true; imp.mipmapEnabled = true;
                imp.mipMapsPreserveCoverage = true; imp.alphaTestReferenceValue = 0.4f;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static GameObject GrassTuftPrefab()
        {
            const string matPath = "Assets/_Project/Art/Materials/M_GrassTuft.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null) { mat = new Material(Shader.Find("Standard")); AssetDatabase.CreateAsset(mat, matPath); }
            mat.shader = Shader.Find("Standard");
            mat.mainTexture = GrassTuftTexture();
            mat.color = new Color(0.62f, 0.68f, 0.55f, 1f);
            mat.SetFloat("_Mode", 1f); mat.SetFloat("_Cutoff", 0.4f);
            mat.SetOverrideTag("RenderType", "TransparentCutout");
            mat.EnableKeyword("_ALPHATEST_ON"); mat.DisableKeyword("_ALPHABLEND_ON"); mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
            mat.SetFloat("_Glossiness", 0.12f); mat.SetFloat("_Metallic", 0f);
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);

            // three crossed cards, both faces, normals pointing up so a tuft shades like the lawn it stands on
            var mb = new MeshBuilder();
            for (int i = 0; i < 3; i++)
            {
                float a = i * Mathf.PI / 3f + 0.2f;
                var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 0.5f;
                var lean = new Vector3(-Mathf.Sin(a), 0, Mathf.Cos(a)) * (i == 1 ? -0.08f : 0.08f);
                Vector3 b0 = -d - Vector3.up * 0.03f, b1 = d - Vector3.up * 0.03f, t0 = -d + Vector3.up * 0.42f + lean, t1 = d + Vector3.up * 0.42f + lean;
                var n = (Vector3.up + lean * 2f).normalized;
                mb.QuadN(mat, b0, t0, t1, b1, n, n, n, n, new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0));
                mb.QuadN(mat, b1, t1, t0, b0, n, n, n, n, new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1), new Vector2(0, 0));
            }
            var mesh = mb.ToMesh("GrassTuft", out var mats);
            AssetDatabase.CreateAsset(mesh, $"{ModelDir}/GrassTuft.asset");
            var go = new GameObject("GrassTuft");
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterials = mats;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            EnsureFolder("Assets/_Project/Prefabs/Environment");
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, "Assets/_Project/Prefabs/Environment/GrassTuft.prefab");
            Object.DestroyImmediate(go);
            return prefab;
        }

        /// <summary>Unmown grass: tufts on verges, meadows and the rougher parts of gardens; none on roads, paths, tracks or in houses.</summary>
        private static void BuildGrassDetails()
        {
            var data = terrain.terrainData; var rect = map.DemRect;
            const int res = 1024;
            data.SetDetailResolution(res, 16);
            data.SetDetailScatterMode(DetailScatterMode.InstanceCountMode);
            data.detailPrototypes = new[]
            {
                // instanced meshes with a Standard material: unlike the built-in grass shader they are lit by the street lamps
                new DetailPrototype
                {
                    prototype = GrassTuftPrefab(), usePrototypeMesh = true, renderMode = DetailRenderMode.VertexLit, useInstancing = true,
                    minWidth = 0.65f, maxWidth = 1.2f, minHeight = 0.6f, maxHeight = 1.25f, noiseSpread = 0.25f,
                    healthyColor = Color.white, dryColor = Color.white
                }
            };
            data.wavingGrassStrength = 0.2f; data.wavingGrassAmount = 0.15f; data.wavingGrassSpeed = 0.25f;
            data.wavingGrassTint = new Color(0.7f, 0.7f, 0.7f);
            var layer = new int[res, res];
            float cell = rect.width / res; long total = 0; int cells = 0;
            for (int z = 0; z < res; z++)
            for (int x = 0; x < res; x++)
            {
                var p = new Vector2(rect.xMin + (x + 0.5f) * rect.width / res, rect.yMin + (z + 0.5f) * rect.height / res);
                float n = Mathf.PerlinNoise(p.x * 0.021f + 13.7f, p.y * 0.021f + 4.1f) * 0.65f + Mathf.PerlinNoise(p.x * 0.11f, p.y * 0.11f) * 0.35f;
                var f = Fields(p);
                float edge = f.Any;
                if (edge < cell * 0.75f + 0.25f) continue;                 // tufts are scattered over the whole cell
                bool verge = edge < 4.5f;
                if (!verge && n < 0.47f) continue;                          // mown lawns and grazed meadow stay short
                if (GroundY(p) < LakeY + 0.5f) continue;
                if (InBuilding(p, cell * 0.75f + 0.3f)) continue;
                if (InReserved(p, 1.5f)) continue;
                if (RailDist(p) < 4.5f) continue;
                int c = verge ? 5 + (int)(n * 6f) : Mathf.Clamp((int)((n - 0.47f) * 26f) + 2, 2, 10);
                layer[z, x] = c; total += c; cells++;
            }
            data.SetDetailLayer(0, 0, 0, layer);
            terrain.detailObjectDistance = 55f;
            terrain.detailObjectDensity = 1f;
            Debug.Log($"[Night Shift] Rough grass: {total} tufts in {cells} cells ({cell:F2} m).");
        }

        // ------------------------------------------------------------------ garden edges

        private enum Edge { None, Thuja, Hornbeam, Picket, Boards, Wall, WallHedge }

        private static void Beam(MeshBuilder mb, Material m, Vector3 a, Vector3 b, float width, float height)
        {
            var d = b - a; var flat = new Vector3(d.x, 0, d.z).normalized;
            var s = new Vector3(flat.z, 0, -flat.x) * (width * 0.5f); var u = Vector3.up * (height * 0.5f);
            float len = d.magnitude;
            Vector2 U(float x, float y) => new Vector2(x, y);
            mb.Quad(m, a + s - u, a + s + u, b + s + u, b + s - u, U(0, 0), U(0, height), U(len, height), U(len, 0));
            mb.Quad(m, b - s - u, b - s + u, a - s + u, a - s - u, U(0, 0), U(0, height), U(len, height), U(len, 0));
            mb.Quad(m, a - s + u, b - s + u, b + s + u, a + s + u, U(0, 0), U(len, 0), U(len, width), U(0, width));
            mb.Quad(m, a - s - u, a - s + u, a + s + u, a + s - u, U(0, 0), U(0, height), U(width, height), U(width, 0));
            mb.Quad(m, b + s - u, b + s + u, b - s + u, b - s - u, U(0, 0), U(0, height), U(width, height), U(width, 0));
        }

        /// <summary>Clipped hedge along a ground-following line: bevelled top, slightly uneven, closed ends.</summary>
        private static void HedgeRun(MeshBuilder mb, Material m, List<Vector3> pts, Vector3 side, float width, float height, System.Random r, float baseLift = 0f)
        {
            int n = pts.Count;
            var prof = new Vector2[n][];
            for (int i = 0; i < n; i++)
            {
                float w = width * (0.94f + (float)r.NextDouble() * 0.12f) * 0.5f, h = height + ((float)r.NextDouble() - 0.5f) * 0.1f;
                float bev = Mathf.Min(0.16f, w * 0.5f);
                prof[i] = new[]
                {
                    new Vector2(-w * 0.9f, baseLift - 0.25f), new Vector2(-w, baseLift + 0.25f), new Vector2(-w, h - bev), new Vector2(-w + bev, h),
                    new Vector2(w - bev, h), new Vector2(w, h - bev), new Vector2(w, baseLift + 0.25f), new Vector2(w * 0.9f, baseLift - 0.25f)
                };
            }
            Vector3 P(int i, int k) => pts[i] + side * prof[i][k].x + Vector3.up * prof[i][k].y;
            float along = 0f;
            for (int i = 0; i + 1 < n; i++)
            {
                float seg = Vector3.Distance(pts[i], pts[i + 1]); float v = 0f;
                for (int k = 0; k + 1 < 8; k++)
                {
                    float dv = Vector2.Distance(prof[i][k], prof[i][k + 1]);
                    mb.Quad(m, P(i, k), P(i, k + 1), P(i + 1, k + 1), P(i + 1, k), new Vector2(along, v), new Vector2(along, v + dv), new Vector2(along + seg, v + dv), new Vector2(along + seg, v));
                    v += dv;
                }
                along += seg;
            }
            foreach (int i in new[] { 0, n - 1 })
                for (int k = 1; k + 1 < 7; k++)
                {
                    Vector2 U(int q) => prof[i][q];
                    if (i == 0) mb.Tri(m, P(i, 0), P(i, k + 1), P(i, k), U(0), U(k + 1), U(k));
                    else mb.Tri(m, P(i, 0), P(i, k), P(i, k + 1), U(0), U(k), U(k + 1));
                }
        }

        private static void BuildGardenEdges()
        {
            Physics.SyncTransforms();
            var parent = new GameObject("GardenEdges").transform; parent.SetParent(root, false);
            foreach (var guid in AssetDatabase.FindAssets("GardenEdges_ t:Mesh", new[] { ModelDir })) AssetDatabase.DeleteAsset(AssetDatabase.GUIDToAssetPath(guid));

            var thuja = PBRKit.Get("PBR_HedgeThuja", "Hedge", new Color(0.5f, 0.72f, 0.5f), 1f, 0.6f);
            var hornbeam = PBRKit.Get("PBR_HedgeHornbeam", "Hedge", new Color(1.25f, 0.8f, 0.42f), 1f, 0.5f);   // keeps its brown leaves through the winter
            var wood = PBRKit.Get("PBR_FenceWood", "WoodPlanks", new Color(0.3f, 0.3f, 0.31f), 1f, 0.7f);
            var woodGrey = PBRKit.Get("PBR_FenceWoodGrey", "WoodPlanks", new Color(0.36f, 0.35f, 0.34f), 1f, 0.6f);
            var wall = PBRKit.Get("PBR_GardenWall", "Plaster", new Color(0.72f, 0.7f, 0.66f), 1f / 1.5f, 0.8f);
            var cap = PBRKit.Get("PBR_GardenWallCap", "Concrete", new Color(0.75f, 0.74f, 0.72f), 1f, 0.8f);

            const float chunk = 64f;
            var chunks = new Dictionary<(int, int), MeshBuilder>();
            MeshBuilder Chunk(Vector3 p)
            {
                var key = (Mathf.FloorToInt(p.x / chunk), Mathf.FloorToInt(p.z / chunk));
                if (!chunks.TryGetValue(key, out var mb)) chunks[key] = mb = new MeshBuilder();
                return mb;
            }
            var hitBuf = new Collider[16];
            bool Free(Vector2 p)
            {
                if (!SpotValid(p, 0.45f, Spot.Furniture, out _) || Crowded(p, 0.45f) || RailDist(p) < 5f) return false;
                int nHit = Physics.OverlapSphereNonAlloc(new Vector3(p.x, GroundY(p) + 0.95f, p.y), 0.5f, hitBuf, ~0, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < nHit; i++)
                {
                    var c = hitBuf[i];
                    if (c is TerrainCollider || c.name.StartsWith("Roads_")) continue;
                    return false;
                }
                return true;
            }

            int runs = 0; float metres = 0f; var count = new int[7];
            foreach (var (poly, box) in buildingPolys)
            {
                if (box.width * box.height > 900f || box.width * box.height < 30f) continue;       // halls, barns and sheds have no front garden
                var c = Centroid(poly);
                var q = NearestRoadPoint(c, out float dist, out var dir, IsVehicular);
                if (dist > 28f || dist < 0.5f) continue;
                var nrm = (c - q).normalized;
                dir = new Vector2(-nrm.y, nrm.x);                           // run parallel to the road, square to the house
                float t0 = float.MaxValue, t1 = float.MinValue, front = float.MaxValue;
                foreach (var p in poly)
                {
                    float t = Vector2.Dot(p - q, dir); t0 = Mathf.Min(t0, t); t1 = Mathf.Max(t1, t);
                    front = Mathf.Min(front, Vector2.Dot(p - q, nrm));
                }
                t0 -= 3f; t1 += 3f;
                var r = new System.Random(Mathf.RoundToInt(c.x * 13f) * 7919 + Mathf.RoundToInt(c.y * 17f));
                double pick = r.NextDouble();
                bool nearRoute = bakedRoute != null && DistToRoute(c) < 60f;
                Edge style = pick < 0.26 ? Edge.Thuja : pick < 0.4 ? Edge.Hornbeam : pick < 0.55 ? Edge.Picket : pick < 0.67 ? Edge.Boards
                           : pick < 0.76 ? Edge.Wall : pick < 0.86 ? Edge.WallHedge : Edge.None;
                if (style == Edge.None) { count[0]++; continue; }

                // the line: the first offset behind the verge where most of the frontage is free, but well clear of the house wall
                float maxOff = front - 1.6f, off = -1f;
                int steps = Mathf.Max(2, Mathf.RoundToInt(t1 - t0));
                for (float o = RoadWidthAt(q) * 0.5f + 0.9f; o <= maxOff; o += 0.35f)
                {
                    int ok = 0;
                    for (int i = 0; i <= steps; i += 2) if (Free(q + dir * Mathf.Lerp(t0, t1, (float)i / steps) + nrm * o)) ok++;
                    if (ok >= (steps / 2 + 1) * 0.6f) { off = o + 0.15f; break; }
                }
                if (off < 0f) continue;

                // gate: a gap somewhere in the middle third
                float gate = Mathf.Lerp(t0, t1, 0.35f + (float)r.NextDouble() * 0.3f), gateHalf = 0.8f;
                var run = new List<Vector2>();
                void Flush()
                {
                    if (run.Count >= 4) { EmitEdge(style, run, nrm, r, Chunk, parent, thuja, hornbeam, nearRoute ? wood : woodGrey, wall, cap); runs++; metres += run.Count - 1; count[(int)style]++; }
                    run.Clear();
                }
                for (int i = 0; i <= steps; i++)
                {
                    float t = Mathf.Lerp(t0, t1, (float)i / steps);
                    var p = q + dir * t + nrm * off;
                    if (Mathf.Abs(t - gate) < gateHalf || !Free(p)) { Flush(); continue; }
                    run.Add(p);
                }
                Flush();
            }

            int tris = 0, ci = 0;
            foreach (var kv in chunks)
            {
                var mesh = kv.Value.ToMesh($"GardenEdges_{ci}", out var mats);
                AssetDatabase.CreateAsset(mesh, $"{ModelDir}/GardenEdges_{ci}.asset");
                var go = new GameObject($"GardenEdges_{ci++}");
                go.transform.SetParent(parent, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterials = mats;
                GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);
                tris += mesh.triangles.Length / 3;
            }
            Debug.Log($"[Night Shift] Garden edges: {runs} runs, {metres:F0} m, {tris} triangles in {chunks.Count} chunks (thuja {count[1]}, hornbeam {count[2]}, picket {count[3]}, boards {count[4]}, wall {count[5]}, wall+hedge {count[6]}, open {count[0]}).");
        }

        private static void EmitEdge(Edge style, List<Vector2> run, Vector2 nrm, System.Random r, System.Func<Vector3, MeshBuilder> chunkOf, Transform parent,
            Material thuja, Material hornbeam, Material wood, Material wall, Material cap)
        {
            var pts = new List<Vector3>();
            foreach (var p in run) { pts.Add(new Vector3(p.x, GroundY(p), p.y)); Reserve(p, 0.45f); }
            var side = new Vector3(nrm.x, 0, nrm.y);
            var mb = chunkOf(pts[pts.Count / 2]);
            float height, width;
            switch (style)
            {
                case Edge.Thuja:
                    height = 1.35f + (float)r.NextDouble() * 0.6f; width = 0.75f + (float)r.NextDouble() * 0.25f;
                    HedgeRun(mb, thuja, pts, side, width, height, r);
                    break;
                case Edge.Hornbeam:
                    height = 1.1f + (float)r.NextDouble() * 0.5f; width = 0.6f + (float)r.NextDouble() * 0.2f;
                    HedgeRun(mb, hornbeam, pts, side, width, height, r);
                    break;
                case Edge.Wall:
                case Edge.WallHedge:
                {
                    float wh = 0.45f + (float)r.NextDouble() * 0.3f;
                    for (int i = 0; i + 1 < pts.Count; i++)
                    {
                        // follows the slope of the ground, footing 30 cm into it
                        float hgt = wh + 0.3f;
                        Vector3 a = pts[i] + Vector3.up * (hgt * 0.5f - 0.3f), b = pts[i + 1] + Vector3.up * (hgt * 0.5f - 0.3f);
                        Beam(mb, wall, a, b, 0.24f, hgt);
                        Beam(mb, cap, a + Vector3.up * (hgt * 0.5f + 0.03f), b + Vector3.up * (hgt * 0.5f + 0.03f), 0.32f, 0.06f);
                    }
                    height = wh + 0.06f; width = 0.32f;
                    if (style == Edge.WallHedge)
                    {
                        var back = new List<Vector3>();
                        foreach (var p in pts) back.Add(p + side * 0.55f);
                        float hh = 1.2f + (float)r.NextDouble() * 0.5f;
                        HedgeRun(mb, r.NextDouble() < 0.6 ? thuja : hornbeam, back, side, 0.7f, hh, r);
                        height = hh; width = 1.1f;
                    }
                    break;
                }
                case Edge.Picket:
                {
                    height = 0.95f; width = 0.12f;
                    for (int i = 0; i + 1 < pts.Count; i++)
                    {
                        Vector3 a = pts[i], b = pts[i + 1];
                        float yaw = Mathf.Atan2(b.x - a.x, b.z - a.z) * Mathf.Rad2Deg;
                        if (i % 2 == 0) mb.Box(wood, a + Vector3.up * 0.4f, new Vector3(0.09f, 1.25f, 0.09f), yaw);
                        Beam(mb, wood, a + Vector3.up * 0.28f + side * 0.045f, b + Vector3.up * 0.28f + side * 0.045f, 0.035f, 0.08f);
                        Beam(mb, wood, a + Vector3.up * 0.78f + side * 0.045f, b + Vector3.up * 0.78f + side * 0.045f, 0.035f, 0.08f);
                        for (int k = 0; k < 6; k++)
                        {
                            var p = Vector3.Lerp(a, b, (k + 0.5f) / 6f);
                            float ph = 0.86f + (k % 2 == 0 ? 0.04f : 0f);
                            mb.Box(wood, p + Vector3.up * (0.1f + ph * 0.5f), new Vector3(0.022f, ph, 0.085f), yaw);
                        }
                    }
                    mb.Box(wood, pts[pts.Count - 1] + Vector3.up * 0.4f, new Vector3(0.09f, 1.25f, 0.09f), 0f);
                    break;
                }
                default: // Boards: posts with three horizontal boards
                {
                    height = 1.05f; width = 0.12f;
                    for (int i = 0; i + 1 < pts.Count; i++)
                    {
                        Vector3 a = pts[i], b = pts[i + 1];
                        float yaw = Mathf.Atan2(b.x - a.x, b.z - a.z) * Mathf.Rad2Deg;
                        if (i % 2 == 0) mb.Box(wood, a + Vector3.up * 0.4f, new Vector3(0.1f, 1.4f, 0.1f), yaw);
                        for (int k = 0; k < 3; k++)
                            Beam(mb, wood, a + Vector3.up * (0.3f + k * 0.32f) + side * -0.06f, b + Vector3.up * (0.3f + k * 0.32f) + side * -0.06f, 0.025f, 0.14f);
                    }
                    mb.Box(wood, pts[pts.Count - 1] + Vector3.up * 0.4f, new Vector3(0.1f, 1.4f, 0.1f), 0f);
                    break;
                }
            }

            // one collider per run (runs are straight in plan; on a slope the box leans with it)
            Vector3 s0 = pts[0], s1 = pts[pts.Count - 1];
            if (style == Edge.WallHedge) { s0 += side * 0.3f; s1 += side * 0.3f; }
            var col = new GameObject("GardenEdgeCollider");
            col.transform.SetParent(parent, false);
            col.transform.position = (s0 + s1) * 0.5f;
            col.transform.rotation = Quaternion.LookRotation(s1 - s0);
            var bc = col.AddComponent<BoxCollider>();
            bc.center = new Vector3(0, height * 0.5f, 0); bc.size = new Vector3(width, height + 0.4f, Vector3.Distance(s0, s1) + 0.2f);
        }
    }
}
