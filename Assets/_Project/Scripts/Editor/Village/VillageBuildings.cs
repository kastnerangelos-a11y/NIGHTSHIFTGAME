using System.Collections.Generic;
using NightShift.Core;
using NightShift.Interaction;
using UnityEngine;
using static NightShift.EditorTools.BuildKit;

namespace NightShift.EditorTools.Village
{
    public class HomeInfo
    {
        public Vector3 doorPos;     // world, at the door threshold
        public Vector2 outward;     // XZ normal pointing out of the building
        public float yaw;
    }

    public static partial class VillageBuilder
    {
        /// <summary>Village centre: the Dorfladen / post office on Luzernerstrasse.</summary>
        private static Vector2 VillageCentre => OsmMap.Project(47.06584, 8.40815);

        private static HomeInfo BuildBuildings()
        {
            var parent = new GameObject("Buildings").transform;
            parent.SetParent(root, false);
            var dem = map.DemRect;

            // Candidate home: an apartment block close to the village centre and to Luzernerstrasse.
            OsmWay homeWay = null; float homeScore = float.MaxValue;
            foreach (var w in map.Ways)
            {
                if (w.Tag("building") != "apartments" || !w.IsClosed) continue;
                var c = Centroid(map.WayXZ(w));
                NearestRoadPoint(c, out float dRoad, out _, k => k == "primary");
                float score = Vector2.Distance(c, VillageCentre) + dRoad * 2f;
                if (score < homeScore) { homeScore = score; homeWay = w; }
            }

            int count = 0;
            HomeInfo home = null;
            foreach (var w in map.Ways)
            {
                string type = w.Tag("building");
                if (type == null || !w.IsClosed) continue;
                var pts = map.WayXZ(w);
                if (pts.Count < 4) continue;
                pts.RemoveAt(pts.Count - 1);
                var c = Centroid(pts);
                if (!dem.Contains(c)) continue;
                float area = Mathf.Abs(SwissBuildings.SignedArea(pts));
                if (area < 6f) continue;

                var spec = new BuildingSpec
                {
                    id = w.id, footprint = pts, type = type,
                    levels = Levels(w, type, area),
                    style = Style(w, type, area),
                    downhill = Downhill(c),
                };
                // front door faces the nearest street/footpath (not for sheds, garages, carports)
                if (area > 35f && type != "garage" && type != "garages" && type != "carport" && type != "shed" && type != "roof")
                    spec.doorToward = NearestRoadPoint(c, out _, out _, k => k != "steps" && k != "track");

                if (w == homeWay) { spec.style = FacadeStyle.ApartmentBlock; spec.levels = Mathf.Max(spec.levels, 4); spec.customEntrance = true; }
                SwissBuildings.Build(spec, GroundY, parent, rnd);
                count++;

                if (w == homeWay && spec.doorToward.HasValue)
                {
                    var door = SwissBuildings.FindDoor(pts, spec.doorToward.Value);
                    if (door.HasValue) home = MakeHomeEntrance(door.Value, pts);
                }
            }
            Debug.Log($"[Night Shift] {count} buildings generated. Home: {(homeWay != null ? homeWay.id.ToString() : "none")}");
            return home;
        }

        private static int Levels(OsmWay w, string type, float area)
        {
            if (int.TryParse(w.Tag("building:levels"), out int lv) && lv > 0) return Mathf.Clamp(lv, 1, 8);
            switch (type)
            {
                case "garage": case "garages": case "shed": case "carport": case "roof": case "hut": return 1;
                case "apartments": return area > 250 ? 4 : 3;
                case "hotel": return 3;
                case "church": case "chapel": return 2;
                case "school": case "fire_station": case "train_station": return 2;
            }
            if (area < 45f) return 1;
            if (area < 160f) return 2;
            return 3;
        }

        private static FacadeStyle Style(OsmWay w, string type, float area)
        {
            switch (type)
            {
                case "apartments": return FacadeStyle.ApartmentBlock;
                case "hotel": return FacadeStyle.Timber;          // the big historic chalet hotel by the lake
                case "church": case "chapel": case "school": case "train_station": return FacadeStyle.PlasterWhite;
                case "barn": case "farm_auxiliary": case "hut": case "shed": return FacadeStyle.Timber;
            }
            if (area > 420f) return FacadeStyle.ApartmentBlock;
            int h = (int)(w.id % 10);
            return h < 3 ? FacadeStyle.Timber : h < 7 ? FacadeStyle.PlasterWhite : FacadeStyle.PlasterCream;
        }

        private static Vector2 Downhill(Vector2 c)
        {
            float e = 4f;
            float dx = GroundY(c + Vector2.right * e) - GroundY(c - Vector2.right * e);
            float dz = GroundY(c + Vector2.up * e) - GroundY(c - Vector2.up * e);
            var g = new Vector2(-dx, -dz);
            return g.sqrMagnitude < 1e-4f ? Vector2.down : g.normalized;
        }

        public static Vector2 Centroid(List<Vector2> pts)
        {
            Vector2 s = Vector2.zero;
            foreach (var p in pts) s += p;
            return s / pts.Count;
        }

        /// <summary>Entrance of the player's building: scene door, mailboxes, bell panel, house number, porch light, spawn point.</summary>
        private static HomeInfo MakeHomeEntrance((Vector2 p, Vector2 n, float yaw) door, List<Vector2> footprint)
        {
            float gMax = float.MinValue;
            foreach (var q in footprint) gMax = Mathf.Max(gMax, GroundY(q));
            float floor0 = gMax + 0.2f;
            // Group stays at the origin so BuildKit helpers (which take local positions) can use world coordinates.
            var t = new GameObject("Home_Kleinmatt").transform;
            t.SetParent(root, false);
            var rotation = Quaternion.Euler(0, door.yaw, 0);   // local X runs along the wall
            Vector3 doorWorld = new Vector3(door.p.x, floor0, door.p.y);
            Vector3 outward = new Vector3(door.n.x, 0, door.n.y);

            var frame = Mat("EntranceFrameAlu", new Color(0.55f, 0.56f, 0.56f), 0.25f, 0.55f);
            var glass = MakeTransparent(Mat("EntranceGlass", new Color(0.3f, 0.35f, 0.35f), 0.1f, 0.9f), 0.35f);
            Vector3 basePos = doorWorld + outward * 0.08f;

            var doorGo = Box("EntranceDoor", basePos + Vector3.up * 1.1f, new Vector3(1.2f, 2.2f, 0.08f), frame, t, false);
            doorGo.transform.rotation = rotation;
            var glassGo = Box("EntranceDoorGlass", basePos + Vector3.up * 1.2f + outward * 0.045f, new Vector3(0.9f, 1.7f, 0.01f), glass, t, false, false);
            glassGo.transform.rotation = rotation;
            var sd = doorGo.AddComponent<SceneDoor>();
            Set(sd, "displayName", "entrance door"); Set(sd, "targetScene", "Apartment"); Set(sd, "targetSpawn", "FromVillage");
            Set(sd, "verb", "Go home"); Set(sd, "lockable", false); Set(sd, "locked", false);

            // canopy + porch light (real light, flickering)
            var canopy = Box("EntranceCanopy", basePos + Vector3.up * 2.6f + outward * 0.6f, new Vector3(2.0f, 0.12f, 1.2f), Mat("CanopyConcrete", new Color(0.5f, 0.5f, 0.48f), 0.4f, 0.1f, 0.6f), t, false);
            canopy.transform.rotation = rotation;
            var lampPos = basePos + Vector3.up * 2.48f + outward * 0.3f;
            Prim(PrimitiveType.Cylinder, "PorchLamp", lampPos, new Vector3(0.25f, 0.03f, 0.25f), Mat("PorchLampGlow", new Color(1, 0.9f, 0.7f), 0.05f, 0.3f, 0f, new Color(1.5f, 1.2f, 0.8f)), t, null, false);
            var l = PointLight("PorchLight", lampPos - Vector3.up * 0.2f, new Color(1f, 0.85f, 0.65f), 1.4f, 9f, t, LightShadows.Soft);
            l.gameObject.AddComponent<Apartment.FlickerLight>();

            // Mailboxes (Briefkastenanlage) + bell panel beside the door
            Vector3 side = Vector3.Cross(Vector3.up, outward).normalized;
            var mbx = Mat("MailboxGrey", new Color(0.4f, 0.42f, 0.43f), 0.3f, 0.5f);
            for (int r = 0; r < 3; r++)
            for (int c = 0; c < 4; c++)
            {
                var b = Box("Mailbox", basePos + side * (1.2f + c * 0.36f) + Vector3.up * (0.9f + r * 0.32f) + outward * 0.15f, new Vector3(0.34f, 0.3f, 0.3f), mbx, t, false, c != 0 || r != 0);
                b.transform.rotation = rotation;
            }
            var bell = Box("BellPanel", basePos - side * 0.85f + Vector3.up * 1.35f + outward * 0.03f, new Vector3(0.18f, 0.4f, 0.03f), frame, t, false);
            bell.transform.rotation = rotation;
            bell.AddComponent<Apartment.ExamineInteractable>().Configure("doorbells", "Read",
                "Eight bells. Imhof. Bachmann. Kälin. (blank). Odermatt. Your name, in your own handwriting. Ulrich. Another one with your name, in handwriting you don't recognise.");

            // House number plate (white on blue, the Swiss standard)
            var plate = Box("HouseNumber", basePos + side * 0.85f + Vector3.up * 2.2f + outward * 0.02f, new Vector3(0.22f, 0.16f, 0.02f), Mat("HouseNumberBlue", new Color(0.1f, 0.2f, 0.45f), 0.2f, 0.4f), t, false, false);
            plate.transform.rotation = rotation;
            AddText(t, "17", basePos + side * 0.85f + Vector3.up * 2.2f + outward * 0.035f, Quaternion.LookRotation(-outward), 0.12f, Color.white);

            // Courtyard lamp post a few metres out (the path to the door is the only lit thing here)
            // (never on the path or the road in front of the house: first free spot around the usual place)
            var side2 = new Vector2(side.x, side.z);
            var postXZ = door.p + door.n * 6.5f + side2 * 2.2f;
            {
                bool Free(Vector2 q)
                {
                    for (int a = 0; a < 5; a++)
                    {
                        var o = a == 0 ? Vector2.zero : new Vector2(a == 1 ? 0.35f : a == 2 ? -0.35f : 0f, a == 3 ? 0.35f : a == 4 ? -0.35f : 0f);
                        if (!SpotValid(q + o, 0.12f, Spot.Pole, out var why) && !why.StartsWith("in a reserved")) return false;
                    }
                    return true;
                }
                bool found = false;
                foreach (float along in new[] { 6.5f, 5.5f, 7.5f, 4.5f, 8.5f, 3.5f })
                {
                    foreach (float across in new[] { 2.2f, -2.2f, 3.2f, -3.2f, 4.4f, -4.4f, 1.4f, -1.4f })
                    {
                        var q = door.p + door.n * along + side2 * across;
                        if (!Free(q)) continue;
                        postXZ = q; found = true; break;
                    }
                    if (found) break;
                }
            }
            var postBase = Ground(postXZ, -0.05f);
            Prim(PrimitiveType.Cylinder, "CourtyardLampPost", postBase + Vector3.up * 1.6f, new Vector3(0.1f, 1.6f, 0.1f), Mat("LampPoleGrey", new Color(0.38f, 0.4f, 0.4f), 0.35f, 0.45f, 0.3f), t);
            Prim(PrimitiveType.Sphere, "CourtyardLampGlobe", postBase + Vector3.up * 3.35f, Vector3.one * 0.4f, Mat("GlobeGlow", new Color(1f, 0.95f, 0.85f), 0.05f, 0.3f, 0f, new Color(1.4f, 1.25f, 1.0f)), t, null, false);
            PointLight("CourtyardLight", postBase + Vector3.up * 3.1f, new Color(1f, 0.88f, 0.7f), 1.3f, 13f, t, LightShadows.Soft);

            // Spawn point outside the door, facing the street
            var sp = new GameObject("Spawn_HomeEntrance").AddComponent<SpawnPoint>();
            sp.id = "HomeEntrance";
            sp.transform.SetParent(root, false);
            var spXZ = door.p + door.n * 2.4f;
            sp.transform.position = Ground(spXZ, 0.05f);
            sp.transform.rotation = Quaternion.LookRotation(outward);

            // Your scooter, parked on the courtyard path beside the door (opposite the lamp post), nose to the street
            var scXZ = door.p + door.n * 3.8f - new Vector2(side.x, side.z) * 1.9f;
            // pick the heading with the most free road ahead (along the path either way, or out to the street)
            var scPos = Ground(scXZ, 0f);
            Physics.SyncTransforms();
            Vector3 bestDir = outward; float bestFree = -1f;
            foreach (var d in new[] { side, -side, outward })
            {
                float free = Physics.SphereCast(scPos + Vector3.up * 0.7f, 0.3f, d, out var hit, 30f) ? hit.distance : 30f;
                if (d != outward) free *= 1.2f;   // prefer riding off along the path
                if (free > bestFree) { bestFree = free; bestDir = d; }
            }
            BuildScooter(root, scPos, Quaternion.LookRotation(bestDir));

            return new HomeInfo { doorPos = doorWorld, outward = door.n, yaw = sp.transform.eulerAngles.y };
        }

        private static Material worldTextMat;

        /// <summary>Depth-tested font material (the built-in one draws through walls).</summary>
        public static Material WorldTextMaterial(Font font)
        {
            if (worldTextMat != null) return worldTextMat;
            const string path = BuildKit.MatDir + "/M_WorldText.mat";
            worldTextMat = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(path);
            if (worldTextMat == null)
            {
                worldTextMat = new Material(Shader.Find("NightShift/WorldText"));
                UnityEditor.AssetDatabase.CreateAsset(worldTextMat, path);
            }
            worldTextMat.mainTexture = font.material.mainTexture;
            UnityEditor.EditorUtility.SetDirty(worldTextMat);
            return worldTextMat;
        }

        /// <summary>World-space text (signs). Uses the built-in font; unlit, which reads like reflective sign paint at night.</summary>
        public static TextMesh AddText(Transform parent, string text, Vector3 worldPos, Quaternion rot, float charHeight, Color c)
        {
            var go = new GameObject("Text_" + text);
            go.transform.SetParent(parent, true);
            go.transform.position = worldPos;
            go.transform.rotation = rot;
            var tm = go.AddComponent<TextMesh>();
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            tm.font = font;
            go.GetComponent<MeshRenderer>().sharedMaterial = WorldTextMaterial(font);
            tm.text = text; tm.fontSize = 64; tm.characterSize = charHeight / 6.4f * 1.0f;
            tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center; tm.color = c;
            return tm;
        }
    }
}
