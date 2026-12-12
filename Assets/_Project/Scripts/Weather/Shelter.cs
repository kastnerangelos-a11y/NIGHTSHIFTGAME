using UnityEngine;

namespace NightShift.Weather
{
    /// <summary>
    /// Roof and room detection from the real geometry: is there something solid above a point, and how closed-in is it?
    /// Used by the soundscape (muffling, roof drumming) and the weather tests. Nothing here is tied to a particular
    /// building, so every roof the builders make counts automatically.
    /// </summary>
    public static class Shelter
    {
        /// <summary>Everything rain and weather rays treat as solid: all layers except NPCs (2), UI (5) and the CCTV-only layer (30).</summary>
        public const int SolidMask = ~((1 << 2) | (1 << 5) | (1 << 30));

        private static readonly RaycastHit[] hits = new RaycastHit[8];

        /// <summary>True if a solid surface is above p within maxHeight. Terrain trees and the map's boundary walls do not count as a roof.</summary>
        public static bool Covered(Vector3 p, out float roofY, float maxHeight = 40f)
        {
            roofY = 0f;
            int n = Physics.RaycastNonAlloc(p + Vector3.up * 0.05f, Vector3.up, hits, maxHeight, SolidMask, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue; bool any = false;
            for (int i = 0; i < n; i++)
            {
                var c = hits[i].collider;
                if (c is TerrainCollider || c.name == "WorldBound" || c.name == "LakeBlocker") continue;
                if (c.GetComponentInParent<Player.FirstPersonController>() != null) continue;
                if (hits[i].distance < best) { best = hits[i].distance; roofY = hits[i].point.y; any = true; }
            }
            return any;
        }

        public static bool Covered(Vector3 p) => Covered(p, out _);

        /// <summary>0 = open on all sides, 1 = walls all round: the share of 12 horizontal rays that hit something solid within range.</summary>
        public static float Enclosure(Vector3 p, float range = 9f)
        {
            int blocked = 0; const int rays = 12;
            for (int i = 0; i < rays; i++)
            {
                float a = i * Mathf.PI * 2f / rays + 0.13f;
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                int n = Physics.RaycastNonAlloc(p, dir, hits, range, SolidMask, QueryTriggerInteraction.Ignore);
                for (int k = 0; k < n; k++)
                {
                    var c = hits[k].collider;
                    if (c is TerrainCollider || c.GetComponentInParent<Player.FirstPersonController>() != null) continue;
                    blocked++; break;
                }
            }
            return (float)blocked / rays;
        }

        /// <summary>Indoors = roofed and walled in. Under the forecourt canopy this is false (roof, no walls).</summary>
        public static bool Indoors(Vector3 p) => Covered(p) && Enclosure(p) >= 0.75f;
    }
}
