using System.Collections.Generic;
using NightShift.Apartment;
using NightShift.Audio;
using UnityEngine;
using static NightShift.EditorTools.BuildKit;

namespace NightShift.EditorTools.Village
{
    public static partial class VillageBuilder
    {
        private static bool gasSiteFound;
        private static Vector2 gasSite, gasToRoad;

        /// <summary>
        /// Fictional "Rigiblick Tankstelle &amp; Shop" on Luzernerstrasse at the west edge of the village.
        /// Picks the flattest free spot ~16 m off the main road, away from existing buildings.
        /// </summary>
        private static bool GasStationSite(out Vector2 site, out Vector2 toRoad)
        {
            if (gasSiteFound) { site = gasSite; toRoad = gasToRoad; return true; }
            site = default; toRoad = default;
            var centres = new System.Collections.Generic.List<Vector2>();
            foreach (var w in map.Ways) if (w.Tag("building") != null && w.IsClosed) centres.Add(Centroid(map.WayXZ(w)));
            float best = float.MaxValue;
            foreach (var w in map.Ways)
            {
                if (w.Tag("highway") != "primary") continue;
                var line = Resample(map.WayXZ(w), 6f);
                for (int i = 1; i < line.Count - 1; i++)
                {
                    float dx = line[i].x - VillageCentre.x;
                    if (dx > -380f || dx < -820f) continue;
                    var n = Normal(line, i);
                    foreach (var s in new[] { 1f, -1f })
                    {
                        var c = line[i] + n * (16f * s);
                        if (!map.DemRect.Contains(c) || GroundY(c) < LakeY + 2f) continue;
                        bool blocked = false;
                        foreach (var b in centres) if ((b - c).sqrMagnitude < 26f * 26f) { blocked = true; break; }
                        if (blocked) continue;
                        NearestRoadPoint(c, out float dOther, out _, k => k != "primary" && k != "path" && k != "footway");
                        if (dOther < 14f) continue;
                        float lo = float.MaxValue, hi = float.MinValue;
                        for (int a = 0; a < 8; a++)
                        {
                            float ang = a * Mathf.PI / 4;
                            float y = GroundY(c + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * 16f);
                            lo = Mathf.Min(lo, y); hi = Mathf.Max(hi, y);
                        }
                        float score = (hi - lo) * 10f + Mathf.Abs(dx + 600f) * 0.02f;
                        if (GroundY(c) < GroundY(line[i]) - 0.5f) score += 60f;   // prefer the uphill side, away from the lake and railway
                        if (score < best) { best = score; site = c; toRoad = -n * s; }
                    }
                }
            }
            if (best == float.MaxValue) return false;
            gasSiteFound = true; gasSite = site; gasToRoad = toRoad.normalized;
            toRoad = gasToRoad;
            return true;
        }

        private static float gasPadY;

        /// <summary>Levels the terrain under the forecourt to the height where it meets Luzernerstrasse,
        /// cutting into the hillside behind with a smooth embankment. Runs before buildings and trees.</summary>
        private static void FlattenGasSite()
        {
            if (!GasStationSite(out var site, out var toRoad)) return;
            var side = new Vector2(toRoad.y, -toRoad.x);
            gasPadY = GroundY(site + toRoad * 14f);
            var data = terrain.terrainData;
            int res = data.heightmapResolution;
            var r = map.DemRect;
            var h = data.GetHeights(0, 0, res, res);
            float target = (gasPadY - terrain.transform.position.y - 0.05f) / data.size.y;
            const float blend = 9f;
            int changed = 0;
            for (int z = 0; z < res; z++)
            for (int x = 0; x < res; x++)
            {
                var p = new Vector2(r.xMin + r.width * x / (res - 1), r.yMin + r.height * z / (res - 1));
                var d = p - site;
                float lx = Vector2.Dot(d, side), lz = Vector2.Dot(d, toRoad);
                if (lz > 14.5f) continue;                                  // never touch the road side
                float ox = Mathf.Max(0, Mathf.Abs(lx) - 15.5f);
                float oz = Mathf.Max(0, -19.5f - lz);
                float outside = Mathf.Sqrt(ox * ox + oz * oz);
                if (outside >= blend) continue;
                float w = 1f - Mathf.SmoothStep(0, 1, outside / blend);
                h[z, x] = Mathf.Lerp(h[z, x], target, w);
                changed++;
            }
            data.SetHeights(0, 0, h);
            Debug.Log($"[Night Shift] Gas station site levelled ({changed} height samples) at y={gasPadY:F1}.");
        }

        /// <summary>Driveway between the forecourt slab (local z = 11) and the edge of Luzernerstrasse, built along the
        /// real road edge so it follows the road's curve and height; lowered granite kerb ends at both sides.</summary>
        private static void BuildForecourtApron(Transform t, Material asphalt, Material concrete)
        {
            var mb = new MeshBuilder();
            Physics.SyncTransforms();
            var side = new Vector2(gasToRoad.y, -gasToRoad.x);
            float slabTop = t.position.y;
            const float halfOpen = 14.2f, step = 0.8f;
            Vector2? prevIn = null, prevOut = null; float prevYIn = 0, prevYOut = 0;
            for (float lx = -halfOpen; lx <= halfOpen + 0.01f; lx += step)
            {
                var inner = gasSite + side * lx + gasToRoad * 10.9f;
                // nearest point of the main road, then its paved edge on the station side (5 cm under the edge)
                float best = float.MaxValue; Vector2 q = inner; float half = 3.5f;
                foreach (var s in SurfsNear(inner))
                {
                    if (s.kind != "primary") continue;
                    float d = SegDist(s.a, s.b, inner, out var c);
                    if (d < best) { best = d; q = c; half = s.half; }
                }
                var outer = q + (inner - q).normalized * (half - 0.05f);
                float yOut = SurfaceY(outer) - 0.004f;            // meets the actual road mesh
                float yIn = slabTop;
                if (prevIn.HasValue)
                {
                    Vector3 a = new Vector3(prevIn.Value.x, prevYIn, prevIn.Value.y), b = new Vector3(inner.x, yIn, inner.y);
                    Vector3 c2 = new Vector3(outer.x, yOut, outer.y), d2 = new Vector3(prevOut.Value.x, prevYOut, prevOut.Value.y);
                    mb.QuadFacing(asphalt, a, b, c2, d2, Vector3.up, prevIn.Value / 3f, inner / 3f, outer / 3f, prevOut.Value / 3f);
                    // skirt under the apron edge toward the station so nothing shows below it
                }
                prevIn = inner; prevOut = outer; prevYIn = yIn; prevYOut = yOut;
            }
            // closing faces at both ends (the terrain beside the driveway is lower than the apron edge)
            foreach (float lx in new[] { -halfOpen, halfOpen })
            {
                var inner = gasSite + side * lx + gasToRoad * 10.9f;
                NearestRoadPoint(inner, out float dd, out _, k => k == "primary");
                var outer = inner + gasToRoad * Mathf.Max(0.5f, dd - 3.45f);
                float ya = slabTop, yb = SurfaceY(outer);
                var face = new Vector3(side.x, 0, side.y) * Mathf.Sign(lx);
                mb.QuadFacing(concrete, new Vector3(inner.x, ya - 1.5f, inner.y), new Vector3(inner.x, ya, inner.y), new Vector3(outer.x, yb, outer.y), new Vector3(outer.x, yb - 1.5f, outer.y), face,
                    Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
            }
            var mesh = mb.ToMesh("ForecourtApron", out var mats);
            UnityEditor.AssetDatabase.CreateAsset(mesh, ModelDir + "/ForecourtApron.asset");
            var go = new GameObject("Roads_ForecourtApron");      // counts as road surface for the validator and the scooter
            go.transform.SetParent(root, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterials = mats;
            go.AddComponent<MeshCollider>().sharedMesh = mesh;
        }

        private static void BuildGasStation()        {
            if (!GasStationSite(out var site, out var toRoad)) { Debug.LogWarning("[Night Shift] No site for the gas station."); return; }

            float hi = gasPadY, lo = float.MaxValue;
            for (int x = -1; x <= 1; x++)
            for (int z = -1; z <= 1; z++)
                lo = Mathf.Min(lo, GroundY(site + new Vector2(x * 15f, z * 15f)));
            var t = new GameObject("Rigiblick_Tankstelle").transform;
            t.SetParent(root, false);
            t.SetPositionAndRotation(new Vector3(site.x, hi + 0.12f, site.y), Quaternion.LookRotation(new Vector3(toRoad.x, 0, toRoad.y)));
            // local +Z points toward Luzernerstrasse

            // reflection probes (rendered once when the scene loads): box-projected shop interior, office, forecourt
            void Probe(string name, Vector3 local, Vector3 size, int res, float intensity)
            {
                var pgo = new GameObject(name);
                pgo.transform.SetParent(t, false);
                pgo.transform.localPosition = local;
                var p = pgo.AddComponent<ReflectionProbe>();
                p.mode = UnityEngine.Rendering.ReflectionProbeMode.Realtime;
                p.refreshMode = UnityEngine.Rendering.ReflectionProbeRefreshMode.OnAwake;
                p.timeSlicingMode = UnityEngine.Rendering.ReflectionProbeTimeSlicingMode.IndividualFaces;
                p.boxProjection = true;
                p.size = size;
                p.resolution = res;
                p.intensity = intensity;
                p.hdr = true;
                p.shadowDistance = 30f;
                p.clearFlags = UnityEngine.Rendering.ReflectionProbeClearFlags.SolidColor;
                p.backgroundColor = new Color(0.02f, 0.025f, 0.03f);
                p.blendDistance = 0.5f;
                p.importance = 2;
            }
            Probe("ReflectionProbe_Shop", new Vector3(0, 1.6f, -10.5f), new Vector3(16f, 3.2f, 7.1f), 256, 1f);
            Probe("ReflectionProbe_BackOfHouse", new Vector3(3.3f, 1.6f, -16f), new Vector3(9.4f, 3.2f, 4.0f), 128, 1f);
            Probe("ReflectionProbe_Forecourt", new Vector3(0, 2.5f, 3f), new Vector3(30f, 10f, 22f), 128, 0.9f);

            var asphalt = Mat("ForecourtAsphalt", new Color(0.13f, 0.13f, 0.14f), 0.55f, 0.55f, 0.7f);
            var concrete = Mat("ForecourtConcrete", new Color(0.42f, 0.42f, 0.4f), 0.5f, 0.2f, 0.6f);
            var brandGreen = Mat("RigiblickGreen", new Color(0.08f, 0.35f, 0.22f), 0.2f, 0.5f, 0f, new Color(0.03f, 0.25f, 0.13f));
            var white = Mat("CanopyWhite", new Color(0.85f, 0.85f, 0.83f), 0.25f, 0.4f, 0.3f);
            var canopyGlow = Mat("CanopyPanelGlow", new Color(0.95f, 0.97f, 1f), 0.05f, 0.3f, 0f, new Color(2.2f, 2.3f, 2.4f));
            var pumpRed = Mat("PumpBody", new Color(0.75f, 0.75f, 0.73f), 0.3f, 0.45f, 0.3f);
            var screen = Mat("PumpScreen", new Color(0.1f, 0.15f, 0.1f), 0.05f, 0.6f, 0f, new Color(0.3f, 0.8f, 0.4f));

            // forecourt slab (ends before the sidewalk line) with a skirt down to the terrain, then a sloped
            // driveway apron that meets Luzernerstrasse exactly at the road surface: no step, no gap, no overlap
            Child(t, PrimitiveType.Cube, new Vector3(0, -0.1f, -4f), new Vector3(30f, 0.2f, 30f), asphalt);
            float skirt = hi - lo + 2f;
            Child(t, PrimitiveType.Cube, new Vector3(0, -0.2f - skirt / 2, -4f), new Vector3(29.8f, skirt, 29.8f), concrete);
            BuildForecourtApron(t, asphalt, concrete);
            for (int i = 0; i < 5; i++) // parking bays painted in front of the shop
                Child(t, PrimitiveType.Cube, new Vector3(-12f + i * 2.6f, 0.005f, -5.5f), new Vector3(0.1f, 0.01f, 4.5f), Mat("LineWhite", new Color(0.8f, 0.8f, 0.78f), 0.4f, 0.3f), false);

            // canopy on four pillars
            foreach (var x in new[] { -6.5f, 6.5f })
            foreach (var z in new[] { -0.5f, 6.5f })
                Child(t, PrimitiveType.Cube, new Vector3(x, 2.6f, z), new Vector3(0.45f, 5.2f, 0.45f), white);
            Child(t, PrimitiveType.Cube, new Vector3(0, 5.5f, 3f), new Vector3(17f, 0.7f, 11f), white);
            Child(t, PrimitiveType.Cube, new Vector3(0, 5.5f, 8.52f), new Vector3(17f, 0.5f, 0.05f), brandGreen, false);
            Child(t, PrimitiveType.Cube, new Vector3(0, 5.5f, -2.52f), new Vector3(17f, 0.5f, 0.05f), brandGreen, false);
            for (int i = 0; i < 3; i++)
            for (int j = 0; j < 2; j++)
            {
                Child(t, PrimitiveType.Cube, new Vector3(-5f + i * 5f, 5.14f, 0.5f + j * 5f), new Vector3(1.6f, 0.03f, 1.6f), canopyGlow, false);
                var l = PointLight("CanopyLight", Vector3.zero, new Color(0.92f, 0.96f, 1f), 1.6f, 12f, t, i == 1 && j == 0 ? LightShadows.Soft : LightShadows.None);
                l.transform.localPosition = new Vector3(-5f + i * 5f, 4.9f, 0.5f + j * 5f);
                if (i == 2 && j == 1) l.gameObject.AddComponent<FlickerLight>();
            }
            // rain runs off the canopy edges (just outside the fascia) and drips to the forecourt
            ApartmentBuilder.RoofRunoff(t, new Vector3(-8.56f, 5.12f, -2.5f), new Vector3(-8.56f, 5.12f, 8.5f));
            ApartmentBuilder.RoofRunoff(t, new Vector3(8.56f, 5.12f, -2.5f), new Vector3(8.56f, 5.12f, 8.5f));
            ApartmentBuilder.RoofRunoff(t, new Vector3(-8.5f, 5.12f, 8.6f), new Vector3(8.5f, 5.12f, 8.6f), 3f);
            ApartmentBuilder.RoofRunoff(t, new Vector3(-8.5f, 5.12f, -2.6f), new Vector3(8.5f, 5.12f, -2.6f), 3f);
            AddText(t, "RIGIBLICK", t.TransformPoint(new Vector3(0, 5.5f, 8.56f)), t.rotation * Quaternion.Euler(0, 180, 0), 0.38f, Color.white);

            // pump islands
            for (int p = 0; p < 2; p++)
            {
                BuildPump(t, p, p == 0 ? -3.2f : 3.2f);   // modelled pump + island (VillageModels.cs)
            }

            // shop exterior extras (the walk-in interior is built in VillageShop.cs)
            BuildShop(t);
            Child(t, PrimitiveType.Cube, new Vector3(0, 3.95f, -6.66f), new Vector3(16.6f, 0.55f, 0.06f), brandGreen, false);   // fascia
            Child(t, PrimitiveType.Cube, new Vector3(-8.36f, 3.95f, -12.5f), new Vector3(0.06f, 0.55f, 11.6f), brandGreen, false);
            Child(t, PrimitiveType.Cube, new Vector3(8.36f, 3.95f, -12.5f), new Vector3(0.06f, 0.55f, 11.6f), brandGreen, false);
            AddText(t, "Tankstelle & Shop  -  24h", t.TransformPoint(new Vector3(0, 3.95f, -6.62f)), t.rotation * Quaternion.Euler(0, 180, 0), 0.32f, Color.white);
            Child(t, PrimitiveType.Cube, new Vector3(-6.5f, 0.6f, -6.3f), new Vector3(1.2f, 1.2f, 0.7f), Mat("IceChest", new Color(0.8f, 0.85f, 0.9f), 0.2f, 0.4f, 0f, new Color(0.2f, 0.25f, 0.3f)));
            AddText(t, "EIS  ·  ICE", t.TransformPoint(new Vector3(-6.5f, 0.9f, -5.94f)), t.rotation * Quaternion.Euler(0, 180, 0), 0.12f, new Color(0.2f, 0.4f, 0.7f));
            Child(t, PrimitiveType.Cube, new Vector3(-9.0f, 0.75f, -9f), new Vector3(0.8f, 1.5f, 1.4f), Mat("GasBottleCage", new Color(0.3f, 0.32f, 0.33f), 0.35f, 0.4f));
            for (int i = 0; i < 6; i++) // firewood bundles under the window
                Child(t, PrimitiveType.Cube, new Vector3(-4.2f + (i % 3) * 0.55f, 0.18f + (i / 3) * 0.3f, -6.45f), new Vector3(0.5f, 0.28f, 0.35f), Mat("Firewood", new Color(0.45f, 0.32f, 0.2f), 0.5f, 0.1f, 0.5f));
            AddText(t, "Brennholz 9.90", t.TransformPoint(new Vector3(-3.65f, 0.95f, -6.25f)), t.rotation * Quaternion.Euler(0, 180, 0), 0.08f, Color.white);
            Child(t, PrimitiveType.Cylinder, new Vector3(1.6f, 0.5f, -6.3f), new Vector3(0.3f, 0.5f, 0.3f), Mat("AshPillar", new Color(0.4f, 0.4f, 0.42f), 0.3f, 0.5f));
            Child(t, PrimitiveType.Cube, new Vector3(12f, 1f, -4f), new Vector3(1.2f, 2f, 0.8f), Mat("AirWaterStation", new Color(0.12f, 0.25f, 0.45f), 0.35f, 0.4f));
            AddText(t, "LUFT / WASSER", t.TransformPoint(new Vector3(12f, 1.6f, -3.58f)), t.rotation * Quaternion.Euler(0, 180, 0), 0.1f, Color.white);

            // trash container behind the shop (right side) with a hinged lid
            var cont = new GameObject("TrashContainer").transform; cont.SetParent(t, false); cont.localPosition = new Vector3(9.6f, 0, -11f);
            var contMat = Mat("BinContainerGreen", new Color(0.15f, 0.28f, 0.18f), 0.4f, 0.3f, 0.5f);
            Child(cont, PrimitiveType.Cube, new Vector3(0, 0.65f, 0), new Vector3(1.2f, 1.3f, 1.8f), contMat);
            var lid = new GameObject("LidHinge").transform; lid.SetParent(cont, false); lid.localPosition = new Vector3(-0.6f, 1.32f, 0);
            Child(lid, PrimitiveType.Cube, new Vector3(0.6f, 0.03f, 0), new Vector3(1.25f, 0.06f, 1.85f), Mat("BinLidBlack", new Color(0.08f, 0.08f, 0.08f), 0.3f, 0.3f), false);
            foreach (var z in new[] { -0.7f, 0.7f }) foreach (var x in new[] { -0.45f, 0.45f })
                Child(cont, PrimitiveType.Cylinder, new Vector3(x, 0.06f, z), new Vector3(0.12f, 0.03f, 0.12f), PropKit.Black, false).transform.localEulerAngles = new Vector3(0, 0, 90);
            var tcon = cont.gameObject.AddComponent<NightShift.Shift.TrashContainer>();
            Set(tcon, "displayName", "container"); Set(tcon, "lid", lid); Set(tcon, "interactDistance", 2.5f);

            // full bins on the pump islands; each yields a trash bag
            var bagMat = Mat("TrashBagBlack", new Color(0.05f, 0.05f, 0.06f), 0.1f, 0.6f);
            var bag = new GameObject("TrashBagTemplate");
            bag.transform.SetParent(t, false);
            var bagMesh = Child(bag.transform, PrimitiveType.Sphere, new Vector3(0, 0, 0), new Vector3(0.38f, 0.5f, 0.36f), bagMat);
            Child(bag.transform, PrimitiveType.Cylinder, new Vector3(0, 0.27f, 0), new Vector3(0.08f, 0.05f, 0.08f), bagMat, false);
            bag.AddComponent<Rigidbody>().mass = 3f;
            var bagCarry = bag.AddComponent<Interaction.Carryable>();
            Set(bagCarry, "displayName", "trash bag"); Set(bagCarry, "itemTag", "trash"); Set(bagCarry, "holdOffset", new Vector3(0.3f, -0.45f, 0.6f));
            bag.SetActive(false);
            foreach (var x in new[] { -3.2f, 3.2f })
            {
                var bin = new GameObject("PumpBin").transform; bin.SetParent(t, false); bin.localPosition = new Vector3(x, 0.2f, 4.6f);
                Child(bin, PrimitiveType.Cylinder, new Vector3(0, 0.42f, 0), new Vector3(0.45f, 0.42f, 0.45f), Mat("PumpBinGrey", new Color(0.3f, 0.32f, 0.33f), 0.35f, 0.4f));
                var full = new GameObject("Rubbish").transform; full.SetParent(bin, false);
                Child(full, PrimitiveType.Sphere, new Vector3(0, 0.86f, 0), new Vector3(0.4f, 0.16f, 0.4f), bagMat, false);
                Child(full, PrimitiveType.Cube, new Vector3(0.08f, 0.93f, 0.05f), new Vector3(0.14f, 0.1f, 0.06f), PropKit.Cardboard, false).transform.localEulerAngles = new Vector3(20, 30, 10);
                Child(full, PrimitiveType.Cylinder, new Vector3(-0.08f, 0.94f, -0.03f), new Vector3(0.06f, 0.06f, 0.06f), Mat("CanRed", new Color(0.7f, 0.1f, 0.1f), 0.2f, 0.6f), false).transform.localEulerAngles = new Vector3(70, 0, 0);
                var tb = bin.gameObject.AddComponent<NightShift.Shift.TrashBin>();
                Set(tb, "displayName", "bin"); Set(tb, "bagTemplate", bag); Set(tb, "fullContents", full.gameObject);
            }            ApartmentBuilder.AddAmbient(t.gameObject, AmbientKind.Hum, 0.18f, 1f, 22f);

            // price pylon by the road
            var pylonPos = new Vector3(16.4f, 0, 9.6f);      // beside the driveway, behind the sidewalk line
            Child(t, PrimitiveType.Cube, pylonPos + new Vector3(0, 3.3f, 0), new Vector3(1.6f, 7.4f, 0.4f), brandGreen);
            Child(t, PrimitiveType.Cube, pylonPos + new Vector3(0, 3.0f, 0.21f), new Vector3(1.4f, 2.6f, 0.02f), Mat("PriceBoard", new Color(0.05f, 0.05f, 0.05f), 0.1f, 0.5f), false);
            var rot = t.rotation * Quaternion.Euler(0, 180, 0);   // TextMesh reads correctly when its forward points away from the viewer
            AddText(t, "RIGIBLICK", t.TransformPoint(pylonPos + new Vector3(0, 6.2f, 0.23f)), rot, 0.3f, Color.white);
            var amber = new Color(1f, 0.7f, 0.2f);
            AddText(t, "Bleifrei 95   1.87", t.TransformPoint(pylonPos + new Vector3(0, 3.9f, 0.23f)), rot, 0.17f, amber);
            AddText(t, "Bleifrei 98   1.98", t.TransformPoint(pylonPos + new Vector3(0, 3.0f, 0.23f)), rot, 0.17f, amber);
            AddText(t, "Diesel        1.9-", t.TransformPoint(pylonPos + new Vector3(0, 2.1f, 0.23f)), rot, 0.17f, amber); // a dead digit
            var pl = PointLight("PylonGlow", Vector3.zero, new Color(0.4f, 1f, 0.6f), 0.8f, 6f, t, LightShadows.None);
            pl.transform.localPosition = pylonPos + new Vector3(0, 4f, 1.2f);

            Debug.Log($"[Night Shift] Gas station placed at {site} (local drop {hi - lo:F1} m).");
        }
    }
}
