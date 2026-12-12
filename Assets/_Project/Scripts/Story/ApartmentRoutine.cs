using System.Collections;
using NightShift.Audio;
using NightShift.Core;
using NightShift.Interaction;
using NightShift.SaveSystem;
using NightShift.UI;
using UnityEngine;

namespace NightShift.Story
{
    /// <summary>
    /// The flat as a place you live in: light switches stay how you left them (saved), keys and wallet go into
    /// the bowl when you come home, and after a shift the flat is sometimes not quite how you left it
    /// (door unlocked, every light on, doors open) - driven by tonight's DailyChanges.
    /// </summary>
    public class ApartmentRoutine : MonoBehaviour
    {
        public static ApartmentRoutine Instance { get; private set; }

        private LightSwitch[] switches;
        private BelongingPickup[] pickups;
        private float nextSync;

        public bool AnyLightOn
        {
            get
            {
                if (switches == null) return false;
                foreach (var s in switches) if (s != null && s.IsOn) return true;
                return false;
            }
        }

        private void Awake() => Instance = this;

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            SceneDoor.Leaving -= OnLeaving;
            Routine.AnyApartmentLightOn = null;
        }

        private void Start()
        {
            switches = FindObjectsByType<LightSwitch>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            pickups = FindObjectsByType<BelongingPickup>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            Routine.AnyApartmentLightOn = () => AnyLightOn;
            SceneDoor.Leaving += OnLeaving;

            // lights exactly as you left them
            var off = SaveManager.Data.lightsOff;
            foreach (var s in switches) if (s != null) s.SetOn(!off.Contains(s.name));

            if (SpawnPoint.Arrived == "FromVillage") StartCoroutine(ComingHome());
        }

        private void Update()
        {
            if (Time.time < nextSync || switches == null) return;
            nextSync = Time.time + 0.5f;
            var off = SaveManager.Data.lightsOff;
            off.Clear();
            foreach (var s in switches) if (s != null && !s.IsOn) off.Add(s.name);
        }

        private void RefreshPickups() { foreach (var p in pickups) if (p != null) p.Refresh(); }

        private void OnLeaving(SceneDoor door)
        {
            int n = Belongings.Night;
            if (AnyLightOn) SaveManager.SetFlag($"left_lights_d{n}"); else SaveManager.ClearFlag($"left_lights_d{n}");
            SaveManager.SetFlag($"left_home_d{n}");
            if (!Routine.ClockedIn) SaveManager.SetFlag($"locked_d{n}");
        }

        private IEnumerator ComingHome()
        {
            yield return null;
            int n = Belongings.Night;
            bool fromShift = Routine.ClockedOut;

            // habit: keys and wallet into the bowl by the door
            bool hadKeys = Belongings.Has(Belongings.Keys);
            if (hadKeys)
            {
                Belongings.Leave(Belongings.Keys);
                Belongings.Leave(Belongings.Wallet);
                RefreshPickups();
                SFX.Play2D(ProceduralAudio.Keys(), 0.45f);
            }

            if (fromShift && !SaveManager.HasFlag($"return_changes_d{n}"))
            {
                SaveManager.SetFlag($"return_changes_d{n}");
                bool anything = false;
                if (DailyChanges.IsActive("door_unlocked"))
                {
                    yield return new WaitForSeconds(0.6f);
                    HUD.Notify("The key turns too easily. The door wasn't locked. You locked it. Twice. You always do.");
                    SFX.Play2D(ProceduralAudio.DoorCreak(), 0.3f);
                    NightShift.Horror.Fear.Add(0.15f);
                    anything = true;
                }
                if (DailyChanges.IsActive("lights_on_return"))
                {
                    foreach (var s in switches) if (s != null) s.SetOn(true);
                    SFX.Play2D(ProceduralAudio.Click(), 0.5f);
                    yield return new WaitForSeconds(0.8f);
                    HUD.Notify(SaveManager.HasFlag($"left_lights_d{n}") ? "Every light in the flat is on. You only left one on." : "Every light in the flat is on. You switched them off. You checked.");
                    NightShift.Horror.Fear.Add(0.15f);
                    anything = true;
                }
                if (DailyChanges.IsActive("doors_open"))
                {
                    foreach (var d in FindObjectsByType<Door>(FindObjectsSortMode.None))
                        if (d.name == "BathDoor" || d.name == "RoomDoor") d.SetOpen(true);
                    yield return new WaitForSeconds(1.5f);
                    HUD.Notify("The bathroom door is open. You never leave it open. The mould.");
                    anything = true;
                }
                if (!anything && hadKeys) HUD.Notify("You drop your keys and wallet in the bowl by the door. Home.");
            }
            else if (hadKeys) HUD.Notify("You drop your keys in the bowl by the door.");
        }
    }
}
