using System.Collections.Generic;
using NightShift.Apartment;
using NightShift.Audio;
using NightShift.Weather;
using UnityEditor;
using UnityEngine;
using static NightShift.EditorTools.BuildKit;

namespace NightShift.EditorTools.Village
{
    public static partial class VillageBuilder
    {
        // ------------------------------------------------------------------ street lamps (real OSM positions)

        private static void BuildStreetLamps()
        {
            var parent = new GameObject("StreetLamps").transform; parent.SetParent(root, false);
            var pole = PBRKit.Get("PBR_LampPoleGrey", "PaintedMetal", new Color(0.42f, 0.44f, 0.45f), 2f, 0.8f, 0.5f);
            var housing = PBRKit.Get("PBR_LampHousing", "PaintedMetal", new Color(0.22f, 0.23f, 0.24f), 4f, 0.8f, 0.6f);
            var ledHead = Mat("LampHeadLED", new Color(0.9f, 0.88f, 0.8f), 0.05f, 0.5f, 0f, new Color(5f, 4.6f, 4.0f));
            var sodiumHead = Mat("LampHeadSodium", new Color(1f, 0.7f, 0.35f), 0.05f, 0.5f, 0f, new Color(5.5f, 3.0f, 1.0f));
            void PoleAndArm(MeshBuilder mb)
            {
                mb.Lathe(housing, Vector3.zero, Quaternion.identity, new[] { new Vector2(0.17f, -0.3f), new Vector2(0.17f, 0.04f), new Vector2(0.11f, 0.06f), new Vector2(0.1f, 0.42f), new Vector2(0.085f, 0.46f) }, 16);
                mb.Lathe(pole, Vector3.zero, Quaternion.identity, new[] { new Vector2(0.085f, 0.4f), new Vector2(0.05f, 5.9f), new Vector2(0.045f, 6.0f) }, 14, false, true, 1f);
                mb.Box(housing, new Vector3(0, 0.75f, 0.075f), new Vector3(0.08f, 0.3f, 0.02f), 0f, 0.2f);       // service hatch
                mb.Tube(pole, MeshBuilder.Curve(new[] { new Vector3(0, 5.75f, 0), new Vector3(0, 6.08f, 0.12f), new Vector3(0, 6.22f, 0.55f), new Vector3(0, 6.22f, 1.25f) }, 6), 0.038f, 10);
            }
            Mesh ledMesh = ModelKit.Get("StreetLampLED_v2", mb =>
            {
                PoleAndArm(mb);
                mb.RoundedBox(housing, new Vector3(0, 6.22f, 1.48f), new Vector3(0.34f, 0.075f, 0.66f), 0.03f, Quaternion.Euler(-4f, 0, 0), 2);
                mb.RoundedBox(ledHead, new Vector3(0, 6.18f, 1.5f), new Vector3(0.26f, 0.012f, 0.48f), 0.005f, Quaternion.Euler(-4f, 0, 0), 1);
            }).mesh;
            Mesh sodiumMesh = ModelKit.Get("StreetLampLantern_v2", mb =>
            {
                PoleAndArm(mb);
                // classic hood + glowing bowl
                mb.Lathe(housing, new Vector3(0, 5.98f, 1.3f), Quaternion.identity, new[] { new Vector2(0.0f, 0.0f), new Vector2(0.26f, 0.0f), new Vector2(0.24f, 0.06f), new Vector2(0.12f, 0.2f), new Vector2(0.04f, 0.26f), new Vector2(0.0f, 0.27f) }, 18, false, false);
                mb.Lathe(sodiumHead, new Vector3(0, 5.98f, 1.3f), Quaternion.identity, new[] { new Vector2(0.0f, -0.16f), new Vector2(0.12f, -0.14f), new Vector2(0.2f, -0.06f), new Vector2(0.23f, 0.0f) }, 18, false, false);
            }).mesh;
            Material[] ledMats = ModelKit.Get("StreetLampLED_v2", null).mats, sodiumMats = ModelKit.Get("StreetLampLantern_v2", null).mats;
            int n = 0, shadowed = 0, osmMoved = 0, osmDropped = 0, genDropped = 0;
            var lampNodes = new List<Vector2>();
            var mainLamp = new HashSet<Vector2>();
            var osmLampSet = new HashSet<Vector2>();
            // Candidates: the mapped (real) lamps first, then generated ones filling the gaps on every street.
            // Every candidate goes through the placement rules: off the carriageway and the sidewalk (posts may use
            // its back edge), off footpaths, out of buildings, the forecourt and the home entrance.
            var candidates = new List<(Vector2 p, bool osm, bool main, Vector2? side)>();
            foreach (var node in map.TaggedNodes) if (node.Tag("highway") == "street_lamp") candidates.Add((OsmMap.Project(node.lat, node.lon), true, false, null));
            foreach (var w in map.Ways)
            {
                string hw = w.Tag("highway");
                if (w.Tag("area") == "yes" || w.Tag("tunnel") != null) continue;
                float spacing;
                switch (hw)
                {
                    case "primary": case "secondary": case "tertiary": spacing = 36f; break;
                    case "residential": case "unclassified": case "living_street": spacing = 30f; break;
                    case "service": spacing = 45f; break;
                    case "footway": case "path": case "pedestrian": spacing = 32f; break;
                    default: continue;
                }
                var line = Resample(WayLine(w), spacing);
                // Swiss practice: posts stand ~0.5 m behind the kerb; on the main road at the back of the sidewalk
                float off = RoadWidth(hw) / 2f + (hw == "primary" ? SidewalkWidth - 0.2f : 0.6f);
                for (int i = 0; i < line.Count; i++)
                {
                    var nrm = Normal(line, i) * ((i & 1) == 0 ? 1 : -1);
                    candidates.Add((line[i] + nrm * off, false, hw == "primary" || hw == "secondary", nrm));
                }
            }
            var lampPlaced = new List<Vector2>();
            int osmCount = 0;
            foreach (var cnd in candidates)
            {
                var p = cnd.p;
                if (!map.DemRect.Contains(p)) continue;
                if (!FindSpot(p, 0.15f, Spot.Pole, out var q, cnd.side)) { if (cnd.osm) osmDropped++; else genDropped++; continue; }
                if (Vector2.Distance(p, q) > (cnd.osm ? 8f : 4f)) { if (cnd.osm) osmDropped++; else genDropped++; continue; }
                if (cnd.osm && Vector2.Distance(p, q) > 0.05f) osmMoved++;
                bool tooClose = false;
                foreach (var o in lampPlaced) if ((o - q).sqrMagnitude < (cnd.osm ? 8f * 8f : 16f * 16f)) { tooClose = true; break; }
                if (tooClose) { if (!cnd.osm) genDropped++; continue; }
                lampPlaced.Add(q);
                if (cnd.osm) osmCount++;
                if (cnd.main) mainLamp.Add(q);
                lampNodes.Add(q);
                if (cnd.osm) osmLampSet.Add(q);
            }
            int osmLamps = osmCount;

            foreach (var p in lampNodes)
            {
                // the arm reaches over the nearest carriageway (or the footpath the lamp lights)
                var edge = NearestDriveEdgePoint(p);
                float dRoad = Vector2.Distance(edge, p);
                Vector2 toRoad;
                if (dRoad < 9f && dRoad > 0.05f) toRoad = (edge - p).normalized;
                else { FootClear(p, out _, out var fq); toRoad = (fq - p).sqrMagnitude > 0.01f ? (fq - p).normalized : Vector2.right; }
                Reserve(p, 0.3f);
                bool sodium = rnd.NextDouble() < 0.3;
                var basePos = new Vector3(p.x, SurfaceY(p) - 0.02f, p.y);
                var t = new GameObject(osmLampSet.Contains(p) ? "StreetLamp_OSM" : "StreetLamp").transform; t.SetParent(parent, false);
                t.position = basePos;
                t.rotation = Quaternion.LookRotation(new Vector3(toRoad.x, 0, toRoad.y));
                var model = new GameObject("LampModel");
                model.transform.SetParent(t, false);
                model.AddComponent<MeshFilter>().sharedMesh = sodium ? sodiumMesh : ledMesh;
                model.AddComponent<MeshRenderer>().sharedMaterials = sodium ? sodiumMats : ledMats;
                var cap = model.AddComponent<CapsuleCollider>(); cap.radius = 0.12f; cap.height = 6.2f; cap.center = new Vector3(0, 3.0f, 0);
                GameObjectUtility.SetStaticEditorFlags(model, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);
                // downward spot (pool of light on the road) + faint wide fill so walls and the pole itself read
                var lightGo = new GameObject("Light");
                lightGo.transform.SetParent(t, false);
                lightGo.transform.localPosition = sodium ? new Vector3(0, 5.84f, 1.3f) : new Vector3(0, 6.15f, 1.5f);
                lightGo.transform.localRotation = Quaternion.Euler(80f, 0, 0);
                var l = lightGo.AddComponent<Light>();
                l.type = LightType.Spot;
                l.spotAngle = 128f; l.innerSpotAngle = 70f;
                l.range = 17f;
                l.intensity = sodium ? 3.2f : 3.6f;
                l.color = sodium ? new Color(1f, 0.64f, 0.3f) : new Color(1f, 0.92f, 0.8f);
                bool cast = mainLamp.Contains(p) || osmLampSet.Contains(p);   // Luzernerstrasse + the mapped (real) lamps
                l.shadows = cast ? LightShadows.Soft : LightShadows.None;
                l.shadowStrength = 0.85f; l.shadowBias = 0.02f; l.shadowNormalBias = 0.3f;
                if (cast) shadowed++;
                l.renderMode = LightRenderMode.ForcePixel;
                var fill = PointLight("Fill", Vector3.zero, l.color, 0.35f, 9f, lightGo.transform, LightShadows.None);
                fill.transform.localPosition = Vector3.zero;
                if (rnd.NextDouble() < 0.12) l.gameObject.AddComponent<FlickerLight>();
                n++;
            }
            Debug.Log($"[Night Shift] {n} street lamps ({osmLamps} mapped, {osmMoved} of them moved off the road, {osmDropped} mapped dropped, {genDropped} generated rejected; {shadowed} shadow-casting).");
        }

        // ------------------------------------------------------------------ point features

        private static void BuildPointFeatures()
        {
            var parent = new GameObject("StreetFurniture").transform; parent.SetParent(root, false);
            var bench = Mat("BenchWood", new Color(0.42f, 0.3f, 0.2f), 0.35f, 0.3f, 0.4f);
            var green = Mat("BinGreen", new Color(0.18f, 0.3f, 0.2f), 0.3f, 0.35f);
            var stoneMat = Mat("FountainStone", new Color(0.45f, 0.46f, 0.44f), 0.45f, 0.3f, 0.6f);
            var waterMat = Mat("FountainWater", new Color(0.05f, 0.07f, 0.08f), 0.1f, 0.95f);

            foreach (var node in map.TaggedNodes)
            {
                var xz = OsmMap.Project(node.lat, node.lon);
                if (!map.DemRect.Contains(xz)) continue;
                string a = node.Tag("amenity") ?? node.Tag("shop");
                if (a == null) continue;
                float fr = a == "recycling" ? 2.6f : a == "bench" || a == "drinking_water" ? 0.9f : a == "vending_machine" || a == "atm" || a == "public_bookcase" ? 0.6f : a == "waste_basket" ? 0.3f : -1f;
                if (fr > 0f)
                {   // mapped street furniture: never on the road, the sidewalk, a path or in a doorway
                    if (!FindSpot(xz, fr, Spot.Furniture, out var fq) || Vector2.Distance(fq, xz) > 6f || Crowded(fq, fr)) continue;
                    xz = fq; Reserve(xz, fr);
                }
                var g = new Vector3(xz.x, SurfaceY(xz), xz.y);
                NearestRoadPoint(xz, out float d, out Vector2 dir);
                var yaw = Quaternion.LookRotation(new Vector3(dir.x, 0, dir.y));
                switch (a)
                {
                    case "bench":
                    {
                        var t = new GameObject("Bench").transform; t.SetParent(parent, false); t.SetPositionAndRotation(g, yaw);
                        Child(t, PrimitiveType.Cube, new Vector3(0, 0.45f, 0), new Vector3(0.45f, 0.05f, 1.6f), bench);
                        Child(t, PrimitiveType.Cube, new Vector3(-0.2f, 0.75f, 0), new Vector3(0.05f, 0.35f, 1.6f), bench);
                        Child(t, PrimitiveType.Cube, new Vector3(0, 0.22f, 0.7f), new Vector3(0.4f, 0.45f, 0.06f), PropKit.Metal);
                        Child(t, PrimitiveType.Cube, new Vector3(0, 0.22f, -0.7f), new Vector3(0.4f, 0.45f, 0.06f), PropKit.Metal);
                        break;
                    }
                    case "waste_basket":
                        Prim(PrimitiveType.Cylinder, "WasteBasket", g + Vector3.up * 0.45f, new Vector3(0.4f, 0.45f, 0.4f), green, parent);
                        break;
                    case "vending_machine":
                    {
                        var t = new GameObject("VendingMachine").transform; t.SetParent(parent, false); t.SetPositionAndRotation(g, yaw);
                        Child(t, PrimitiveType.Cube, new Vector3(0, 0.95f, 0), new Vector3(0.8f, 1.9f, 0.75f), Mat("VendingRed", new Color(0.45f, 0.1f, 0.1f), 0.3f, 0.4f));
                        Child(t, PrimitiveType.Cube, new Vector3(0.38f, 1.1f, 0), new Vector3(0.02f, 1.2f, 0.6f), Mat("VendingFront", new Color(0.8f, 0.85f, 0.9f), 0.05f, 0.6f, 0f, new Color(0.9f, 1.0f, 1.1f)), false);
                        var vl = PointLight("VendingGlow", Vector3.zero, new Color(0.8f, 0.9f, 1f), 0.9f, 4.5f, t, LightShadows.None);
                        vl.transform.localPosition = new Vector3(0.9f, 1.2f, 0);
                        ApartmentBuilder.AddAmbient(t.gameObject, AmbientKind.FridgeHum, 0.07f, 1f, 6f);
                        break;
                    }
                    case "drinking_water":
                    {
                        // Village fountain (Dorfbrunnen): stone trough with a spout and running water
                        var t = new GameObject("Dorfbrunnen").transform; t.SetParent(parent, false); t.SetPositionAndRotation(g, yaw);
                        Child(t, PrimitiveType.Cube, new Vector3(0, 0.4f, 0), new Vector3(1.0f, 0.8f, 2.2f), stoneMat);
                        Child(t, PrimitiveType.Cube, new Vector3(0, 0.78f, 0), new Vector3(0.8f, 0.04f, 2.0f), waterMat, false);
                        Child(t, PrimitiveType.Cylinder, new Vector3(0, 0.95f, 1.2f), new Vector3(0.25f, 0.95f, 0.25f), stoneMat);
                        Child(t, PrimitiveType.Cylinder, new Vector3(0, 1.3f, 0.95f), new Vector3(0.04f, 0.25f, 0.04f), PropKit.Metal, false).transform.localEulerAngles = new Vector3(90, 0, 0);
                        ApartmentBuilder.AddAmbient(t.gameObject, AmbientKind.Rain, 0.25f, 1f, 9f);
                        break;
                    }
                    case "atm":
                        Box("ATM", g + Vector3.up * 1.0f, new Vector3(0.6f, 2.0f, 0.4f), Mat("ATMGrey", new Color(0.3f, 0.32f, 0.33f), 0.3f, 0.5f, 0f, new Color(0.15f, 0.25f, 0.35f)), parent).transform.rotation = yaw;
                        break;
                    case "recycling":
                    {
                        var t = new GameObject("RecyclingStation").transform; t.SetParent(parent, false); t.SetPositionAndRotation(g, yaw);
                        var cols = new[] { new Color(0.15f, 0.35f, 0.18f), new Color(0.6f, 0.6f, 0.58f), new Color(0.45f, 0.3f, 0.12f), new Color(0.3f, 0.32f, 0.35f) };
                        for (int i = 0; i < 4; i++) Child(t, PrimitiveType.Cube, new Vector3(0, 0.75f, -2.4f + i * 1.6f), new Vector3(1.4f, 1.5f, 1.4f), Mat("RecyclingContainer" + i, cols[i], 0.35f, 0.3f));
                        break;
                    }
                    case "public_bookcase":
                        Box("Bookcase", g + Vector3.up * 0.9f, new Vector3(0.5f, 1.8f, 1.0f), PropKit.DarkWood, parent).transform.rotation = yaw;
                        break;
                    case "ferry_terminal":
                        BuildPier(xz, parent);
                        break;
                    case "convenience":
                        ShopSign(xz, "Dorfladen", new Color(0.85f, 0.85f, 0.8f), new Color(0.2f, 0.35f, 0.2f), parent);
                        break;
                    case "post_office":
                        ShopSign(xz + Vector2.right * 2.5f, "Post", new Color(0.1f, 0.1f, 0.1f), new Color(0.95f, 0.8f, 0.1f), parent);
                        break;
                    case "restaurant":
                    case "pub":
                        if (node.Tag("name") != null) ShopSign(xz, "Restaurant", new Color(0.9f, 0.85f, 0.7f), new Color(0.35f, 0.12f, 0.1f), parent);
                        break;
                }
            }
        }

        private static GameObject Child(Transform t, PrimitiveType type, Vector3 local, Vector3 scale, Material m, bool collider = true)
        {
            var go = GameObject.CreatePrimitive(type);
            go.transform.SetParent(t, false);
            go.transform.localPosition = local; go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = m;
            if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        private static void ShopSign(Vector2 xz, string text, Color textColor, Color board, Transform parent)
        {
            var roadPt = NearestRoadPoint(xz, out float d, out _);
            Vector2 toRoad = d > 0.1f ? (roadPt - xz).normalized : Vector2.up;
            var pos = Ground(xz + toRoad * Mathf.Min(3f, d * 0.5f), 3.2f);
            var rot = Quaternion.LookRotation(new Vector3(-toRoad.x, 0, -toRoad.y));
            var b = Box("Sign_" + text, pos, new Vector3(2.4f, 0.6f, 0.08f), Mat("SignBoard" + text, board, 0.2f, 0.4f, 0f, board * 0.35f), parent, false, false);
            b.transform.rotation = rot;
            AddText(parent, text, pos + new Vector3(toRoad.x, 0, toRoad.y) * 0.05f, rot, 0.38f, textColor);
        }

        private static void BuildPier(Vector2 xz, Transform parent)
        {
            var dirToLake = Downhill(xz);
            var deck = Mat("PierDeckWood", new Color(0.32f, 0.26f, 0.2f), 0.4f, 0.35f, 0.5f);
            var start = new Vector3(xz.x, LakeY + 1.0f, xz.y);
            var rot = Quaternion.LookRotation(new Vector3(dirToLake.x, 0, dirToLake.y));
            var t = new GameObject("Schiffstation_Merlischachen").transform; t.SetParent(parent, false); t.SetPositionAndRotation(start, rot);
            Child(t, PrimitiveType.Cube, new Vector3(0, 0, 12f), new Vector3(3.0f, 0.2f, 26f), deck);
            for (int i = 0; i < 7; i++)
                foreach (var x in new[] { -1.4f, 1.4f })
                    Child(t, PrimitiveType.Cylinder, new Vector3(x, -1.5f, 1 + i * 4f), new Vector3(0.25f, 1.6f, 0.25f), deck, false);
            for (int i = 0; i < 13; i++)
                foreach (var x in new[] { -1.45f, 1.45f })
                    Child(t, PrimitiveType.Cube, new Vector3(x, 0.55f, i * 2f), new Vector3(0.06f, 0.9f, 0.06f), PropKit.Metal, false);
            Child(t, PrimitiveType.Cube, new Vector3(-1.45f, 1.0f, 12f), new Vector3(0.05f, 0.05f, 26f), PropKit.Metal, false);
            Child(t, PrimitiveType.Cube, new Vector3(1.45f, 1.0f, 12f), new Vector3(0.05f, 0.05f, 26f), PropKit.Metal, false);
            Child(t, PrimitiveType.Cube, new Vector3(0, 1.0f, 25f), new Vector3(3.0f, 2.0f, 0.1f), PropKit.Metal);   // closed gate at the end
            var lamp = PointLight("PierLight", Vector3.zero, new Color(1f, 0.85f, 0.65f), 1.2f, 10f, t, LightShadows.None);
            lamp.transform.localPosition = new Vector3(1.3f, 3f, 22f);
            Child(t, PrimitiveType.Cylinder, new Vector3(1.4f, 1.5f, 22f), new Vector3(0.1f, 1.5f, 0.1f), PropKit.Metal, false);
            var sign = Box("PierSign", Vector3.zero, new Vector3(1.6f, 0.4f, 0.05f), Mat("SignBoardWhite", new Color(0.85f, 0.85f, 0.82f), 0.2f, 0.3f), t, false, false);
            sign.transform.localPosition = new Vector3(0, 2.2f, 1f); sign.transform.localRotation = Quaternion.identity;
            Child(t, PrimitiveType.Cylinder, new Vector3(0.75f, 1.1f, 1f), new Vector3(0.06f, 1.1f, 0.06f), PropKit.Metal, false);
            Child(t, PrimitiveType.Cylinder, new Vector3(-0.75f, 1.1f, 1f), new Vector3(0.06f, 1.1f, 0.06f), PropKit.Metal, false);
            AddText(t, "Merlischachen (See)", t.TransformPoint(new Vector3(0, 2.2f, 0.96f)), rot, 0.2f, new Color(0.1f, 0.1f, 0.1f));
            ApartmentBuilder.AddAmbient(t.gameObject, AmbientKind.Rain, 0.2f, 1f, 30f); // waves lapping the posts
        }

        // ------------------------------------------------------------------ road signs

        private static void BuildSigns()
        {
            var parent = new GameObject("RoadSigns").transform; parent.SetParent(root, false);
            var primary = new List<Vector2>();
            foreach (var w in map.Ways) if (w.Tag("highway") == "primary") primary.AddRange(Resample(map.WayXZ(w), 5f));
            if (primary.Count == 0) return;
            var centre = VillageCentre;

            Vector2 Along(float dx)
            {
                Vector2 best = primary[0]; float bd = float.MaxValue;
                foreach (var p in primary) { float d = Mathf.Abs(p.x - (centre.x + dx)) + Mathf.Abs(p.y - centre.y) * 0.2f; if (d < bd) { bd = d; best = p; } }
                return best;
            }
            var blue = Mat("SignBlue", new Color(0.08f, 0.2f, 0.5f), 0.15f, 0.45f, 0f, new Color(0.02f, 0.05f, 0.12f));
            var white = Mat("SignWhite", new Color(0.88f, 0.88f, 0.85f), 0.15f, 0.45f, 0f, new Color(0.12f, 0.12f, 0.12f));
            var red = Mat("SignRed", new Color(0.65f, 0.08f, 0.08f), 0.15f, 0.45f, 0f, new Color(0.1f, 0.01f, 0.01f));

            void SignPost(Vector2 at, Vector2 faceDir, string text, Material board, Vector2 size, float h, Color textColor, float textSize)
            {
                var roadPt = NearestRoadPoint(at, out _, out Vector2 rd, k => k == "primary");
                var n = new Vector2(-rd.y, rd.x);
                if (Vector2.Dot(n, at - roadPt) < 0) n = -n;
                var pos = roadPt + n * 5.6f;
                if (!FindSpot(pos, 0.2f, Spot.Pole, out pos, n)) return;
                Reserve(pos, 0.3f);
                var g = new Vector3(pos.x, SurfaceY(pos), pos.y);
                var rot = Quaternion.LookRotation(new Vector3(-faceDir.x, 0, -faceDir.y));
                Prim(PrimitiveType.Cylinder, "SignPole", g + Vector3.up * h / 2, new Vector3(0.07f, h / 2, 0.07f), PropKit.Metal, parent);
                var b = Box("Sign_" + text, g + Vector3.up * h, new Vector3(size.x, size.y, 0.04f), board, parent, false, false);
                b.transform.rotation = rot;
                AddText(parent, text, g + Vector3.up * h + new Vector3(faceDir.x, 0, faceDir.y) * 0.03f, rot, textSize, textColor);
            }

            // Ortstafeln (place-name signs) at both ends of the village, facing arriving traffic
            var west = Along(-640f); var east = Along(640f);
            SignPost(west, (west - Along(-700f)).normalized, "Merlischachen", blue, new Vector2(2.2f, 0.6f), 2.2f, Color.white, 0.3f);
            SignPost(east, (east - Along(700f)).normalized, "Merlischachen", blue, new Vector2(2.2f, 0.6f), 2.2f, Color.white, 0.3f);
            SignPost(west + (west - centre).normalized * -8f, (west - Along(-700f)).normalized, "50", white, new Vector2(0.6f, 0.6f), 2.0f, Color.black, 0.3f);
            SignPost(east + (east - centre).normalized * -8f, (east - Along(700f)).normalized, "50", white, new Vector2(0.6f, 0.6f), 2.0f, Color.black, 0.3f);
            // Direction signs at the village centre
            var c = Along(0f);
            SignPost(c + Vector2.right * 12f, Vector2.left, "Küssnacht a.R.  3  ->", blue, new Vector2(2.6f, 0.4f), 2.5f, Color.white, 0.2f);
            SignPost(c - Vector2.right * 12f, Vector2.right, "<-  Luzern  10", blue, new Vector2(2.6f, 0.4f), 2.5f, Color.white, 0.2f);

            // Station name board on the platform
            foreach (var w in map.Ways)
            {
                if (w.Tag("railway") != "platform") continue;
                var pts = map.WayXZ(w);
                if (pts.Count < 2) continue;
                // halfway along the platform (a two-point way's "middle vertex" is its end, where there is no platform left)
                var pl = Resample(pts, 1f);
                if (pl.Count < 3) continue;
                var mid = pl[pl.Count / 2];
                var dir = (pl[pl.Count / 2 + 1] - pl[pl.Count / 2 - 1]).normalized;
                var g = Ground(mid, 0.55f);
                // the platform ramps down where a footpath crosses it (see BuildRailway): stand on what is really there
                if (NearNet(mid)) { float f = SStep(0.3f, 4.3f, Fields(mid).Any); if (f < 1f) g.y = Mathf.Lerp(SurfaceTop(mid) + 0.0095f, GroundY(mid) + 0.55f, f); }
                var rot = Quaternion.LookRotation(new Vector3(-dir.y, 0, dir.x));
                Prim(PrimitiveType.Cylinder, "StationSignPole", g + Vector3.up * 1.2f, new Vector3(0.08f, 1.2f, 0.08f), PropKit.Metal, parent);
                var b = Box("StationSign", g + Vector3.up * 2.5f, new Vector3(2.4f, 0.45f, 0.05f), blue, parent, false, false);
                b.transform.rotation = rot;
                AddText(parent, "Merlischachen", g + Vector3.up * 2.5f + rot * Vector3.forward * -0.03f, rot, 0.25f, Color.white);
                var b2 = Box("StationShelter", g + Vector3.up * 1.4f - rot * Vector3.forward * 1.0f, new Vector3(4f, 2.8f, 0.1f), MakeTransparent(Mat("ShelterGlass", new Color(0.4f, 0.45f, 0.45f), 0.1f, 0.9f), 0.3f), parent, false);
                b2.transform.rotation = rot;
                break;
            }
        }

        // ------------------------------------------------------------------ trees

        private static void BuildTrees()
        {
            var spruce = SprucePrefab();
            var fruit = FruitTreePrefab();
            var tall = TallTreePrefab();
            var data = terrain.terrainData;
            data.treePrototypes = new[] { new TreePrototype { prefab = spruce }, new TreePrototype { prefab = fruit }, new TreePrototype { prefab = tall } };
            var trees = new List<TreeInstance>();
            var r = map.DemRect;
            var buildingCentres = new List<Vector2>();
            foreach (var w in map.Ways) if (w.Tag("building") != null && w.IsClosed) buildingCentres.Add(Centroid(map.WayXZ(w)));

            bool hasGas = GasStationSite(out var gas, out _);
            void Plant(Vector2 p, int proto, float scale)
            {
                if (!r.Contains(p)) return;
                if (GroundY(p) < LakeY + 0.6f) return;
                if (!SpotValid(p, 0.6f, Spot.Tree, out _)) return;
                foreach (var b in buildingCentres) if ((b - p).sqrMagnitude < 36f) return;
                if (hasGas && (gas - p).sqrMagnitude < 26f * 26f) return;
                trees.Add(new TreeInstance
                {
                    position = new Vector3((p.x - r.xMin) / r.width, 0, (p.y - r.yMin) / r.height),
                    prototypeIndex = proto, widthScale = scale, heightScale = scale * (0.9f + (float)rnd.NextDouble() * 0.25f),
                    rotation = (float)rnd.NextDouble() * Mathf.PI * 2, color = Color.white, lightmapColor = Color.white
                });
            }

            foreach (var w in map.Ways)
            {
                string lu = w.Tag("landuse") ?? w.Tag("natural");
                if (lu == null || !w.IsClosed) continue;
                float spacing; int proto;
                switch (lu)
                {
                    case "forest": case "wood": spacing = 6f; proto = 0; break;
                    case "orchard": spacing = 10f; proto = 1; break;
                    case "meadow": case "grass": case "farmland": spacing = 34f; proto = 1; break;
                    case "residential": spacing = 28f; proto = 1; break;
                    default: continue;
                }
                var poly = map.WayXZ(w);
                Vector2 min = poly[0], max = poly[0];
                foreach (var p in poly) { min = Vector2.Min(min, p); max = Vector2.Max(max, p); }
                for (float x = min.x; x < max.x; x += spacing)
                for (float z = min.y; z < max.y; z += spacing)
                {
                    var p = new Vector2(x + (float)(rnd.NextDouble() - 0.5) * spacing * 0.8f, z + (float)(rnd.NextDouble() - 0.5) * spacing * 0.8f);
                    if (!PointInPolygon(p, poly)) continue;
                    int pr = proto == 0 && rnd.NextDouble() < 0.25 ? 2 : lu == "residential" && rnd.NextDouble() < 0.45 ? 2 : proto;
                    Plant(p, pr, 0.8f + (float)rnd.NextDouble() * 0.5f);
                    if (trees.Count > 9000) break;
                }
            }
            foreach (var node in map.TaggedNodes)
                if (node.Tag("natural") == "tree") Plant(OsmMap.Project(node.lat, node.lon), 2, 1.05f);

            data.SetTreeInstances(trees.ToArray(), true);
            Debug.Log($"[Night Shift] {trees.Count} trees planted.");
        }

        public static bool PointInPolygon(Vector2 p, List<Vector2> poly)
        {
            bool inside = false;
            for (int i = 0, j = poly.Count - 1; i < poly.Count; j = i++)
                if ((poly[i].y > p.y) != (poly[j].y > p.y) && p.x < (poly[j].x - poly[i].x) * (p.y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x)
                    inside = !inside;
            return inside;
        }

        private static void Cylinder(MeshBuilder mb, Material m, Vector3 b, float r, float h, int seg)
        {
            for (int i = 0; i < seg; i++)
            {
                float a0 = i * Mathf.PI * 2 / seg, a1 = (i + 1) * Mathf.PI * 2 / seg;
                Vector3 p0 = new Vector3(Mathf.Cos(a0) * r, 0, Mathf.Sin(a0) * r), p1 = new Vector3(Mathf.Cos(a1) * r, 0, Mathf.Sin(a1) * r);
                mb.Quad(m, b + p0, b + p0 + Vector3.up * h, b + p1 + Vector3.up * h, b + p1, Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
            }
        }

        private static void Cone(MeshBuilder mb, Material m, Vector3 b, float r, float h, int seg)
        {
            var tip = b + Vector3.up * h;
            for (int i = 0; i < seg; i++)
            {
                float a0 = i * Mathf.PI * 2 / seg, a1 = (i + 1) * Mathf.PI * 2 / seg;
                Vector3 p0 = b + new Vector3(Mathf.Cos(a0) * r, 0, Mathf.Sin(a0) * r), p1 = b + new Vector3(Mathf.Cos(a1) * r, 0, Mathf.Sin(a1) * r);
                mb.Tri(m, p0, tip, p1, Vector2.zero, new Vector2(0.5f, 1), Vector2.right);
                mb.Tri(m, p1, b + Vector3.up * 0.4f, p0, Vector2.zero, new Vector2(0.5f, 1), Vector2.right); // underside
            }
        }

        private static void Branch(MeshBuilder mb, Material m, Vector3 from, Vector3 dir, float len, float r)
        {
            var side = Vector3.Cross(dir, Vector3.up).normalized * r;
            var up = Vector3.Cross(side, dir).normalized * r;
            var to = from + dir * len;
            mb.Quad(m, from - side, to - side * 0.4f, to + side * 0.4f, from + side, Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
            mb.Quad(m, from + side, to + side * 0.4f, to - side * 0.4f, from - side, Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
            mb.Quad(m, from - up, to - up * 0.4f, to + up * 0.4f, from + up, Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
            mb.Quad(m, from + up, to + up * 0.4f, to - up * 0.4f, from - up, Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
        }

        private static void Blob(MeshBuilder mb, Material m, Vector3 c, Vector3 radii, int seg)
        {
            for (int i = 0; i < seg; i++)
            for (int j = 0; j < seg; j++)
            {
                float t0 = Mathf.PI * i / seg, t1 = Mathf.PI * (i + 1) / seg;
                float p0 = Mathf.PI * 2 * j / seg, p1 = Mathf.PI * 2 * (j + 1) / seg;
                Vector3 S(float t, float p) => c + Vector3.Scale(new Vector3(Mathf.Sin(t) * Mathf.Cos(p), Mathf.Cos(t), Mathf.Sin(t) * Mathf.Sin(p)), radii);
                mb.Quad(m, S(t0, p0), S(t0, p1), S(t1, p1), S(t1, p0), Vector2.zero, Vector2.right, Vector2.one, Vector2.up);
            }
        }

        // ------------------------------------------------------------------ player, rain, ambience, world bounds

        private static void BuildPlayerWeatherAudio(HomeInfo home)
        {
            Vector3 spawn; float yaw;
            if (home != null) { spawn = Ground(new Vector2(home.doorPos.x, home.doorPos.z) + home.outward * 2.4f, 0.1f); yaw = home.yaw; }
            else { spawn = Ground(VillageCentre, 0.5f); yaw = 0; }
            var player = ApartmentBuilder.BuildPlayerAndManagers(spawn, yaw, 1700f);
            var cam = player.GetComponentInChildren<Camera>();
            cam.backgroundColor = new Color(0.035f, 0.04f, 0.05f);
            var boot = Object.FindFirstObjectByType<Core.GameBootstrap>();
            Set(boot, "arrivalMessage", "Rain on Luzernerstrasse. The lake is black. Your shift starts at 22:00.");

            var rain = ApartmentBuilder.RainSystem(root, spawn + Vector3.up * 14f, new Vector3(36, 36, 0.1f), 2500);
            var follower = rain.gameObject.AddComponent<RainFollower>();
            Set(follower, "rain", rain);
            var main = rain.main; main.startLifetime = 2.2f; main.maxParticles = 9000;   // heaviest shower: 2500/s x 1.6 x 2.2 s

            var amb = new GameObject("Ambience").transform; amb.SetParent(root, false);
            // rain, wind, far-off village sounds, the church bell, the shop's own noises: one mixer around the player
            var scape = new GameObject("Soundscape").AddComponent<Soundscape>(); scape.transform.SetParent(amb, false);
            scape.hasChurch = SwissBuildings.ChurchTower.HasValue;
            if (scape.hasChurch) scape.churchPos = SwissBuildings.ChurchTower.Value;
            var drone = new GameObject("NightDrone"); drone.transform.SetParent(amb, false);
            ApartmentBuilder.AddAmbient(drone, AmbientKind.Drone, 0.05f, 0f, 10f);

            // Invisible walls at the edge of the map
            var r = map.DemRect;
            void Wall(Vector3 c, Vector3 s) { var b = new GameObject("WorldBound").AddComponent<BoxCollider>(); b.transform.SetParent(root, false); b.center = c; b.size = s; }
            Wall(new Vector3(r.center.x, 100, r.yMin + 15), new Vector3(r.width, 400, 2));
            Wall(new Vector3(r.center.x, 100, r.yMax - 15), new Vector3(r.width, 400, 2));
            Wall(new Vector3(r.xMin + 15, 100, r.center.y), new Vector3(2, 400, r.height));
            Wall(new Vector3(r.xMax - 15, 100, r.center.y), new Vector3(2, 400, r.height));
        }
    }
}
