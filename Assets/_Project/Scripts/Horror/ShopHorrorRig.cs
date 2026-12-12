using System.Collections.Generic;
using NightShift.Shift;
using UnityEngine;

namespace NightShift.Horror
{
    /// <summary>
    /// References the horror director needs inside the Rigiblick shop, wired by the village builder:
    /// which lights and glowing surfaces go dark in a power cut, the entrance door, the chained exit.
    /// All named points are in the shop's local frame (+Z toward Luzernerstrasse, footprint x -8..8, z -18..-7).
    /// </summary>
    public class ShopHorrorRig : MonoBehaviour
    {
        public static ShopHorrorRig Instance { get; private set; }

        [SerializeField] private Transform shop;
        [SerializeField] private Light[] powerLights;
        [SerializeField] private Renderer[] emissives;
        [SerializeField] private AutoDoor door;
        [SerializeField] private Transform exitDoor;

        public Transform Shop => shop;
        public AutoDoor Door => door;
        public Vector3 ExitDoorInside => exitDoor ? exitDoor.position : W(new Vector3(-6.6f, 1.05f, -17.85f));
        public Vector3 ExitDoorOutside => W(new Vector3(-6.6f, 1.2f, -18.6f));

        public bool PowerOn { get; private set; } = true;
        private readonly Dictionary<Light, bool> saved = new Dictionary<Light, bool>();
        private MaterialPropertyBlock dark;

        private void Awake() { Instance = this; }
        private void OnDestroy() { if (Instance == this) Instance = null; }

        public Vector3 W(Vector3 local) => shop.TransformPoint(local);
        public Vector3 L(Vector3 world) => shop.InverseTransformPoint(world);
        public Quaternion Rot(float localYaw) => shop.rotation * Quaternion.Euler(0, localYaw, 0);

        public bool InStorage(Vector3 world)
        {
            var l = L(world);   // stockroom: x -8..-0.5 behind the partition, plus the L behind the corridor up to the WC wall
            return l.z > -18f && ((l.x > -8f && l.x < -0.5f && l.z < -14.15f) || (l.x >= -0.5f && l.x < 1.62f && l.z < -15.69f));
        }
        public bool InShop(Vector3 world) { var l = L(world); return l.x > -8f && l.x < 8f && l.z > -18f && l.z < -6.9f; }

        /// <summary>Cuts or restores mains power: shop lights and their glowing panels. CCTV and the exit sign are on the UPS.</summary>
        public void SetPower(bool on)
        {
            if (on == PowerOn) return;
            PowerOn = on;
            if (dark == null) { dark = new MaterialPropertyBlock(); dark.SetColor("_EmissionColor", Color.black); }
            foreach (var l in powerLights)
            {
                if (!l) continue;
                if (!on) { saved[l] = l.enabled; l.enabled = false; }
                else l.enabled = !saved.TryGetValue(l, out var was) || was;
            }
            foreach (var r in emissives)
                if (r) r.SetPropertyBlock(on ? new MaterialPropertyBlock() : dark);
        }
    }
}
