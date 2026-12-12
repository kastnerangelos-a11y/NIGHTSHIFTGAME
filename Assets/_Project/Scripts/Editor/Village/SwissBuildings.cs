using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static NightShift.EditorTools.BuildKit;

namespace NightShift.EditorTools.Village
{
    public class BuildingSpec
    {
        public long id;
        public List<Vector2> footprint;   // XZ, open ring (no duplicate end point)
        public string type;               // OSM building=* value
        public int levels;
        public FacadeStyle style;
        public Vector2? doorToward;       // nearest street point; front door goes on the edge facing it
        public Vector2 downhill;          // direction balconies face (toward the lake)
        public bool customEntrance;       // door geometry supplied elsewhere (player's home)
    }

    /// <summary>Turns an OSM footprint into a Swiss-style house mesh (one renderer, one submesh per material).</summary>
    public struct WindowSlot
    {
        public Vector3 centre;     // world, just in front of the glass
        public Vector2 outward;    // XZ wall normal
        public Vector2 size;       // width, height (m)
        public long building;
        public int storey;
    }

    public static class SwissBuildings
    {
        /// <summary>Dark (variant 0) windows recorded while building, for the runtime window lights.</summary>
        public static readonly List<WindowSlot> Windows = new List<WindowSlot>();
        public static bool RecordWindows = true;
        /// <summary>Belfry of the village church (set while the buildings are generated), for the hour bell.</summary>
        public static Vector3? ChurchTower;

        private static Material plinth, roofTiles, roofEternit, roofGravel, soffit, doorWood, metalRail, geranium, timberRail, stone, lampGlow, chimney;
        private static Material wallWhite, wallCream, wallGrey, wallTimber, frameWhite, frameBrown, glass, roomDark, sillStone, sillMetal, gutter, doorGlass, handle, canopyMat;
        private static Material shutterGreen, shutterRed, shutterBrown, rollerGrey;
        private static Material[] interiorDark, interiorLit;

        public static void InitMaterials()
        {
            plinth = PBRKit.Get("PBR_Plinth", "Concrete", new Color(0.82f, 0.82f, 0.8f), 0.5f);
            roofTiles = PBRKit.Get("PBR_RoofTiles", "RoofTiles", Color.white, 1f);
            roofTiles.mainTextureScale = new Vector2(1f / 1.1f, 1f / 1.2f);
            roofEternit = PBRKit.Get("PBR_RoofEternit", "RoofEternit", Color.white, 1f / 1.2f);
            roofGravel = PBRKit.Get("PBR_RoofGravel", "Gravel", new Color(0.8f, 0.8f, 0.78f), 1f);
            soffit = PBRKit.Get("PBR_Soffit", "WoodPlanks", new Color(0.72f, 0.62f, 0.52f), 1f / 1.6f);
            doorWood = PBRKit.Get("PBR_HouseDoorWood", "WoodGrain", new Color(0.62f, 0.46f, 0.34f), 1f);
            metalRail = PBRKit.Get("PBR_BalconyMetal", "PaintedMetal", new Color(0.32f, 0.33f, 0.33f), 1f, 0.9f, 0.4f);
            geranium = Mat("GeraniumRed", new Color(0.55f, 0.08f, 0.08f), 0.3f, 0.2f);
            timberRail = PBRKit.Get("PBR_TimberDark", "WoodGrain", new Color(0.45f, 0.32f, 0.22f), 1f);
            stone = PBRKit.Get("PBR_ChurchRender", "Plaster", new Color(0.96f, 0.95f, 0.92f), 1f / 1.5f);
            lampGlow = Mat("DoorLampGlow", new Color(1f, 0.85f, 0.6f), 0.05f, 0.4f, 0f, new Color(1.6f, 1.1f, 0.6f));
            chimney = PBRKit.Get("PBR_ChimneyRender", "Plaster", new Color(0.7f, 0.68f, 0.65f), 1f / 1.5f);

            wallWhite = PBRKit.Get("PBR_WallWhite", "Plaster", new Color(0.97f, 0.96f, 0.93f), 1f / 1.5f);
            wallCream = PBRKit.Get("PBR_WallCream", "Plaster", new Color(0.98f, 0.88f, 0.7f), 1f / 1.5f);
            wallGrey = PBRKit.Get("PBR_WallGrey", "Plaster", new Color(0.82f, 0.81f, 0.77f), 1f / 1.5f);
            wallTimber = PBRKit.Get("PBR_WallTimber", "WoodPlanks", new Color(0.62f, 0.5f, 0.42f), 1f / 1.6f);
            frameWhite = PBRKit.Get("PBR_WindowFrameWhite", "PaintedMetal", new Color(0.93f, 0.93f, 0.91f), 2f, 0.85f);
            frameBrown = PBRKit.Get("PBR_WindowFrameBrown", "WoodGrain", new Color(0.55f, 0.4f, 0.3f), 2f);
            glass = PBRKit.Get("PBR_WindowGlass", "Glass", Color.white, 1f, 1f, 0.1f);
            MakeTransparent(glass, 0.22f);
            glass.color = new Color(0.16f, 0.19f, 0.21f, 0.22f);
            doorGlass = PBRKit.Get("PBR_DoorGlass", "Glass", new Color(0.12f, 0.14f, 0.15f), 1f, 1f, 0.2f);
            roomDark = Mat("WindowRoomDark", new Color(0.05f, 0.045f, 0.04f), 0.3f, 0.05f);
            sillStone = PBRKit.Get("PBR_SillGranite", "Granite", new Color(0.95f, 0.95f, 0.95f), 1f / 0.6f);
            sillMetal = PBRKit.Get("PBR_SillAlu", "Brushed", new Color(0.62f, 0.63f, 0.64f), 2f, 0.9f, 0.7f);
            gutter = PBRKit.Get("PBR_GutterZinc", "Brushed", new Color(0.55f, 0.56f, 0.57f), 2f, 0.7f, 0.8f);
            handle = PBRKit.Get("PBR_DoorHandleSteel", "Brushed", new Color(0.8f, 0.8f, 0.8f), 4f, 1f, 1f);
            canopyMat = PBRKit.Get("PBR_CanopyConcrete", "Concrete", new Color(0.85f, 0.85f, 0.83f), 0.5f);
            shutterGreen = PBRKit.Get("PBR_ShutterGreen", "Louvre", new Color(0.24f, 0.42f, 0.28f), 1f);
            shutterRed = PBRKit.Get("PBR_ShutterOxblood", "Louvre", new Color(0.55f, 0.18f, 0.14f), 1f);
            shutterBrown = PBRKit.Get("PBR_ShutterBrown", "Louvre", new Color(0.48f, 0.34f, 0.22f), 1f);
            rollerGrey = PBRKit.Get("PBR_RollerShutter", "Louvre", new Color(0.62f, 0.62f, 0.6f), 1f);
            interiorDark = new[] { WindowInterior("WinInteriorCurtainDark", 0, false), WindowInterior("WinInteriorSheerDark", 1, false), WindowInterior("WinInteriorBlindDark", 2, false) };
            interiorLit = new[] { WindowInterior("WinInteriorCurtainLit", 0, true), WindowInterior("WinInteriorSheerLit", 1, true), WindowInterior("WinInteriorBlindLit", 2, true) };
        }

        /// <summary>Back wall of the small "room" behind each window: curtains / sheer / blinds, dark or lit from inside.</summary>
        private static Material WindowInterior(string name, int kind, bool lit)
        {
            const int S = 128;
            var px = new Color[S * S];
            for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float u = (x + 0.5f) / S, v = (y + 0.5f) / S;
                Color room = Color.Lerp(new Color(0.18f, 0.15f, 0.12f), new Color(0.32f, 0.27f, 0.2f), v) * (0.8f + 0.2f * PBRKit.Fbm(u, v, 4, 3, 7));
                if (u > 0.55f && u < 0.85f && v < 0.35f) room *= 0.4f;              // furniture silhouette
                if (v > 0.78f && u > 0.35f && u < 0.6f) room = Color.Lerp(room, new Color(1f, 0.9f, 0.7f), 0.5f); // ceiling lamp glow
                Color c = room;
                if (kind == 0)
                {
                    float fold = Mathf.Sin(u * 70f) * 0.5f + 0.5f;
                    float side = Mathf.Max(Mathf.InverseLerp(0.3f, 0.0f, u), Mathf.InverseLerp(0.7f, 1f, u));
                    if (side > 0f) c = new Color(0.55f, 0.42f, 0.3f) * (0.7f + 0.3f * fold);
                }
                else if (kind == 1)
                {
                    float fold = Mathf.Sin(u * 90f) * 0.5f + 0.5f;
                    c = Color.Lerp(room, new Color(0.85f, 0.83f, 0.78f) * (0.85f + 0.15f * fold), 0.62f);
                }
                else
                {
                    float slat = Mathf.Repeat(v * 30f, 1f);
                    c = v > 0.42f ? new Color(0.7f, 0.68f, 0.62f) * (slat < 0.15f ? 0.55f : 0.95f) : room;
                }
                c.a = 1f;
                px[y * S + x] = c;
            }
            string tPath = $"{TexDir}/T_{name}.png";
            var tex = new Texture2D(S, S, TextureFormat.RGB24, true);
            tex.SetPixels(px); tex.Apply();
            System.IO.File.WriteAllBytes(tPath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(tPath);
            var t2 = AssetDatabase.LoadAssetAtPath<Texture2D>(tPath);
            string mPath = $"{MatDir}/M_{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(mPath);
            if (m == null) { m = new Material(Shader.Find("Standard")); AssetDatabase.CreateAsset(m, mPath); }
            m.mainTexture = t2;
            m.color = lit ? Color.white : new Color(0.35f, 0.35f, 0.38f);
            m.SetFloat("_Glossiness", 0.05f);
            m.enableInstancing = true;
            if (lit)
            {
                m.EnableKeyword("_EMISSION");
                m.SetTexture("_EmissionMap", t2);
                m.SetColor("_EmissionColor", new Color(1.5f, 1.05f, 0.6f));
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            }
            else { m.DisableKeyword("_EMISSION"); m.SetColor("_EmissionColor", Color.black); }
            EditorUtility.SetDirty(m);
            return m;
        }

        private static Material WallMat(FacadeStyle s, bool ground)
        {
            switch (s)
            {
                case FacadeStyle.PlasterCream: return wallCream;
                case FacadeStyle.ApartmentBlock: return wallGrey;
                case FacadeStyle.Timber: return ground ? wallWhite : wallTimber;
                default: return wallWhite;
            }
        }

        public static GameObject Build(BuildingSpec s, Func<Vector2, float> groundY, Transform parent, System.Random rnd)
        {
            var pts = new List<Vector2>(s.footprint);
            if (SignedArea(pts) < 0) pts.Reverse(); // CCW seen from above
            float area = Mathf.Abs(SignedArea(pts));

            float gMin = float.MaxValue, gMax = float.MinValue;
            foreach (var p in pts) { float y = groundY(p); gMin = Mathf.Min(gMin, y); gMax = Mathf.Max(gMax, y); }
            float bottom = gMin - 0.8f;
            float floor0 = gMax + 0.2f;
            float top = floor0 + s.levels * FacadeTextures.StoreyHeight;

            Material Facade(bool ground, int variant) => WallMat(s.style, ground);
            // per-window state must match between the LOD meshes, so it comes from a hash, not the shared random stream
            int PickVariant(int edge, int storey, int bay)
            {
                uint h = unchecked((uint)(s.id * 73856093L) ^ (uint)(edge * 19349663) ^ (uint)(storey * 83492791) ^ (uint)(bay * 2654435761u));
                h ^= h >> 15; h *= 2246822519u; h ^= h >> 13;
                double r = (h % 10000) / 10000.0;
                return r < 0.12 ? 2 : r < 0.42 ? 1 : 0;
            }

            var door = DoorPlacement(pts, s.doorToward);
            // one shutter colour per house (Swiss villages: green, oxblood or natural wood)
            Material shutter = s.style == FacadeStyle.Timber ? (rnd.NextDouble() < 0.6 ? shutterGreen : shutterBrown) : rnd.NextDouble() < 0.7 ? shutterGreen : shutterRed;
            Material frame = s.style == FacadeStyle.ApartmentBlock || s.style == FacadeStyle.Timber ? frameBrown : frameWhite;
            int interiorKind = rnd.Next(3);
            bool hasChimney = rnd.NextDouble() < 0.65;
            float chimneyT = (float)(rnd.NextDouble() * 2 - 1);

            // level 0 = full detail, level 1 = distance LOD (openings, glass and room depth; no frames, shutters, gutters)
            MeshBuilder Geometry(int level)
            {
            var mb = new MeshBuilder();
            bool record = level == 0 && RecordWindows;

            // ---- walls with real window openings
            float uRun = 0f;
            for (int i = 0; i < pts.Count; i++)
            {
                Vector2 a = pts[i], b = pts[(i + 1) % pts.Count];
                float len = Vector2.Distance(a, b);
                if (len < 0.05f) continue;
                Vector2 dir = (b - a) / len, outward = new Vector2(dir.y, -dir.x);
                float uBase = uRun; uRun += len;
                Vector3 Wp(float sAlong, float y, float depth) => new Vector3(a.x + dir.x * sAlong - outward.x * depth, y, a.y + dir.y * sAlong - outward.y * depth);
                void WallRect(Material m, float s0, float s1, float y0, float y1)
                {
                    if (s1 - s0 < 1e-3f || y1 - y0 < 1e-3f) return;
                    mb.Quad(m, Wp(s0, y0, 0), Wp(s0, y1, 0), Wp(s1, y1, 0), Wp(s1, y0, 0),
                        new Vector2(uBase + s0, y0), new Vector2(uBase + s0, y1), new Vector2(uBase + s1, y1), new Vector2(uBase + s1, y0));
                }

                // plinth (slightly proud of the wall, with a top ledge)
                mb.Quad(plinth, Wp(0, bottom, -0.04f), Wp(0, floor0, -0.04f), Wp(len, floor0, -0.04f), Wp(len, bottom, -0.04f),
                    new Vector2(uBase, bottom), new Vector2(uBase, floor0), new Vector2(uBase + len, floor0), new Vector2(uBase + len, bottom));
                mb.Quad(plinth, Wp(0, floor0, -0.04f), Wp(0, floor0, 0), Wp(len, floor0, 0), Wp(len, floor0, -0.04f),
                    new Vector2(uBase, 0), new Vector2(uBase, 0.04f), new Vector2(uBase + len, 0.04f), new Vector2(uBase + len, 0));

                int bays = Mathf.Max(1, Mathf.RoundToInt(len / FacadeTextures.BayWidth));
                bool blank = len < 2.2f || area < 30f;  // tiny walls and sheds: no windows
                float bayLen = len / bays;
                bool doorEdge = door.HasValue && Vector2.Distance(door.Value.p, (a + b) / 2) < 0.05f;
                for (int f = 0; f < s.levels; f++)
                {
                    float y0 = floor0 + f * FacadeTextures.StoreyHeight, y1 = y0 + FacadeTextures.StoreyHeight;
                    var wall = Facade(f == 0, 0);
                    if (blank) { WallRect(wall, 0, len, y0, y1); continue; }
                    for (int k = 0; k < bays; k++)
                    {
                        float sA = k * bayLen, sB = sA + bayLen, sc = (sA + sB) / 2;
                        var spec = WindowSpec(s.style, f, bayLen);
                        bool skip = spec.w < 0.55f || (doorEdge && f == 0 && Mathf.Abs(sc - len / 2) < spec.w / 2 + (s.style == FacadeStyle.ApartmentBlock ? 1.0f : 1.3f));
                        if (skip) { WallRect(wall, sA, sB, y0, y1); continue; }
                        float s0 = sc - spec.w / 2, s1 = sc + spec.w / 2, ys = y0 + spec.sill, ye = ys + spec.h;
                        WallRect(wall, sA, s0, y0, y1);
                        WallRect(wall, s1, sB, y0, y1);
                        WallRect(wall, s0, s1, y0, ys);
                        WallRect(wall, s0, s1, ye, y1);
                        int variant = PickVariant(i, f, k);
                        Window(mb, Wp, dir, outward, s0, s1, ys, ye, s.style, f, variant, wall, frame, shutter, interiorKind, uBase, s.id, level, record);
                    }
                }
            }

            // ---- roof
            var obb = MinAreaRect(pts);
            float rectangularity = area / (obb.halfA * obb.halfB * 4f);
            bool church = s.type == "church" || s.type == "chapel";
            if (rectangularity > 0.72f && area > 25f)
            {
                float pitch = s.style == FacadeStyle.ApartmentBlock ? 14f : s.style == FacadeStyle.Timber ? 24f : 32f;
                if (church) pitch = 40f;
                float over = s.style == FacadeStyle.Timber ? 1.1f : 0.7f;
                GableRoof(mb, obb, top, pitch, over, s.style == FacadeStyle.ApartmentBlock ? roofEternit : roofTiles, Facade(s.levels == 1, 0), s.style == FacadeStyle.Timber ? 0.7f : 0.5f);
                if (area > 30f && level == 0) Gutters(mb, obb, top, pitch, over, s.style == FacadeStyle.Timber ? 0.7f : 0.5f, groundY);
                if (!church && hasChimney)
                {
                    var c = obb.center + obb.axisA * obb.halfA * 0.4f * chimneyT + obb.axisB * obb.halfB * 0.35f;
                    float ridge = top + obb.halfB * Mathf.Tan(pitch * Mathf.Deg2Rad);
                    mb.Box(chimney, new Vector3(c.x, ridge - 0.3f, c.y), new Vector3(0.5f, 1.6f, 0.5f), obb.yaw);
                    mb.Box(plinth, new Vector3(c.x, ridge + 0.55f, c.y), new Vector3(0.62f, 0.08f, 0.62f), obb.yaw);
                }
            }
            else
            {
                FlatRoof(mb, pts, top, roofGravel, plinth);
            }

            // ---- church tower
            if (church)
            {
                // the tower stands at one end INSIDE the footprint: outside it, it could end up on a path or a road
                var tc = obb.center + obb.axisA * Mathf.Max(0f, obb.halfA - 1.9f);
                float tb = groundY(tc) - 0.5f, th = top + 14f;
                mb.Box(stone, new Vector3(tc.x, (tb + th) / 2, tc.y), new Vector3(3.6f, th - tb, 3.6f), obb.yaw);
                Spire(mb, new Vector3(tc.x, th, tc.y), 2.1f, 8f, obb.yaw, roofEternit);
                if (s.type == "church" || !ChurchTower.HasValue) ChurchTower = new Vector3(tc.x, th - 2f, tc.y);      // where the bell hangs
                mb.Box(FacadeTextures.Get(FacadeStyle.PlasterWhite, 1), new Vector3(tc.x, th - 2f, tc.y), new Vector3(3.65f, 1.4f, 3.65f), obb.yaw, 3.2f);
            }

            // ---- balconies on the long side facing downhill (chalets + apartment blocks)
            if ((s.style == FacadeStyle.Timber || s.style == FacadeStyle.ApartmentBlock) && s.levels >= 2 && area > 60f)
                Balconies(mb, pts, floor0, s);

            // ---- front door + canopy + lamp facing the street (the player's building has its own scripted entrance)
            if (door.HasValue && !s.customEntrance)
            {
                if (level == 0) FrontDoor(mb, door.Value, floor0, groundY, rnd);
                else
                {
                    var (dp, dn, dyaw) = door.Value;
                    mb.Box(doorWood, new Vector3(dp.x, floor0 + 1.05f, dp.y) + new Vector3(dn.x, 0, dn.y) * 0.03f, new Vector3(1.0f, 2.1f, 0.06f), dyaw);
                    mb.Box(canopyMat, new Vector3(dp.x, floor0 + 2.55f, dp.y) + new Vector3(dn.x, 0, dn.y) * 0.5f, new Vector3(1.7f, 0.1f, 1.0f), dyaw);
                }
            }
            return mb;
            }

            var go = new GameObject($"Building_{s.id}_{s.type}");
            go.transform.SetParent(parent, false);
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.OccluderStatic);
            var renderers = new Renderer[2];
            Mesh lodMesh = null;
            for (int level = 0; level < 2; level++)
            {
                var mesh = Geometry(level).ToMesh($"Building_{s.id}_LOD{level}", out var mats);
                AssetDatabase.CreateAsset(mesh, $"Assets/_Project/Art/Models/Village/Building_{s.id}_LOD{level}.asset");
                var lod = new GameObject("LOD" + level);
                lod.transform.SetParent(go.transform, false);
                lod.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = lod.AddComponent<MeshRenderer>(); mr.sharedMaterials = mats;
                renderers[level] = mr;
                GameObjectUtility.SetStaticEditorFlags(lod.gameObject, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic);
                if (level == 1) lodMesh = mesh;
            }
            // collisions use the simpler LOD mesh (same walls and openings, no window furniture)
            go.AddComponent<MeshCollider>().sharedMesh = lodMesh;
            var group = go.AddComponent<LODGroup>();
            group.SetLODs(new[] { new LOD(0.16f, new[] { renderers[0] }), new LOD(0.006f, new[] { renderers[1] }) });
            group.RecalculateBounds();   // reference point = building centre (the meshes are in world space)
            group.fadeMode = LODFadeMode.None;
            return go;
        }


        // ------------------------------------------------------------------ roof shapes

        public struct OBB { public Vector2 center, axisA, axisB; public float halfA, halfB, yaw; }

        /// <summary>Minimum-area rectangle aligned to one of the polygon's edges. axisA = long axis.</summary>
        public static OBB MinAreaRect(List<Vector2> pts)
        {
            OBB best = default; float bestArea = float.MaxValue;
            for (int i = 0; i < pts.Count; i++)
            {
                Vector2 e = pts[(i + 1) % pts.Count] - pts[i];
                if (e.sqrMagnitude < 1e-4f) continue;
                Vector2 u = e.normalized, v = new Vector2(-u.y, u.x);
                float minU = float.MaxValue, maxU = float.MinValue, minV = float.MaxValue, maxV = float.MinValue;
                foreach (var p in pts) { float pu = Vector2.Dot(p, u), pv = Vector2.Dot(p, v); minU = Mathf.Min(minU, pu); maxU = Mathf.Max(maxU, pu); minV = Mathf.Min(minV, pv); maxV = Mathf.Max(maxV, pv); }
                float a = (maxU - minU) * (maxV - minV);
                if (a >= bestArea) continue;
                bestArea = a;
                var c = u * (minU + maxU) / 2 + v * (minV + maxV) / 2;
                float hu = (maxU - minU) / 2, hv = (maxV - minV) / 2;
                if (hu >= hv) best = new OBB { center = c, axisA = u, axisB = v, halfA = hu, halfB = hv };
                else best = new OBB { center = c, axisA = v, axisB = -u, halfA = hv, halfB = hu };
            }
            best.yaw = Mathf.Atan2(best.axisA.x, best.axisA.y) * Mathf.Rad2Deg - 90f;
            return best;
        }

        /// <summary>Gable roof over the OBB: ridge along the long axis, overhang on all sides, gable triangles filled with facade.</summary>
        private static void GableRoof(MeshBuilder mb, OBB o, float wallTop, float pitch, float over, Material roof, Material gable, float thickness)
        {
            float tan = Mathf.Tan(pitch * Mathf.Deg2Rad);
            float ridgeY = wallTop + o.halfB * tan;
            float eaveY = wallTop - over * tan;
            float la = o.halfA + over, lb = o.halfB + over;
            Vector3 P(float a, float b, float y) { var p = o.center + o.axisA * a + o.axisB * b; return new Vector3(p.x, y, p.y); }

            Vector3 r0 = P(-la, 0, ridgeY), r1 = P(la, 0, ridgeY);
            Vector3 e0p = P(-la, lb, eaveY), e1p = P(la, lb, eaveY), e0n = P(-la, -lb, eaveY), e1n = P(la, -lb, eaveY);
            float slope = Mathf.Sqrt(lb * lb + (ridgeY - eaveY) * (ridgeY - eaveY));
            // top surfaces (+B side and -B side), UV in metres / 2
            // (clockwise as seen from above: axisB is axisA rotated 90 degrees counter-clockwise)
            // top surfaces in metres (u along the eave, v up the slope: tile rows run along the eave)
            float L2 = la * 2f;
            mb.Quad(roof, e0p, e1p, r1, r0, new Vector2(0, 0), new Vector2(L2, 0), new Vector2(L2, slope), new Vector2(0, slope));
            mb.Quad(roof, e0n, r0, r1, e1n, new Vector2(L2, 0), new Vector2(L2, slope), new Vector2(0, slope), new Vector2(0, 0));
            // ridge cap
            var ridgeDir = (r1 - r0).normalized;
            float ridgeYaw = Mathf.Atan2(ridgeDir.x, ridgeDir.z) * Mathf.Rad2Deg - 90f;
            mb.Box(roof, (r0 + r1) / 2 + Vector3.up * 0.06f, new Vector3(L2, 0.12f, 0.32f), ridgeYaw);
            // undersides (soffit), slightly lower = roof thickness, wound the other way
            Vector3 d = Vector3.down * thickness;
            mb.Quad(soffit, e0p + d, r0 + d, r1 + d, e1p + d, new Vector2(0, 0), new Vector2(slope, 0), new Vector2(slope, L2), new Vector2(0, L2));
            mb.Quad(soffit, e1n + d, r1 + d, r0 + d, e0n + d, new Vector2(0, L2), new Vector2(slope, L2), new Vector2(slope, 0), new Vector2(0, 0));
            // fascia boards along the eaves and verges
            float t = thickness;
            mb.Quad(soffit, e1p + d, e1p, e0p, e0p + d, Vector2.zero, new Vector2(0, t), new Vector2(L2, t), new Vector2(L2, 0));
            mb.Quad(soffit, e0n + d, e0n, e1n, e1n + d, Vector2.zero, new Vector2(0, t), new Vector2(L2, t), new Vector2(L2, 0));
            mb.Quad(soffit, e0p + d, e0p, r0, r0 + d, Vector2.zero, new Vector2(0, t), new Vector2(slope, t), new Vector2(slope, 0));
            mb.Quad(soffit, r0 + d, r0, e0n, e0n + d, Vector2.zero, new Vector2(0, t), new Vector2(slope, t), new Vector2(slope, 0));
            mb.Quad(soffit, e1n + d, e1n, r1, r1 + d, Vector2.zero, new Vector2(0, t), new Vector2(slope, t), new Vector2(slope, 0));
            mb.Quad(soffit, r1 + d, r1, e1p, e1p + d, Vector2.zero, new Vector2(0, t), new Vector2(slope, t), new Vector2(slope, 0));

            // gable triangles at both ends of the wall rectangle (world-scaled UVs continue the wall render)
            Vector3 g0a = P(-o.halfA, -o.halfB, wallTop), g0b = P(-o.halfA, o.halfB, wallTop), g0t = P(-o.halfA, 0, ridgeY);
            Vector3 g1a = P(o.halfA, o.halfB, wallTop), g1b = P(o.halfA, -o.halfB, wallTop), g1t = P(o.halfA, 0, ridgeY);
            Vector2 GU(Vector3 p) => new Vector2(Vector2.Dot(new Vector2(p.x, p.z), o.axisB), p.y);
            mb.Tri(gable, g0b, g0t, g0a, GU(g0b), GU(g0t), GU(g0a));
            mb.Tri(gable, g1b, g1t, g1a, GU(g1b), GU(g1t), GU(g1a));
        }

        /// <summary>Half-round gutters along both eaves and downpipes at the corners (zinc).</summary>
        private static void Gutters(MeshBuilder mb, OBB o, float wallTop, float pitch, float over, float thickness, Func<Vector2, float> groundY)
        {
            float tan = Mathf.Tan(pitch * Mathf.Deg2Rad);
            float eaveY = wallTop - over * tan - thickness - 0.05f;
            float la = o.halfA + over, lb = o.halfB + over + 0.08f;
            Vector3 P(float a, float b, float y) { var p = o.center + o.axisA * a + o.axisB * b; return new Vector3(p.x, y, p.y); }
            foreach (float side in new[] { 1f, -1f })
            {
                mb.Tube(gutter, new[] { P(-la, side * lb, eaveY), P(la, side * lb, eaveY) }, 0.065f, 8, true, 1f);
                foreach (float end in new[] { -1f, 1f })
                {
                    float a = end * (o.halfA - 0.25f);
                    float wallB = side * (o.halfB + 0.07f);
                    var foot = new Vector2(P(a, wallB, 0).x, P(a, wallB, 0).z);
                    float gy = groundY(foot);
                    var path = new List<Vector3>
                    {
                        P(a, side * lb, eaveY - 0.05f),
                        P(a, side * (lb - 0.1f), eaveY - 0.25f),
                        P(a, wallB, eaveY - 0.55f),
                        P(a, wallB, gy + 0.35f),
                        P(a, wallB + side * 0.18f, gy + 0.08f),
                    };
                    mb.Tube(gutter, path, 0.045f, 8, true, 1f);
                    // pipe brackets every ~2 m
                    for (float y = gy + 1.2f; y < eaveY - 0.8f; y += 2.1f)
                        mb.Box(gutter, P(a, wallB - side * 0.035f, y), new Vector3(0.11f, 0.03f, 0.11f), o.yaw);
                }
            }
        }

        private struct WinSpec { public float w, h, sill; }

        private static WinSpec WindowSpec(FacadeStyle style, int storey, float bayLen)
        {
            WinSpec s;
            switch (style)
            {
                case FacadeStyle.ApartmentBlock: s = new WinSpec { w = 1.75f, h = 1.45f, sill = 0.85f }; break;
                case FacadeStyle.Timber: s = storey > 0 ? new WinSpec { w = 0.95f, h = 1.2f, sill = 0.95f } : new WinSpec { w = 1.0f, h = 1.3f, sill = 0.9f }; break;
                default: s = new WinSpec { w = 1.0f, h = 1.38f, sill = 0.88f }; break;
            }
            s.w = Mathf.Min(s.w, bayLen - (style == FacadeStyle.ApartmentBlock ? 0.6f : 1.4f));
            return s;
        }

        /// <summary>
        /// A real window in a wall opening [s0,s1] x [ys,ye]: plaster reveals, a dark room box behind,
        /// curtains/blinds on its back wall, transparent glass, painted frame with mullion, stone or alu sill,
        /// and louvred shutters (open against the wall or closed) or a roller shutter for apartment blocks.
        /// variant: 0 dark (runtime may light it), 1 shutters closed, 2 lit from inside.
        /// </summary>
        private static void Window(MeshBuilder mb, Func<float, float, float, Vector3> Wp, Vector2 dir2, Vector2 out2, float s0, float s1, float ys, float ye,
            FacadeStyle style, int storey, int variant, Material wall, Material frame, Material shutter, int interiorKind, float uBase, long buildingId, int level, bool record)
        {
            const float reveal = 0.16f, room = 0.34f, fw = 0.075f;
            Vector3 dir = new Vector3(dir2.x, 0, dir2.y), outward = new Vector3(out2.x, 0, out2.y);
            float yaw = Mathf.Atan2(dir2.x, dir2.y) * Mathf.Rad2Deg - 90f;
            float w = s1 - s0, h = ye - ys, sc = (s0 + s1) / 2;
            bool apartment = style == FacadeStyle.ApartmentBlock;

            // reveals (wall render, world-ish UVs)
            mb.QuadFacing(wall, Wp(s0, ys, 0), Wp(s0, ye, 0), Wp(s0, ye, reveal), Wp(s0, ys, reveal), dir, new Vector2(0, ys), new Vector2(0, ye), new Vector2(reveal, ye), new Vector2(reveal, ys));
            mb.QuadFacing(wall, Wp(s1, ys, 0), Wp(s1, ye, 0), Wp(s1, ye, reveal), Wp(s1, ys, reveal), -dir, new Vector2(0, ys), new Vector2(0, ye), new Vector2(reveal, ye), new Vector2(reveal, ys));
            mb.QuadFacing(wall, Wp(s0, ye, 0), Wp(s1, ye, 0), Wp(s1, ye, reveal), Wp(s0, ye, reveal), Vector3.down, new Vector2(uBase + s0, 0), new Vector2(uBase + s1, 0), new Vector2(uBase + s1, reveal), new Vector2(uBase + s0, reveal));
            mb.QuadFacing(wall, Wp(s0, ys, 0), Wp(s1, ys, 0), Wp(s1, ys, reveal), Wp(s0, ys, reveal), Vector3.up, new Vector2(uBase + s0, 0), new Vector2(uBase + s1, 0), new Vector2(uBase + s1, reveal), new Vector2(uBase + s0, reveal));

            // room box behind the glass (gives parallax depth through the window)
            float d0 = reveal, d1 = reveal + room;
            var back = variant == 2 ? interiorLit[interiorKind] : interiorDark[interiorKind];
            mb.QuadFacing(back, Wp(s0, ys, d1), Wp(s0, ye, d1), Wp(s1, ye, d1), Wp(s1, ys, d1), outward, new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1), new Vector2(0, 0));
            mb.QuadFacing(roomDark, Wp(s0, ys, d0), Wp(s0, ye, d0), Wp(s0, ye, d1), Wp(s0, ys, d1), dir, Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
            mb.QuadFacing(roomDark, Wp(s1, ys, d0), Wp(s1, ye, d0), Wp(s1, ye, d1), Wp(s1, ys, d1), -dir, Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
            mb.QuadFacing(roomDark, Wp(s0, ye, d0), Wp(s1, ye, d0), Wp(s1, ye, d1), Wp(s0, ye, d1), Vector3.down, Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
            mb.QuadFacing(roomDark, Wp(s0, ys, d0), Wp(s1, ys, d0), Wp(s1, ys, d1), Wp(s0, ys, d1), Vector3.up, Vector2.zero, Vector2.up, Vector2.one, Vector2.right);

            if (level > 0)
            {
                // distance LOD: just the glass (closed shutters shown as a flat leaf)
                var lodMat = variant == 1 ? (apartment ? rollerGrey : shutter) : glass;
                mb.QuadFacing(lodMat, Wp(s0, ys, reveal - 0.02f), Wp(s0, ye, reveal - 0.02f), Wp(s1, ye, reveal - 0.02f), Wp(s1, ys, reveal - 0.02f), outward,
                    Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
                return;
            }

            // frame: outer frame, sash mullion, glazing bar on older houses
            float fd = reveal - 0.03f;      // frame centre depth
            Vector3 C(float sAlong, float y, float depth) => Wp(sAlong, y, depth);
            mb.Box(frame, C(s0 + fw / 2, (ys + ye) / 2, fd), new Vector3(fw, h, 0.08f), yaw, 0.5f);
            mb.Box(frame, C(s1 - fw / 2, (ys + ye) / 2, fd), new Vector3(fw, h, 0.08f), yaw, 0.5f);
            mb.Box(frame, C(sc, ye - fw / 2, fd), new Vector3(w, fw, 0.08f), yaw, 0.5f);
            mb.Box(frame, C(sc, ys + fw * 0.6f, fd), new Vector3(w, fw * 1.2f, 0.09f), yaw, 0.5f);
            float mull = apartment ? s0 + w * 0.36f : sc;
            mb.Box(frame, C(mull, (ys + ye) / 2, fd - 0.005f), new Vector3(0.085f, h - fw, 0.075f), yaw, 0.5f);
            if (!apartment)
            {
                // sash frames (each casement has its own frame inside the outer frame)
                float sashW = 0.045f, gy = ys + fw + (h - 2 * fw) * 0.66f;
                foreach (var (l, r) in new[] { (s0 + fw, mull - 0.0425f), (mull + 0.0425f, s1 - fw) })
                {
                    mb.Box(frame, C(l + sashW / 2, (ys + ye) / 2, fd - 0.012f), new Vector3(sashW, h - 2 * fw, 0.05f), yaw, 0.5f);
                    mb.Box(frame, C(r - sashW / 2, (ys + ye) / 2, fd - 0.012f), new Vector3(sashW, h - 2 * fw, 0.05f), yaw, 0.5f);
                    if (style != FacadeStyle.PlasterWhite || (buildingId % 2 == 0))
                        mb.Box(frame, C((l + r) / 2, gy, fd - 0.012f), new Vector3(r - l, 0.03f, 0.04f), yaw, 0.5f);
                }
                // window handle on the right-hand casement
                mb.Box(handle, C(mull + 0.07f, (ys + ye) / 2, fd - 0.05f), new Vector3(0.02f, 0.12f, 0.02f), yaw);
            }
            // glass (transparent; the room box shows through)
            mb.QuadFacing(glass, Wp(s0 + fw, ys + fw, reveal - 0.02f), Wp(s0 + fw, ye - fw, reveal - 0.02f), Wp(s1 - fw, ye - fw, reveal - 0.02f), Wp(s1 - fw, ys + fw, reveal - 0.02f), outward,
                Vector2.zero, Vector2.up, Vector2.one, Vector2.right);

            // sill: projects 6 cm past the wall, slopes slightly, drip edge
            var sill = apartment ? sillMetal : sillStone;
            float sillOut = 0.07f, sillLen = reveal + sillOut;
            mb.Box(sill, C(sc, ys - 0.025f, (reveal - sillOut) / 2), new Vector3(w + (apartment ? 0.06f : 0.14f), 0.05f, sillLen), yaw, 1f);

            // shutters
            if (apartment)
            {
                // roller-shutter guide rails in the reveal + the shutter itself (down when closed, partly down otherwise)
                mb.Box(sillMetal, C(s0 + 0.02f, (ys + ye) / 2, 0.05f), new Vector3(0.035f, h, 0.05f), yaw, 1f);
                mb.Box(sillMetal, C(s1 - 0.02f, (ys + ye) / 2, 0.05f), new Vector3(0.035f, h, 0.05f), yaw, 1f);
                float drop = variant == 1 ? h : h * (0.06f + 0.25f * (float)((buildingId * 31 + storey * 7 + (long)(sc * 10)) % 10) / 10f);
                mb.BoxUnit(rollerGrey, C(sc, ye - drop / 2, 0.05f), new Vector3(w - 0.04f, drop, 0.02f), yaw);
                mb.Box(sillMetal, C(sc, ye - drop - 0.02f, 0.05f), new Vector3(w - 0.04f, 0.04f, 0.04f), yaw, 1f);   // bottom bar
            }
            else
            {
                float lw = w / 2 + 0.02f, lh = h + 0.04f, t = 0.035f;
                if (variant == 1)
                {
                    // closed: both leaves in the opening, flush with the wall face
                    mb.BoxUnit(shutter, C(s0 + lw / 2 - 0.02f, (ys + ye) / 2, 0.025f), new Vector3(lw - 0.01f, h - 0.01f, t), yaw);
                    mb.BoxUnit(shutter, C(s1 - lw / 2 + 0.02f, (ys + ye) / 2, 0.025f), new Vector3(lw - 0.01f, h - 0.01f, t), yaw);
                }
                else
                {
                    // open: folded back flat against the wall either side, with hinge pins and holdbacks
                    mb.BoxUnit(shutter, C(s0 - lw / 2 - 0.03f, (ys + ye) / 2, -0.03f), new Vector3(lw, lh, t), yaw);
                    mb.BoxUnit(shutter, C(s1 + lw / 2 + 0.03f, (ys + ye) / 2, -0.03f), new Vector3(lw, lh, t), yaw);
                    foreach (float yy in new[] { ys + 0.2f, ye - 0.2f })
                    {
                        mb.Box(handle, C(s0 - 0.015f, yy, -0.03f), new Vector3(0.03f, 0.03f, 0.05f), yaw);
                        mb.Box(handle, C(s1 + 0.015f, yy, -0.03f), new Vector3(0.03f, 0.03f, 0.05f), yaw);
                    }
                    mb.Box(handle, C(s0 - lw - 0.08f, ys + 0.1f, -0.03f), new Vector3(0.04f, 0.06f, 0.06f), yaw);
                    mb.Box(handle, C(s1 + lw + 0.08f, ys + 0.1f, -0.03f), new Vector3(0.04f, 0.06f, 0.06f), yaw);
                }
            }

            // dark windows can be lit at runtime: the glow quad sits on the back wall of the room box
            if (variant == 0 && record)
            {
                var c = Wp(sc, (ys + ye) / 2, d1 - 0.012f);
                Windows.Add(new WindowSlot { centre = c, outward = out2, size = new Vector2(w - 0.02f, h - 0.02f), building = buildingId, storey = storey });
            }
        }

        /// <summary>Panel door in a stone surround with a concrete canopy, wall lamp, granite step(s) down to the ground.</summary>
        private static void FrontDoor(MeshBuilder mb, (Vector2 p, Vector2 n, float yaw) door, float floor0, Func<Vector2, float> groundY, System.Random rnd)
        {
            var (p, n2, yaw) = door;
            Vector3 n = new Vector3(n2.x, 0, n2.y);
            Vector3 side = Vector3.Cross(Vector3.up, n).normalized;
            Vector3 b = new Vector3(p.x, floor0, p.y);
            const float dw = 1.0f, dh = 2.1f;
            // surround (granite jambs + lintel)
            mb.Box(sillStone, b + side * (dw / 2 + 0.07f) + Vector3.up * (dh / 2) + n * 0.03f, new Vector3(0.14f, dh, 0.08f), yaw, 1f);
            mb.Box(sillStone, b - side * (dw / 2 + 0.07f) + Vector3.up * (dh / 2) + n * 0.03f, new Vector3(0.14f, dh, 0.08f), yaw, 1f);
            mb.Box(sillStone, b + Vector3.up * (dh + 0.08f) + n * 0.035f, new Vector3(dw + 0.32f, 0.16f, 0.09f), yaw, 1f);
            // leaf with raised panels and a glazed upper panel
            mb.Box(doorWood, b + Vector3.up * (dh / 2) + n * 0.02f, new Vector3(dw, dh, 0.05f), yaw, 1f);
            mb.Box(doorWood, b + Vector3.up * 0.55f + n * 0.05f + side * 0.22f, new Vector3(0.36f, 0.7f, 0.02f), yaw, 1f);
            mb.Box(doorWood, b + Vector3.up * 0.55f + n * 0.05f - side * 0.22f, new Vector3(0.36f, 0.7f, 0.02f), yaw, 1f);
            mb.Box(doorGlass, b + Vector3.up * 1.45f + n * 0.047f, new Vector3(0.7f, 0.75f, 0.01f), yaw, 1f);
            mb.Box(doorWood, b + Vector3.up * 1.45f + n * 0.055f, new Vector3(0.04f, 0.75f, 0.02f), yaw, 1f);
            // lever handle + escutcheon + letter slot
            mb.Box(handle, b + Vector3.up * 1.02f + n * 0.055f - side * 0.38f, new Vector3(0.05f, 0.22f, 0.012f), yaw);
            mb.Box(handle, b + Vector3.up * 1.05f + n * 0.09f - side * 0.33f, new Vector3(0.13f, 0.022f, 0.022f), yaw);
            mb.Box(handle, b + Vector3.up * 0.95f + n * 0.05f, new Vector3(0.3f, 0.05f, 0.012f), yaw);
            // canopy on two brackets
            mb.Box(canopyMat, b + Vector3.up * 2.55f + n * 0.5f, new Vector3(1.7f, 0.1f, 1.0f), yaw, 1f);
            mb.Box(metalRail, b + Vector3.up * 2.38f + n * 0.4f + side * 0.75f, new Vector3(0.04f, 0.3f, 0.75f), yaw, 1f);
            mb.Box(metalRail, b + Vector3.up * 2.38f + n * 0.4f - side * 0.75f, new Vector3(0.04f, 0.3f, 0.75f), yaw, 1f);
            // wall lamp beside the door
            mb.Box(metalRail, b + Vector3.up * 2.05f + n * 0.06f + side * 0.85f, new Vector3(0.12f, 0.2f, 0.08f), yaw);
            mb.Box(lampGlow, b + Vector3.up * 2.05f + n * 0.13f + side * 0.85f, new Vector3(0.1f, 0.16f, 0.06f), yaw);
            // granite steps down to the real ground level
            float gy = groundY(p + n2 * 0.6f);
            float drop = floor0 - gy;
            int steps = Mathf.Clamp(Mathf.CeilToInt((drop - 0.02f) / 0.17f), 1, 6);
            float rise = drop / steps;
            for (int i = 0; i < steps; i++)
            {
                float top = floor0 - i * rise;
                float depth = 0.32f * (i + 1);
                mb.Box(sillStone, new Vector3(p.x, top - rise / 2 - 0.02f, p.y) + n * (depth / 2), new Vector3(1.5f + i * 0.1f, rise + 0.04f, depth), yaw, 1f);
            }
            // doormat
            mb.Box(roomDark, b + n * 0.35f + Vector3.up * 0.005f, new Vector3(0.8f, 0.012f, 0.5f), yaw);
        }

        private static void Spire(MeshBuilder mb, Vector3 baseCenter, float half, float height, float yaw, Material m)
        {
            var q = Quaternion.Euler(0, yaw, 0);
            var tip = baseCenter + Vector3.up * height;
            Vector3 C(float x, float z) => baseCenter + q * new Vector3(x * half, 0, z * half);
            var c = new[] { C(-1, -1), C(-1, 1), C(1, 1), C(1, -1) };
            for (int i = 0; i < 4; i++)
                mb.Tri(m, c[(i + 1) % 4], tip, c[i], Vector2.zero, new Vector2(0.5f, 3), Vector2.right);
        }

        /// <summary>Flat roof with a parapet: ear-clipped footprint polygon.</summary>
        private static void FlatRoof(MeshBuilder mb, List<Vector2> pts, float top, Material roof, Material edge)
        {
            var idx = EarClip(pts);
            for (int i = 0; i < idx.Count; i += 3)
            {
                Vector2 a = pts[idx[i]], b = pts[idx[i + 1]], c = pts[idx[i + 2]];
                // ear clipping returns CCW (from above) triangles; Unity front faces are clockwise from the viewer above
                mb.Tri(roof, new Vector3(a.x, top, a.y), new Vector3(c.x, top, c.y), new Vector3(b.x, top, b.y), a / 2, c / 2, b / 2);
            }
            for (int i = 0; i < pts.Count; i++)
            {
                Vector2 a = pts[i], b = pts[(i + 1) % pts.Count];
                float len = Vector2.Distance(a, b);
                if (len < 0.05f) continue;
                Vector2 n = new Vector2(b.y - a.y, -(b.x - a.x)) / len;
                Vector2 mid = (a + b) / 2;
                mb.Box(edge, new Vector3(mid.x, top + 0.2f, mid.y) - new Vector3(n.x, 0, n.y) * 0.08f, new Vector3(len + 0.16f, 0.4f, 0.16f), Mathf.Atan2(b.x - a.x, b.y - a.y) * Mathf.Rad2Deg - 90f);
            }
        }

        // ------------------------------------------------------------------ details

        private static void Balconies(MeshBuilder mb, List<Vector2> pts, float floor0, BuildingSpec s)
        {
            // pick the longest edge whose outward normal points most downhill
            int best = -1; float bestScore = 0f;
            for (int i = 0; i < pts.Count; i++)
            {
                Vector2 a = pts[i], b = pts[(i + 1) % pts.Count];
                float len = Vector2.Distance(a, b);
                if (len < 5f) continue;
                Vector2 n = new Vector2(b.y - a.y, -(b.x - a.x)) / len;
                float score = len * (0.3f + Mathf.Max(0f, Vector2.Dot(n, s.downhill)));
                if (score > bestScore) { bestScore = score; best = i; }
            }
            if (best < 0) return;
            Vector2 p0 = pts[best], p1 = pts[(best + 1) % pts.Count];
            float L = Vector2.Distance(p0, p1);
            Vector2 dir = (p1 - p0) / L, nn = new Vector2(dir.y, -dir.x);
            float yaw = Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg - 90f;
            float bl = L * 0.72f, depth = 1.25f;
            Vector2 c = (p0 + p1) / 2 + nn * (depth / 2);
            bool chalet = s.style == FacadeStyle.Timber;
            for (int f = 1; f < s.levels; f++)
            {
                float y = floor0 + f * FacadeTextures.StoreyHeight;
                var slab = new Vector3(c.x, y - 0.08f, c.y);
                mb.Box(chalet ? timberRail : plinth, slab, new Vector3(bl, 0.16f, depth), yaw);
                Vector3 front = slab + new Vector3(nn.x, 0, nn.y) * (depth / 2 - 0.04f);
                if (chalet)
                {
                    int n = Mathf.FloorToInt(bl / 0.22f);
                    for (int k = 0; k <= n; k++)
                    {
                        var pk = front + new Vector3(dir.x, 0, dir.y) * (-bl / 2 + k * bl / n);
                        mb.Box(timberRail, pk + Vector3.up * 0.5f, new Vector3(0.14f, 0.85f, 0.04f), yaw);
                    }
                    mb.Box(timberRail, front + Vector3.up * 0.95f, new Vector3(bl, 0.08f, 0.1f), yaw);
                    // geraniums in flower boxes along the rail
                    mb.Box(timberRail, front + Vector3.up * 1.08f + new Vector3(nn.x, 0, nn.y) * 0.1f, new Vector3(bl * 0.9f, 0.2f, 0.24f), yaw);
                    mb.Box(geranium, front + Vector3.up * 1.26f + new Vector3(nn.x, 0, nn.y) * 0.1f, new Vector3(bl * 0.88f, 0.18f, 0.3f), yaw);
                }
                else
                {
                    mb.Box(metalRail, front + Vector3.up * 0.5f, new Vector3(bl, 0.9f, 0.03f), yaw);
                }
            }
        }

        private static (Vector2 p, Vector2 n, float yaw)? DoorPlacement(List<Vector2> pts, Vector2? toward)
        {
            if (!toward.HasValue) return null;
            int best = -1; float bestD = float.MaxValue;
            for (int i = 0; i < pts.Count; i++)
            {
                Vector2 a = pts[i], b = pts[(i + 1) % pts.Count];
                if (Vector2.Distance(a, b) < 2.4f) continue;
                float d = Vector2.Distance((a + b) / 2, toward.Value);
                if (d < bestD) { bestD = d; best = i; }
            }
            if (best < 0) return null;
            Vector2 p0 = pts[best], p1 = pts[(best + 1) % pts.Count];
            Vector2 dir = (p1 - p0).normalized;
            return ((p0 + p1) / 2, new Vector2(dir.y, -dir.x), Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg - 90f);
        }

        /// <summary>Returns the door position/normal for a footprint (used by the builder for the player's home).</summary>
        public static (Vector2 p, Vector2 n, float yaw)? FindDoor(List<Vector2> footprint, Vector2 toward)
        {
            var pts = new List<Vector2>(footprint);
            if (SignedArea(pts) < 0) pts.Reverse();
            return DoorPlacement(pts, toward);
        }

        // ------------------------------------------------------------------ geometry utils

        public static float SignedArea(List<Vector2> p)
        {
            float a = 0;
            for (int i = 0; i < p.Count; i++) { var q = p[i]; var r = p[(i + 1) % p.Count]; a += q.x * r.y - r.x * q.y; }
            return a * 0.5f;
        }

        public static List<int> EarClip(List<Vector2> pts)
        {
            var result = new List<int>();
            var idx = new List<int>();
            for (int i = 0; i < pts.Count; i++) idx.Add(i);
            int guard = 0;
            while (idx.Count > 3 && guard++ < 5000)
            {
                bool clipped = false;
                for (int i = 0; i < idx.Count; i++)
                {
                    int i0 = idx[(i + idx.Count - 1) % idx.Count], i1 = idx[i], i2 = idx[(i + 1) % idx.Count];
                    Vector2 a = pts[i0], b = pts[i1], c = pts[i2];
                    if (Cross(b - a, c - b) <= 0) continue; // reflex
                    bool inside = false;
                    foreach (var j in idx)
                    {
                        if (j == i0 || j == i1 || j == i2) continue;
                        if (PointInTri(pts[j], a, b, c)) { inside = true; break; }
                    }
                    if (inside) continue;
                    result.Add(i0); result.Add(i1); result.Add(i2);
                    idx.RemoveAt(i);
                    clipped = true;
                    break;
                }
                if (!clipped) break; // degenerate polygon: give up on the rest
            }
            if (idx.Count == 3) { result.Add(idx[0]); result.Add(idx[1]); result.Add(idx[2]); }
            return result;
        }

        private static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;

        private static bool PointInTri(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float d1 = Cross(b - a, p - a), d2 = Cross(c - b, p - b), d3 = Cross(a - c, p - c);
            return d1 > 0 && d2 > 0 && d3 > 0;
        }
    }
}
