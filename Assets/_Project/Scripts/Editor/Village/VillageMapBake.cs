using System.Collections.Generic;
using NightShift.Phone;
using UnityEditor;
using UnityEngine;

namespace NightShift.EditorTools.Village
{
    /// <summary>
    /// Bakes the smartphone map from the same OpenStreetMap data the village is built from: land use, lake
    /// (from the terrain), buildings, railway, every road and footpath, the walking route Kleinmatt 17 →
    /// Rigiblick (Dijkstra over the OSM road graph), street names and landmarks. A second texture has one
    /// extra street - "Imhofweg" - that does not exist in the world (familiarity horror, later nights).
    /// Writes Resources/PhoneMap.png, PhoneMapWrong.png and PhoneMapInfo.asset.
    /// </summary>
    public static partial class VillageBuilder
    {
        private const int MapPx = 2048;
        private const string MapDir = "Assets/_Project/Resources";

        private static Rect mapWorld;
        private static List<Vector2> bakedRoute;   // home door → Rigiblick, world XZ
        private static float bakedRouteLen;
        private static float ppm;   // pixels per metre

        private static Vector2 Px(Vector2 xz) => new Vector2((xz.x - mapWorld.xMin) * ppm, (xz.y - mapWorld.yMin) * ppm);

        private static void BakePhoneMap(HomeInfo home)
        {
            var homeXZ = home != null ? new Vector2(home.doorPos.x, home.doorPos.z) : VillageCentre;
            var homeOut = home != null ? home.outward : Vector2.zero;
            if (!GasStationSite(out var site, out var toRoad)) { Debug.LogWarning("[Night Shift] Phone map: no gas station site."); return; }

            // square world window around home + work, clamped to the DEM area
            var mid = (homeXZ + site) * 0.5f;
            float side = Mathf.Max(1700f, Vector2.Distance(homeXZ, site) + 900f);
            mapWorld = new Rect(mid.x - side / 2f, mid.y - side / 2f, side, side);
            var dem = map.DemRect;
            if (mapWorld.xMin < dem.xMin) mapWorld.x = dem.xMin;
            if (mapWorld.yMin < dem.yMin) mapWorld.y = dem.yMin;
            if (mapWorld.xMax > dem.xMax) mapWorld.x = dem.xMax - side;
            if (mapWorld.yMax > dem.yMax) mapWorld.y = dem.yMax - side;
            ppm = MapPx / side;

            int N = MapPx * MapPx;
            var buf = new Color[N];
            var mask = new float[N];
            var land = new Color(0.937f, 0.929f, 0.902f);
            for (int i = 0; i < N; i++) buf[i] = land;

            // --- land use polygons
            var meadow = new Color(0.86f, 0.915f, 0.82f);
            var forest = new Color(0.75f, 0.85f, 0.71f);
            var waterC = new Color(0.65f, 0.79f, 0.92f);
            FillWays(mask, w => { var lu = w.Tag("landuse"); return lu == "meadow" || lu == "grass" || lu == "farmland" || lu == "orchard" || lu == "village_green" || w.Tag("leisure") == "park" || w.Tag("leisure") == "pitch"; });
            Composite(buf, mask, meadow);
            FillWays(mask, w => w.Tag("landuse") == "forest" || w.Tag("natural") == "wood");
            Composite(buf, mask, forest);

            // --- the lake: anything the terrain puts below the water line
            System.Array.Clear(mask, 0, N);
            long wx = 0, wz = 0, wn = 0;
            for (int y = 0; y < MapPx; y++)
            for (int x = 0; x < MapPx; x++)
            {
                var p = new Vector2(mapWorld.xMin + (x + 0.5f) / ppm, mapWorld.yMin + (y + 0.5f) / ppm);
                if (!dem.Contains(p)) continue;
                float h = GroundY(p);
                if (h < LakeY + 0.02f) { mask[y * MapPx + x] = Mathf.Clamp01((LakeY + 0.02f - h) * 4f + 0.5f); wx += x; wz += y; wn++; }
            }
            FillWays(mask, w => w.Tag("natural") == "water", false);
            Composite(buf, mask, waterC);
            var waterMask = (float[])mask.Clone();

            // --- buildings
            FillWays(mask, w => w.Tag("building") != null);
            var buildingMask = (float[])mask.Clone();
            Composite(buf, mask, new Color(0.855f, 0.835f, 0.81f));
            System.Array.Clear(mask, 0, N);
            foreach (var w in map.Ways)
                if (w.Tag("building") != null && w.IsClosed) Polyline(mask, map.WayXZ(w), 0.45f);
            Composite(buf, mask, new Color(0.76f, 0.74f, 0.71f));

            // --- railway: grey line with white dashes
            System.Array.Clear(mask, 0, N);
            foreach (var w in map.Ways) if (w.Tag("railway") == "rail") Polyline(mask, map.WayXZ(w), 2.2f);
            Composite(buf, mask, new Color(0.6f, 0.6f, 0.62f));
            System.Array.Clear(mask, 0, N);
            foreach (var w in map.Ways) if (w.Tag("railway") == "rail") Polyline(mask, map.WayXZ(w), 1.1f, 9f);
            Composite(buf, mask, Color.white);

            // --- footpaths (dashed), then streets with a casing, then the main road on top
            System.Array.Clear(mask, 0, N);
            foreach (var w in Roads(k => k == "footway" || k == "path" || k == "steps" || k == "track" || k == "cycleway" || k == "pedestrian"))
                Polyline(mask, map.WayXZ(w), 1.0f, 4f);
            Composite(buf, mask, new Color(0.62f, 0.58f, 0.52f));
            System.Func<string, bool> street = k => k == "residential" || k == "unclassified" || k == "living_street" || k == "service" || k == "secondary" || k == "tertiary";
            System.Array.Clear(mask, 0, N);
            foreach (var w in Roads(k => street(k))) Polyline(mask, map.WayXZ(w), RoadHalfPx(w.Tag("highway")) + 1.3f);
            var roadMask = (float[])mask.Clone();
            Composite(buf, mask, new Color(0.79f, 0.78f, 0.76f));
            System.Array.Clear(mask, 0, N);
            foreach (var w in Roads(k => street(k))) Polyline(mask, map.WayXZ(w), RoadHalfPx(w.Tag("highway")));
            Composite(buf, mask, Color.white);
            System.Array.Clear(mask, 0, N);
            foreach (var w in Roads(k => k == "primary")) Polyline(mask, map.WayXZ(w), RoadHalfPx("primary") + 1.4f);
            for (int i = 0; i < N; i++) roadMask[i] = Mathf.Max(roadMask[i], mask[i]);
            Composite(buf, mask, new Color(0.86f, 0.69f, 0.38f));
            System.Array.Clear(mask, 0, N);
            foreach (var w in Roads(k => k == "primary")) Polyline(mask, map.WayXZ(w), RoadHalfPx("primary"));
            Composite(buf, mask, new Color(1f, 0.87f, 0.55f));

            // --- walking route
            var route = WalkingRoute(homeXZ + homeOut * 3f, site + toRoad * 16f, out float routeLen);
            route.Insert(0, homeXZ);
            route.Add(site);
            routeLen += Vector2.Distance(homeXZ, route[1]) + Vector2.Distance(route[route.Count - 2], site);
            bakedRoute = route; bakedRouteLen = routeLen;

            // --- the street that isn't there: branches off the route halfway, into empty land
            var wrong = (Color[])buf.Clone();
            var fake = FakeStreet(route, roadMask, buildingMask, waterMask);
            if (fake != null)
            {
                System.Array.Clear(mask, 0, N);
                Polyline(mask, fake, RoadHalfPx("residential") + 1.3f);
                Composite(wrong, mask, new Color(0.79f, 0.78f, 0.76f));
                System.Array.Clear(mask, 0, N);
                Polyline(mask, fake, RoadHalfPx("residential"));
                Composite(wrong, mask, Color.white);
                // and a small house at the end of it
                var end = fake[fake.Count - 1]; var dir = (end - fake[fake.Count - 2]).normalized; var nrm = new Vector2(-dir.y, dir.x);
                var c = end + dir * 9f;
                var house = new List<Vector2> { c - dir * 5f - nrm * 4f, c + dir * 5f - nrm * 4f, c + dir * 5f + nrm * 4f, c - dir * 5f + nrm * 4f };
                System.Array.Clear(mask, 0, N); FillPoly(mask, house); Composite(wrong, mask, new Color(0.83f, 0.78f, 0.76f));
                System.Array.Clear(mask, 0, N); Polyline(mask, house, 0.6f, 0f, true); Composite(wrong, mask, new Color(0.7f, 0.6f, 0.58f));
            }
            foreach (var target in new[] { buf, wrong })
            {
                System.Array.Clear(mask, 0, N);
                Polyline(mask, route, 4.2f);
                Composite(target, mask, new Color(0.88f, 0.93f, 1f));
                System.Array.Clear(mask, 0, N);
                Polyline(mask, route, 2.8f);
                Composite(target, mask, new Color(0.23f, 0.49f, 0.95f));
            }

            // --- write the textures + info asset
            var mapTex = SaveMapPng(buf, "PhoneMap");
            var wrongTex = SaveMapPng(wrong, "PhoneMapWrong");
            const string infoPath = MapDir + "/PhoneMapInfo.asset";
            var info = AssetDatabase.LoadAssetAtPath<PhoneMapInfo>(infoPath);
            if (info == null) { info = ScriptableObject.CreateInstance<PhoneMapInfo>(); AssetDatabase.CreateAsset(info, infoPath); }
            info.map = mapTex; info.mapWrong = wrongTex;
            info.world = mapWorld;
            info.home = homeXZ; info.station = site;
            info.homeToStationMetres = routeLen;
            info.route = route.ToArray();
            info.labels = MapLabels(wn > 0 ? new Vector2(mapWorld.xMin + (wx / (float)wn + 0.5f) / ppm, mapWorld.yMin + (wz / (float)wn + 0.5f) / ppm) : (Vector2?)null, fake);
            EditorUtility.SetDirty(info);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Night Shift] Phone map baked: {side:F0} m window, route {routeLen:F0} m over {route.Count} points, {info.labels.Count} labels, fake street {(fake != null ? "yes" : "no")}.");
        }

        private static float RoadHalfPx(string hw) => Mathf.Max(RoadWidth(hw) * ppm * 0.62f, 1.6f);

        private static IEnumerable<OsmWay> Roads(System.Predicate<string> kind)
        {
            foreach (var w in map.Ways)
            {
                var hw = w.Tag("highway");
                if (hw == null || w.Tag("area") == "yes" || !kind(hw)) continue;
                yield return w;
            }
        }

        // ---------- raster helpers (mask = coverage 0..1, composited with one colour)

        private static void Composite(Color[] buf, float[] mask, Color c)
        {
            for (int i = 0; i < buf.Length; i++)
            {
                float a = mask[i];
                if (a <= 0f) continue;
                buf[i] = a >= 1f ? c : Color.Lerp(buf[i], c, a);
            }
        }

        private static void FillWays(float[] mask, System.Predicate<OsmWay> pick, bool clear = true)
        {
            if (clear) System.Array.Clear(mask, 0, mask.Length);
            foreach (var w in map.Ways)
            {
                if (!w.IsClosed || !pick(w)) continue;
                var pts = map.WayXZ(w);
                if (pts.Count < 4) continue;
                FillPoly(mask, pts);
            }
        }

        /// <summary>Even-odd scanline fill (world XZ polygon) with 2× vertical supersampling for soft edges.</summary>
        private static void FillPoly(float[] mask, List<Vector2> world)
        {
            var p = new List<Vector2>(world.Count);
            float minY = float.MaxValue, maxY = float.MinValue;
            foreach (var w in world) { var q = Px(w); p.Add(q); minY = Mathf.Min(minY, q.y); maxY = Mathf.Max(maxY, q.y); }
            int y0 = Mathf.Max(0, Mathf.FloorToInt(minY)), y1 = Mathf.Min(MapPx - 1, Mathf.CeilToInt(maxY));
            var xs = new List<float>();
            for (int y = y0; y <= y1; y++)
            for (int s = 0; s < 2; s++)
            {
                float sy = y + 0.25f + s * 0.5f;
                xs.Clear();
                for (int i = 0, j = p.Count - 1; i < p.Count; j = i++)
                {
                    var a = p[i]; var b = p[j];
                    if ((a.y > sy) != (b.y > sy)) xs.Add(a.x + (sy - a.y) / (b.y - a.y) * (b.x - a.x));
                }
                xs.Sort();
                for (int k = 0; k + 1 < xs.Count; k += 2)
                {
                    float xa = xs[k], xb = xs[k + 1];
                    int ia = Mathf.Max(0, Mathf.FloorToInt(xa)), ib = Mathf.Min(MapPx - 1, Mathf.FloorToInt(xb));
                    for (int x = ia; x <= ib; x++)
                    {
                        float cov = Mathf.Clamp01(Mathf.Min(x + 1, xb) - Mathf.Max(x, xa)) * 0.5f;
                        int idx = y * MapPx + x;
                        mask[idx] = Mathf.Min(1f, mask[idx] + cov);
                    }
                }
            }
        }

        private static void Polyline(float[] mask, List<Vector2> world, float halfPx, float dashPx = 0f, bool closed = false)
        {
            float along = 0f;
            int n = world.Count;
            for (int i = 0; i + 1 < n + (closed ? 1 : 0); i++)
            {
                var a = Px(world[i]); var b = Px(world[(i + 1) % n]);
                Segment(mask, a, b, halfPx, dashPx, along);
                along += Vector2.Distance(a, b);
            }
        }

        private static void Segment(float[] mask, Vector2 a, Vector2 b, float half, float dash, float along0)
        {
            int x0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.x, b.x) - half - 1)), x1 = Mathf.Min(MapPx - 1, Mathf.CeilToInt(Mathf.Max(a.x, b.x) + half + 1));
            int y0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.y, b.y) - half - 1)), y1 = Mathf.Min(MapPx - 1, Mathf.CeilToInt(Mathf.Max(a.y, b.y) + half + 1));
            if (x0 > x1 || y0 > y1) return;
            var ab = b - a; float len2 = ab.sqrMagnitude, len = Mathf.Sqrt(len2);
            for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                var p = new Vector2(x + 0.5f, y + 0.5f);
                float t = len2 > 1e-6f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / len2) : 0f;
                float d = Vector2.Distance(p, a + ab * t);
                float cov = Mathf.Clamp01(half + 0.5f - d);
                if (cov <= 0f) continue;
                if (dash > 0f && ((along0 + t * len) % (dash * 2f)) > dash) continue;
                int idx = y * MapPx + x;
                if (cov > mask[idx]) mask[idx] = cov;
            }
        }

        private static float MaskAt(float[] mask, Vector2 world)
        {
            var p = Px(world);
            int x = (int)p.x, y = (int)p.y;
            if (x < 0 || y < 0 || x >= MapPx || y >= MapPx) return 1f;
            return mask[y * MapPx + x];
        }

        private static Texture2D SaveMapPng(Color[] buf, string name)
        {
            var tex = new Texture2D(MapPx, MapPx, TextureFormat.RGB24, false);
            tex.SetPixels(buf);
            tex.Apply();
            string path = $"{MapDir}/{name}.png";
            System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.textureType = TextureImporterType.Default;
            imp.mipmapEnabled = true;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.filterMode = FilterMode.Trilinear;
            imp.anisoLevel = 4;
            imp.maxTextureSize = MapPx;
            imp.sRGBTexture = true;
            imp.textureCompression = TextureImporterCompression.CompressedHQ;
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        // ---------- routing over the OSM road graph

        private static List<Vector2> WalkingRoute(Vector2 from, Vector2 to, out float length)
        {
            var index = new Dictionary<long, int>();
            var pos = new List<Vector2>();
            var adj = new List<List<(int to, float w)>>();
            int Node(long id, Vector2 p)
            {
                if (index.TryGetValue(id, out int i)) return i;
                i = pos.Count; index[id] = i; pos.Add(p); adj.Add(new List<(int, float)>());
                return i;
            }
            foreach (var w in map.Ways)
            {
                var hw = w.Tag("highway");
                if (hw == null || w.Tag("area") == "yes" || RoadWidth(hw) <= 0f) continue;
                float cost = hw == "steps" ? 1.6f : hw == "track" ? 1.3f : hw == "service" ? 1.15f : 1f;
                int prev = -1;
                foreach (var id in w.nodes)
                {
                    if (!map.TryNodeXZ(id, out var p)) { prev = -1; continue; }
                    int cur = Node(id, p);
                    if (prev >= 0)
                    {
                        float d = Vector2.Distance(pos[prev], p) * cost;
                        adj[prev].Add((cur, d)); adj[cur].Add((prev, d));
                    }
                    prev = cur;
                }
            }
            int Nearest(Vector2 p) { int best = -1; float bd = float.MaxValue; for (int i = 0; i < pos.Count; i++) { float d = (pos[i] - p).sqrMagnitude; if (d < bd && adj[i].Count > 0) { bd = d; best = i; } } return best; }
            int s = Nearest(from), t = Nearest(to);
            length = 0f;
            if (s < 0 || t < 0) return new List<Vector2> { from, to };

            var dist = new float[pos.Count]; var back = new int[pos.Count];
            for (int i = 0; i < dist.Length; i++) { dist[i] = float.MaxValue; back[i] = -1; }
            dist[s] = 0f;
            var open = new SortedSet<(float d, int i)>();
            open.Add((0f, s));
            while (open.Count > 0)
            {
                var (d, u) = open.Min; open.Remove(open.Min);
                if (u == t) break;
                if (d > dist[u]) continue;
                foreach (var (v, wgt) in adj[u])
                {
                    float nd = d + wgt;
                    if (nd >= dist[v]) continue;
                    if (dist[v] < float.MaxValue) open.Remove((dist[v], v));
                    dist[v] = nd; back[v] = u; open.Add((nd, v));
                }
            }
            var path = new List<Vector2>();
            for (int v = t; v >= 0; v = back[v]) { path.Add(pos[v]); if (v == s) break; }
            path.Reverse();
            for (int i = 1; i < path.Count; i++) length += Vector2.Distance(path[i - 1], path[i]);
            if (path.Count < 2) path = new List<Vector2> { from, to };
            return path;
        }

        // ---------- the fake street

        private static List<Vector2> FakeStreet(List<Vector2> route, float[] roads, float[] buildings, float[] water)
        {
            var line = Resample(route, 10f);
            List<Vector2> best = null; int bestScore = -1;
            for (int i = line.Count * 35 / 100; i < line.Count * 75 / 100; i++)
            {
                var dir = (line[Mathf.Min(i + 1, line.Count - 1)] - line[Mathf.Max(i - 1, 0)]).normalized;
                var nrm = new Vector2(-dir.y, dir.x);
                foreach (float s in new[] { 1f, -1f })
                foreach (float bend in new[] { 12f, -12f, 0f })
                {
                    var a = line[i];
                    var d1 = nrm * s;
                    var d2 = (Vector2)(Quaternion.Euler(0, 0, bend) * d1);
                    var pts = new List<Vector2> { a, a + d1 * 70f, a + d1 * 70f + d2 * 80f };
                    int score = 0; bool ok = true;
                    foreach (var p in Resample(pts, 6f))
                    {
                        if ((p - a).magnitude < 14f) continue;
                        bool free = MaskAt(roads, p) < 0.05f && MaskAt(buildings, p) < 0.05f && MaskAt(water, p) < 0.05f
                                    && !(p.x < mapWorld.xMin + 20 || p.y < mapWorld.yMin + 20 || p.x > mapWorld.xMax - 20 || p.y > mapWorld.yMax - 20);
                        if (free) score++; else ok = false;
                    }
                    if (ok) score += 1000;
                    if (score > bestScore) { bestScore = score; best = pts; }
                }
            }
            return best;
        }

        // ---------- labels

        private static List<MapLabel> MapLabels(Vector2? lakeCentre, List<Vector2> fake)
        {
            var labels = new List<MapLabel>();
            var inner = new Rect(mapWorld.xMin + 30, mapWorld.yMin + 30, mapWorld.width - 60, mapWorld.height - 60);
            bool Free(Vector2 p, float r) { foreach (var l in labels) if ((l.pos - p).sqrMagnitude < r * r) return false; return true; }

            // street names along the longest stretch of each named street
            var byName = new Dictionary<string, List<List<Vector2>>>();
            foreach (var w in map.Ways)
            {
                var hw = w.Tag("highway"); var name = w.Tag("name");
                if (hw == null || string.IsNullOrEmpty(name) || RoadWidth(hw) <= 0f) continue;
                if (!byName.TryGetValue(name, out var list)) byName[name] = list = new List<List<Vector2>>();
                list.Add(map.WayXZ(w));
            }
            foreach (var kv in byName)
            {
                List<Vector2> longest = null; float lmax = 0f;
                float total = 0f;
                foreach (var pl in kv.Value)
                {
                    float l = 0f; for (int i = 1; i < pl.Count; i++) l += Vector2.Distance(pl[i - 1], pl[i]);
                    total += l;
                    if (l > lmax) { lmax = l; longest = pl; }
                }
                if (longest == null || lmax < 35f) continue;
                int copies = total > 900f ? 3 : total > 450f ? 2 : 1;
                var pts = Resample(longest, 4f);
                for (int c = 0; c < copies; c++)
                {
                    int i = Mathf.Clamp((int)(pts.Count * (c + 0.5f) / copies), 1, pts.Count - 2);
                    var p = pts[i];
                    if (!inner.Contains(p) || !Free(p, 120f)) continue;
                    var d = pts[i + 1] - pts[i - 1];
                    float ang = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
                    if (ang > 90f) ang -= 180f; else if (ang < -90f) ang += 180f;
                    labels.Add(new MapLabel { text = kv.Key, pos = p, angle = ang, size = 11, street = true });
                }
            }

            // landmarks (real names from OSM)
            foreach (var n in map.TaggedNodes)
            {
                var name = n.Tag("name");
                if (string.IsNullOrEmpty(name)) continue;
                var am = n.Tag("amenity"); var rw = n.Tag("railway"); var pl = n.Tag("place");
                bool place = pl == "village" || pl == "hamlet" || pl == "locality" || pl == "neighbourhood";
                bool lm = place || rw == "station" || rw == "halt" || n.Tag("tourism") == "hotel" || n.Tag("historic") != null
                          || am == "restaurant" || am == "place_of_worship" || am == "school" || am == "post_office" || am == "townhall" || am == "cafe" || am == "bank";
                if (!lm) continue;
                var p = OsmMap.Project(n.lat, n.lon);
                if (!inner.Contains(p) || !Free(p, place ? 160f : 70f)) continue;
                labels.Add(new MapLabel { text = rw != null && !name.Contains("Bahnhof") ? $"{name} (Bahnhof)" : name, pos = p, size = pl == "village" ? 17 : place ? 14 : 12 });
            }
            if (lakeCentre.HasValue && inner.Contains(lakeCentre.Value))
                labels.Add(new MapLabel { text = "Vierwaldstättersee", pos = lakeCentre.Value, size = 14, angle = 0 });
            if (fake != null && fake.Count >= 2)
            {
                var a = fake[1]; var b = fake[fake.Count - 1];
                var d = b - fake[0];
                float ang = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
                if (ang > 90f) ang -= 180f; else if (ang < -90f) ang += 180f;
                labels.Add(new MapLabel { text = "Imhofweg", pos = (a + b) * 0.5f, angle = ang, size = 11, street = true, fake = true });
            }
            return labels;
        }
    }
}
