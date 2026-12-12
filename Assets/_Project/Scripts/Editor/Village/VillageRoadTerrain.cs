using UnityEngine;

namespace NightShift.EditorTools.Village
{
    /// <summary>Shapes the terrain to the road network: the ground under every surface sits just below it, the verge
    /// meets the surface edge flush, and the hillside is blended back in over a few metres.</summary>
    public static partial class VillageBuilder
    {
        private static void ConformTerrainToRoads()
        {
            var data = terrain.terrainData;
            int res = data.heightmapResolution;
            var r = map.DemRect;
            var h = data.GetHeights(0, 0, res, res);
            float baseY = terrain.transform.position.y, sy = data.size.y;
            float cellX = r.width / (res - 1), cellZ = r.height / (res - 1);
            int touched = 0;
            for (int z = 0; z < res; z++)
            for (int x = 0; x < res; x++)
            {
                var p = new Vector2(r.xMin + x * cellX, r.yMin + z * cellZ);
                if (!NearNet(p)) continue;
                var f = Fields(p);
                float dS = f.Any;
                if (dS >= 11f) continue;
                if (gasSiteFound)
                {   // the levelled forecourt keeps its own height
                    var g = p - gasSite; var side = new Vector2(gasToRoad.y, -gasToRoad.x);
                    float lz = Vector2.Dot(g, gasToRoad);
                    if (Mathf.Abs(Vector2.Dot(g, side)) < 16f && lz < 9f && lz > -20f) continue;
                }
                float hd = DesignH(p);
                if (float.IsNaN(hd)) continue;
                float top = hd + SurfaceLift;
                // beside the main road everything is raised with the sidewalk, but the ground next to the asphalt stays low
                float raise = Raise(p, f.main) * SStep(1.2f, 2.4f, f.paved);
                float ty;
                if (dS < 0.3f) ty = top + raise - 0.06f;                              // under a surface
                else
                {
                    float verge = top + raise - 0.035f;                                // flush with the surface edge
                    float orig = h[z, x] * sy + baseY;
                    // the bank back to the hillside: 5 m wide, wider where the road is cut in or built up a lot
                    float width = Mathf.Clamp(2.2f * Mathf.Abs(orig - verge), 5f, 8.7f);
                    ty = Mathf.Lerp(verge, orig, SStep(2.3f, 2.3f + width, dS));
                }
                h[z, x] = Mathf.Clamp01((ty - baseY) / sy);
                touched++;
            }
            data.SetHeights(0, 0, h);
            Debug.Log($"[Night Shift] Terrain conformed to the road height field ({touched} height samples).");
        }

        /// <summary>
        /// Safety net after the meshes exist: a heightmap cell (1.7 m) is coarser than the road grid, so on tight
        /// vertical curves the interpolated ground can still reach the surface. Probe 3x3 points in every terrain quad
        /// near a road (7x7, every 25 cm) and pull down whichever corners hold the ground above the finished surface.
        /// </summary>
        private static void SettleTerrainUnderRoads()
        {
            Physics.SyncTransforms();
            foreach (var mc in Object.FindObjectsByType<MeshCollider>(FindObjectsSortMode.None))
                if (mc.name.StartsWith("Roads_")) { var sm = mc.sharedMesh; mc.sharedMesh = null; mc.sharedMesh = sm; }
            Physics.SyncTransforms();
            var data = terrain.terrainData;
            int res = data.heightmapResolution;
            var r = map.DemRect;
            var h = data.GetHeights(0, 0, res, res);
            float baseY = terrain.transform.position.y, sy = data.size.y;
            float cellX = r.width / (res - 1), cellZ = r.height / (res - 1);
            var hits = new RaycastHit[16];
            int lowered = 0;
            float RoadTop(Vector2 p, float from)
            {
                int n = Physics.RaycastNonAlloc(new Vector3(p.x, from + 3f, p.y), Vector3.down, hits, 4.5f, ~0, QueryTriggerInteraction.Ignore);
                float roadY = float.MinValue;
                for (int i = 0; i < n; i++)
                    if (hits[i].collider.name.StartsWith("Roads_") && hits[i].normal.y > 0.6f) roadY = Mathf.Max(roadY, hits[i].point.y);
                return roadY;
            }
            void Lower(int z, int x, float y)
            {
                float t = (y - baseY) / sy;
                if (h[z, x] > t) { h[z, x] = t; lowered++; }
            }
            for (int pass = 0; pass < 2; pass++)
                for (int iz = 1; iz < res - 2; iz++)
                    for (int ix = 1; ix < res - 2; ix++)
                    {
                        var c = new Vector2(r.xMin + (ix + 0.5f) * cellX, r.yMin + (iz + 0.5f) * cellZ);
                        if (!NearNet(c)) continue;
                        float h00 = h[iz, ix], h10 = h[iz, ix + 1], h01 = h[iz + 1, ix], h11 = h[iz + 1, ix + 1];
                        for (int a = 0; a < 7; a++)
                            for (int b = 0; b < 7; b++)
                            {
                                float tx = 0.04f + 0.1533f * a, tz = 0.04f + 0.1533f * b;
                                float ty = Mathf.Lerp(Mathf.Lerp(h00, h10, tx), Mathf.Lerp(h01, h11, tx), tz) * sy + baseY;
                                var p = new Vector2(r.xMin + (ix + tx) * cellX, r.yMin + (iz + tz) * cellZ);
                                float roadY = RoadTop(p, ty);
                                if (roadY == float.MinValue || ty <= roadY - 0.025f || ty > roadY + 1.2f) continue;
                                float target = roadY - 0.06f;
                                Lower(iz, ix, target); Lower(iz, ix + 1, target); Lower(iz + 1, ix, target); Lower(iz + 1, ix + 1, target);
                                h00 = h[iz, ix]; h10 = h[iz, ix + 1]; h01 = h[iz + 1, ix]; h11 = h[iz + 1, ix + 1];
                            }
                    }
            data.SetHeights(0, 0, h);
            terrain.Flush();
            Physics.SyncTransforms();
            Debug.Log($"[Night Shift] Terrain settled under roads: {lowered} heightmap vertices lowered below the finished surface.");
        }
    }
}
