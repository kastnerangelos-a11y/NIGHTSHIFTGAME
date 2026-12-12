using UnityEngine;
using static NightShift.EditorTools.BuildKit;

namespace NightShift.EditorTools.Village
{
    public static partial class VillageBuilder
    {
        /// <summary>
        /// The player's scooter (Blender: BlenderSource/props/Scooter.blend), parked by the front door. Builds the
        /// pivot hierarchy the ride controller animates: Lean (roll) → Steer (rake axis, carries the front wheel)
        /// and WheelR. Pivots match build_props.py (Unity holder space).
        /// </summary>
        private static GameObject BuildScooter(Transform parent, Vector3 pos, Quaternion rot)
        {
            var holder = PropAssets.Place("Scooter", parent, Vector3.zero, null, false);
            if (holder == null) { Debug.LogWarning("[Night Shift] Scooter.fbx missing - run build_props.py scooter + PropAssets.Build"); return null; }
            holder.name = "PlayerScooter";
            holder.transform.SetPositionAndRotation(pos, rot);
            var model = holder.transform.GetChild(0);

            var lean = new GameObject("Lean").transform;
            lean.SetParent(holder.transform, false);
            model.SetParent(lean, true);

            Transform Find(string n)
            {
                foreach (var t in model.GetComponentsInChildren<Transform>(true)) if (t.name == n) return t;
                return null;
            }
            Transform Pivot(string name, Transform under, Vector3 local, Quaternion localRot)
            {
                var p = new GameObject(name).transform;
                p.SetParent(under, false);
                p.localPosition = local; p.localRotation = localRot;
                return p;
            }

            var top = new Vector3(0, 1.04f, 0.5f);
            var bottom = new Vector3(0, 0.24f, 0.856f);
            var steer = Pivot("SteerPivot", lean, top, Quaternion.FromToRotation(Vector3.up, (top - bottom).normalized));
            var wheelF = Pivot("WheelFPivot", lean, new Vector3(0, 0.24f, 0.66f), Quaternion.identity);
            var wheelR = Pivot("WheelRPivot", lean, new Vector3(0, 0.24f, -0.60f), Quaternion.identity);
            Find("Scooter_Steer")?.SetParent(steer, true);
            Find("Scooter_WheelF")?.SetParent(wheelF, true);
            Find("Scooter_WheelR")?.SetParent(wheelR, true);
            wheelF.SetParent(steer, true);      // the front wheel turns with the bars

            // headlight on the handlebar cowl (turns with the steering), tail glow
            var hl = new GameObject("Headlight").AddComponent<Light>();
            hl.transform.SetParent(steer, false);
            hl.transform.position = holder.transform.TransformPoint(new Vector3(0, 1.04f, 0.63f));
            hl.transform.rotation = holder.transform.rotation * Quaternion.Euler(9f, 0, 0);
            hl.type = LightType.Spot; hl.spotAngle = 62f; hl.innerSpotAngle = 30f; hl.range = 28f; hl.intensity = 2.4f;
            hl.color = new Color(1f, 0.93f, 0.8f); hl.shadows = LightShadows.Hard;
            var tail = new GameObject("TailGlow").AddComponent<Light>();
            tail.transform.SetParent(lean, false);
            tail.transform.localPosition = new Vector3(0, 0.62f, -0.88f);
            tail.type = LightType.Point; tail.range = 1.6f; tail.intensity = 0.6f; tail.color = new Color(1f, 0.1f, 0.05f); tail.shadows = LightShadows.None;

            var col = holder.AddComponent<BoxCollider>();
            col.center = new Vector3(0, 0.6f, 0.03f); col.size = new Vector3(0.55f, 1.15f, 1.85f);
            var ride = holder.AddComponent<NightShift.World.ScooterRide>();
            Set(ride, "lean", lean); Set(ride, "steer", steer); Set(ride, "wheelF", wheelF); Set(ride, "wheelR", wheelR);
            Set(ride, "headlight", hl);

            // Spots the scooter can be put back on if it ever gets stuck: every ~6 m along each street, in the
            // right-hand lane, well inside the carriageway.
            var spots = new System.Collections.Generic.List<Vector3>(); var yaws = new System.Collections.Generic.List<float>();
            foreach (var rw in roadNet)
            {
                if (rw.rank < 2 || !rw.Paved || rw.h == null) continue;
                for (int k = 1; k + 1 < rw.pts.Count; k += 3)
                {
                    if (rw.dead[k] || rw.dead[k - 1] || rw.halfAt[k] < 1.6f) continue;
                    Vector2 dir = (rw.pts[k + 1] - rw.pts[k - 1]).normalized;
                    Vector2 p = rw.pts[k] + new Vector2(dir.y, -dir.x) * (rw.halfAt[k] >= 2.3f ? rw.halfAt[k] * 0.42f : 0f);
                    if (Fields(p).paved > -0.8f) continue;
                    spots.Add(new Vector3(p.x, SurfaceTop(p), p.y)); yaws.Add(Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg);
                }
            }
            Set(ride, "recoveryPoints", spots.ToArray()); Set(ride, "recoveryYaws", yaws.ToArray());
            Debug.Log($"[Night Shift] Scooter: {spots.Count} recovery spots baked along the streets.");
            return holder;
        }
    }
}
