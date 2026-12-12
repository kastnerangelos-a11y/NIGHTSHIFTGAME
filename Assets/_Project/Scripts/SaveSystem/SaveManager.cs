using System;
using System.Collections.Generic;
using System.IO;
using NightShift.Core;
using UnityEngine;

namespace NightShift.SaveSystem
{
    [Serializable]
    public class SaveData
    {
        public int version = 1;
        public int day = 1;
        public float minutes = 18 * 60 + 30;
        public float hunger = 45f;
        public List<string> storyFlags = new List<string>();
        public List<string> completedTasks = new List<string>();
        public string savedAtUtc;
        // where the player was (for Continue)
        public string scene = "Apartment";
        public float px, py, pz, yaw;
        public bool hasPosition;
        // phone: every delivered message / sent reply, in order
        public List<PhoneLogEntry> phoneLog = new List<PhoneLogEntry>();
        // apartment light switches that are OFF (by object name); everything else is on
        public List<string> lightsOff = new List<string>();
        // journal: discovered entry ids, in discovery order
        public List<string> journal = new List<string>();
        // story counters (trust etc.): "name=value"
        public List<string> counters = new List<string>();
    }

    [Serializable]
    public class PhoneLogEntry
    {
        public string id;          // message id (replies: "<id>#r<n>")
        public string contact;
        public string text;
        public bool fromMe;
        public bool read;
        public int day;            // night number (0 = before the game started)
        public int dayMinute;      // see StoryClock.DayMinute
        public string stamp;       // fixed time label for history entries
    }

    /// <summary>
    /// JSON save in Application.persistentDataPath/save.json. Settings live in PlayerPrefs separately.
    /// Story flags are free-form strings ("read_note_landlord", "night2_knock_heard").
    /// </summary>
    public static class SaveManager
    {
        private static SaveData data = new SaveData();
        // Automated test runs use their own file so they never touch the player's save.
        private static readonly bool testRun = Environment.CommandLine.Contains("-nsSmokeTest") || Environment.CommandLine.Contains("-nsWorldTest");
        private static string PathOnDisk => SlotPath(Slot);

        /// <summary>Active save slot (0..SlotCount-1). Slot 0 is the original save.json.</summary>
        public const int SlotCount = 3;
        public static int Slot
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt("save.slot", 0), 0, SlotCount - 1);
            set => PlayerPrefs.SetInt("save.slot", Mathf.Clamp(value, 0, SlotCount - 1));
        }
        private static string SlotBase(int slot) => testRun ? "save_smoketest" + (slot == 0 ? "" : "_" + slot) : slot == 0 ? "save" : "save" + (slot + 1);
        public static string SlotPath(int slot) => Path.Combine(Application.persistentDataPath, SlotBase(slot) + ".json");
        private static string ChapterPath(int slot, int night) => Path.Combine(Application.persistentDataPath, $"{SlotBase(slot)}_night{night}.json");

        public static SaveData PeekSlot(int slot)
        {
            var p = SlotPath(slot);
            if (!File.Exists(p)) return null;
            try { return JsonUtility.FromJson<SaveData>(File.ReadAllText(p)); } catch { return null; }
        }

        public static void DeleteSlot(int slot)
        {
            if (File.Exists(SlotPath(slot))) File.Delete(SlotPath(slot));
            for (int n = 1; n <= 5; n++) if (File.Exists(ChapterPath(slot, n))) File.Delete(ChapterPath(slot, n));
            if (slot == Slot) data = new SaveData();
        }

        // ---------------------------------------------------------------- chapters (replay a night)

        /// <summary>Snapshot of the state at the start of a night (taken on waking at 18:00). Replaying the night
        /// restores exactly this: nothing from later nights carries back, nothing is duplicated.</summary>
        public static void SaveChapterCheckpoint(int night)
        {
            try
            {
                var snap = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(data));
                snap.day = night; snap.minutes = 18 * 60; snap.hasPosition = false; snap.scene = "Apartment";
                File.WriteAllText(ChapterPath(Slot, night), JsonUtility.ToJson(snap, true));
                UnlockChapter(night);
            }
            catch (Exception e) { Debug.LogError($"[Save] Chapter checkpoint failed: {e.Message}"); }
        }

        public static bool HasChapter(int night) => File.Exists(ChapterPath(Slot, night));

        /// <summary>Main menu chapter select: loads the night's checkpoint into the active slot. Returns the scene.</summary>
        public static string BeginChapter(int night)
        {
            var p = ChapterPath(Slot, night);
            if (!File.Exists(p)) return null;
            try
            {
                data = JsonUtility.FromJson<SaveData>(File.ReadAllText(p)) ?? new SaveData();
                data.day = night; data.minutes = 18 * 60; data.hasPosition = false;
                SessionId++;
                RestorePositionPending = false;
                ChapterReplay = night;
                // later checkpoints in this slot stay (replaying never deletes progress you made)
                File.WriteAllText(PathOnDisk, JsonUtility.ToJson(data, true));
                return "Apartment";
            }
            catch (Exception e) { Debug.LogError($"[Save] Chapter load failed: {e.Message}"); return null; }
        }

        /// <summary>Set for one scene load when a chapter was started from chapter select (shows its card).</summary>
        public static int ChapterReplay;

        // unlocks across all slots (menu extras)
        public static void UnlockChapter(int night) { if (night > HighestChapter) PlayerPrefs.SetInt("unlock.chapter", night); }
        public static int HighestChapter => PlayerPrefs.GetInt("unlock.chapter", 0);
        public static void MarkEnding(string id) { PlayerPrefs.SetInt("ending." + id, 1); PlayerPrefs.Save(); }
        public static bool EndingSeen(string id) => PlayerPrefs.GetInt("ending." + id, 0) == 1;

        public static SaveData Data => data;
        public static bool HasSave => File.Exists(PathOnDisk);

        /// <summary>Set by the main menu's Continue: the next scene puts the player back where they saved.</summary>
        public static bool RestorePositionPending;

        /// <summary>Reads the save file without applying it to a scene (main menu: Continue label + target scene).</summary>
        public static SaveData Peek()
        {
            if (!HasSave) return null;
            try { return JsonUtility.FromJson<SaveData>(File.ReadAllText(PathOnDisk)); }
            catch { return null; }
        }

        public static void SetFlag(string flag) { if (!data.storyFlags.Contains(flag)) data.storyFlags.Add(flag); }
        public static bool HasFlag(string flag) => data.storyFlags.Contains(flag);
        public static void ClearFlag(string flag) => data.storyFlags.Remove(flag);
        public static void CompleteTask(string id) { if (!data.completedTasks.Contains(id)) data.completedTasks.Add(id); }

        /// <summary>Integer story counter (trust, evidence count ...). 0 if never set.</summary>
        public static int GetCounter(string name)
        {
            if (data.counters == null) data.counters = new List<string>();
            string prefix = name + "=";
            foreach (var c in data.counters) if (c.StartsWith(prefix) && int.TryParse(c.Substring(prefix.Length), out int v)) return v;
            return 0;
        }

        public static void SetCounter(string name, int value)
        {
            if (data.counters == null) data.counters = new List<string>();
            string prefix = name + "=";
            data.counters.RemoveAll(c => c.StartsWith(prefix));
            data.counters.Add(prefix + value);
        }

        public static int AddCounter(string name, int delta) { int v = GetCounter(name) + delta; SetCounter(name, v); return v; }

        public static void Save()
        {
            if (GameClock.Instance != null) { data.day = GameClock.Instance.Day; data.minutes = GameClock.Instance.Minutes; }
            if (PlayerNeeds.Instance != null) data.hunger = PlayerNeeds.Instance.Hunger;
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            var player = UnityEngine.Object.FindFirstObjectByType<Player.FirstPersonController>();
            if (player != null && scene != "MainMenu")
            {
                data.scene = scene;
                var p = player.transform.position;
                data.px = p.x; data.py = p.y; data.pz = p.z; data.yaw = player.transform.eulerAngles.y;
                data.hasPosition = true;
            }
            data.savedAtUtc = DateTime.UtcNow.ToString("o");
            try
            {
                // Write to a temp file first so a crash mid-write can't corrupt the save.
                string tmp = PathOnDisk + ".tmp";
                File.WriteAllText(tmp, JsonUtility.ToJson(data, true));
                if (File.Exists(PathOnDisk)) File.Delete(PathOnDisk);
                File.Move(tmp, PathOnDisk);
            }
            catch (Exception e) { Debug.LogError($"[Save] Failed: {e.Message}"); }
        }

        public static bool Load()
        {
            if (!HasSave) return false;
            try
            {
                data = JsonUtility.FromJson<SaveData>(File.ReadAllText(PathOnDisk)) ?? new SaveData();
                GameClock.Instance?.Load(data.day, data.minutes);
                PlayerNeeds.Instance?.Load(data.hunger);
                return true;
            }
            catch (Exception e) { Debug.LogError($"[Save] Load failed: {e.Message}"); data = new SaveData(); return false; }
        }

        public static void DeleteSave() { data = new SaveData(); if (HasSave) File.Delete(PathOnDisk); }

        /// <summary>Bumped whenever a new game starts or a save is continued from the menu, so per-night
        /// session caches (shift tasks, horror events, customers) know to start over.</summary>
        public static int SessionId { get; private set; }

        public static void StartNewGame()
        {
            DeleteSlot(Slot);
            data = new SaveData();
            RestorePositionPending = false;
            ChapterReplay = 0;
            SessionId++;
        }

        /// <summary>Main menu Continue: returns the scene to load.</summary>
        public static string BeginContinue()
        {
            var d = Peek();
            RestorePositionPending = d != null && d.hasPosition;
            SessionId++;
            return d != null && !string.IsNullOrEmpty(d.scene) ? d.scene : "Apartment";
        }
    }
}
