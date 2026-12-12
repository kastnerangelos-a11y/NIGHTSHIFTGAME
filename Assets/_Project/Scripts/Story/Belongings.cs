using NightShift.Core;
using NightShift.SaveSystem;

namespace NightShift.Story
{
    /// <summary>
    /// What the player carries and wears. Stored as save flags so it survives scene changes and Continue:
    /// carry_keys / carry_phone / carry_wallet, dressed_d{night}.
    /// Keys open the office at work and lock the flat; the phone is the clock, map and messages.
    /// </summary>
    public static class Belongings
    {
        public const string Keys = "keys", Phone = "phone", Wallet = "wallet";

        // Focused restructure: the phone is always in your pocket and you wake up dressed for work.
        // The only thing to pick up at home is the key ring (keys + wallet), from the bowl by the door.
        public static bool Has(string id) => id == Phone || SaveManager.HasFlag("carry_" + id);
        public static void Take(string id) { SaveManager.SetFlag("carry_" + id); if (id == Keys) SaveManager.SetFlag("carry_" + Wallet); }
        public static void Leave(string id) { if (id != Phone) SaveManager.ClearFlag("carry_" + id); }

        public static int Night => GameClock.Instance != null ? GameClock.Instance.Day : 1;
        public static bool Dressed => true;
        public static void SetDressed(bool on) { }

        /// <summary>
        /// Saves from before the daily-routine update have none of these flags: give them everything once so a
        /// shift in progress isn't blocked by a locked office. New games start with nothing in the pockets.
        /// </summary>
        public static void Migrate(bool loadedExistingSave)
        {
            if (SaveManager.HasFlag("life_v1")) return;
            SaveManager.SetFlag("life_v1");
            if (!loadedExistingSave) return;
            Take(Keys); Take(Phone); Take(Wallet); SetDressed(true);
        }
    }
}
