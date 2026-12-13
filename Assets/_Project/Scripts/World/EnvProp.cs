using System.Collections.Generic;
using UnityEngine;

namespace NightShift.World
{
    /// <summary>
    /// Marks an instance of a Blender-built environment asset (see BlenderSource/EnvironmentAssets). Holds the asset
    /// id and gives access to its movable parts (doors, drawers, lids).
    /// </summary>
    public class EnvProp : MonoBehaviour
    {
        public string id;
        /// <summary>Size W x H x D in metres as built in Blender (Unity axes).</summary>
        public Vector3 size;
        public bool wallMounted;
        public bool ceilingMounted;

        Dictionary<string, EnvPart> parts;

        public EnvPart Part(string partName)
        {
            if (parts == null)
            {
                parts = new Dictionary<string, EnvPart>();
                foreach (var p in GetComponentsInChildren<EnvPart>(true)) parts[p.partName] = p;
            }
            return parts.TryGetValue(partName, out var e) ? e : null;
        }

        public IEnumerable<EnvPart> Parts => GetComponentsInChildren<EnvPart>(true);
    }
}
