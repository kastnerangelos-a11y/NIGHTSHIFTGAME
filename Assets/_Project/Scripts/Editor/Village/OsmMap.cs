using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace NightShift.EditorTools.Village
{
    public class OsmWay
    {
        public long id;
        public List<long> nodes = new List<long>();
        public Dictionary<string, string> tags = new Dictionary<string, string>();
        public string Tag(string k) => tags.TryGetValue(k, out var v) ? v : null;
        public bool IsClosed => nodes.Count > 3 && nodes[0] == nodes[nodes.Count - 1];
    }

    public class OsmNode
    {
        public long id;
        public double lat, lon;
        public Dictionary<string, string> tags;
        public string Tag(string k) => tags != null && tags.TryGetValue(k, out var v) ? v : null;
    }

    /// <summary>
    /// Real map data for Merlischachen (OpenStreetMap, ODbL) + EU-DEM elevation grid,
    /// with a local metric projection centred on the village. 1 Unity unit = 1 metre, +Z = north, +X = east.
    /// World Y = elevation (m above sea level) - BaseElevation.
    /// </summary>
    public class OsmMap
    {
        public const string OsmPath = "Assets/_Project/Data/merlischachen_osm.json";
        public const string DemPath = "Assets/_Project/Data/merlischachen_dem.json";
        public const double CenterLat = 47.066, CenterLon = 8.401;
        public const float BaseElevation = 428f;      // world y = 0
        public const float LakeLevel = 433.7f;        // Vierwaldstättersee mean level

        private const double MPerDegLat = 111132.0;
        private static readonly double MPerDegLon = 111320.0 * System.Math.Cos(CenterLat * System.Math.PI / 180.0);

        public readonly Dictionary<long, OsmNode> Nodes = new Dictionary<long, OsmNode>();
        public readonly List<OsmWay> Ways = new List<OsmWay>();
        public readonly List<OsmNode> TaggedNodes = new List<OsmNode>();

        // DEM
        public double DemLat0, DemLat1, DemLon0, DemLon1;
        public int DemSize;
        public float[] Dem;

        public static OsmMap Load()
        {
            var map = new OsmMap();
            map.LoadOsm(File.ReadAllText(OsmPath, System.Text.Encoding.UTF8));
            map.LoadDem(File.ReadAllText(DemPath, System.Text.Encoding.UTF8));
            return map;
        }

        private void LoadOsm(string json)
        {
            var root = (Dictionary<string, object>)MiniJson.Parse(json);
            foreach (var eo in (List<object>)root["elements"])
            {
                var e = (Dictionary<string, object>)eo;
                string type = (string)e["type"];
                long id = (long)(double)e["id"];
                Dictionary<string, string> tags = null;
                if (e.TryGetValue("tags", out var to))
                {
                    tags = new Dictionary<string, string>();
                    foreach (var kv in (Dictionary<string, object>)to) tags[kv.Key] = kv.Value as string;
                }
                if (type == "node")
                {
                    if (!Nodes.TryGetValue(id, out var n)) { n = new OsmNode { id = id }; Nodes[id] = n; }
                    n.lat = (double)e["lat"]; n.lon = (double)e["lon"];
                    if (tags != null) { n.tags = tags; TaggedNodes.Add(n); }
                }
                else if (type == "way" && tags != null)
                {
                    var w = new OsmWay { id = id, tags = tags };
                    foreach (var no in (List<object>)e["nodes"]) w.nodes.Add((long)(double)no);
                    Ways.Add(w);
                }
            }
        }

        private void LoadDem(string json)
        {
            var d = (Dictionary<string, object>)MiniJson.Parse(json);
            DemLat0 = (double)d["lat0"]; DemLat1 = (double)d["lat1"];
            DemLon0 = (double)d["lon0"]; DemLon1 = (double)d["lon1"];
            DemSize = (int)(double)d["size"];
            var h = (List<object>)d["heights"];
            Dem = new float[h.Count];
            for (int i = 0; i < h.Count; i++) Dem[i] = h[i] == null ? LakeLevel : (float)(double)h[i];
        }

        // ---------------------------------------------------------------- projection

        public static Vector2 Project(double lat, double lon) =>
            new Vector2((float)((lon - CenterLon) * MPerDegLon), (float)((lat - CenterLat) * MPerDegLat));

        public static Vector2 Unproject(Vector2 xz) =>
            new Vector2((float)(CenterLat + xz.y / MPerDegLat), (float)(CenterLon + xz.x / MPerDegLon)); // (lat, lon)

        public Vector2 NodeXZ(long id) { var n = Nodes[id]; return Project(n.lat, n.lon); }

        public bool TryNodeXZ(long id, out Vector2 p)
        {
            if (Nodes.TryGetValue(id, out var n)) { p = Project(n.lat, n.lon); return true; }
            p = default; return false;
        }

        public List<Vector2> WayXZ(OsmWay w)
        {
            var pts = new List<Vector2>(w.nodes.Count);
            foreach (var id in w.nodes) if (TryNodeXZ(id, out var p)) pts.Add(p);
            return pts;
        }

        /// <summary>World-space rectangle covered by the DEM (x/z min and size).</summary>
        public Rect DemRect
        {
            get
            {
                var a = Project(DemLat0, DemLon0); var b = Project(DemLat1, DemLon1);
                return Rect.MinMaxRect(a.x, a.y, b.x, b.y);
            }
        }

        /// <summary>Elevation (m a.s.l.) at a world XZ position, bicubic-smoothed from the DEM grid.</summary>
        public float ElevationAt(Vector2 xz)
        {
            var r = DemRect;
            float fx = Mathf.Clamp01((xz.x - r.xMin) / r.width) * (DemSize - 1);
            float fz = Mathf.Clamp01((xz.y - r.yMin) / r.height) * (DemSize - 1);
            int ix = Mathf.FloorToInt(fx), iz = Mathf.FloorToInt(fz);
            float tx = fx - ix, tz = fz - iz;
            float Row(int z)
            {
                float p0 = H(ix - 1, z), p1 = H(ix, z), p2 = H(ix + 1, z), p3 = H(ix + 2, z);
                return CatmullRom(p0, p1, p2, p3, tx);
            }
            return CatmullRom(Row(iz - 1), Row(iz), Row(iz + 1), Row(iz + 2), tz);
        }

        private float H(int x, int z)
        {
            x = Mathf.Clamp(x, 0, DemSize - 1); z = Mathf.Clamp(z, 0, DemSize - 1);
            return Dem[z * DemSize + x]; // grid stored lat-major: index = latIndex * size + lonIndex
        }

        private static float CatmullRom(float p0, float p1, float p2, float p3, float t)
        {
            return 0.5f * ((2 * p1) + (-p0 + p2) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t * t + (-p0 + 3 * p1 - 3 * p2 + p3) * t * t * t);
        }
    }
}
