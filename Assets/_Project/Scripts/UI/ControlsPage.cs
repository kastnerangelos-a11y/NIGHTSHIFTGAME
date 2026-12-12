using UnityEngine;

namespace NightShift.UI
{
    /// <summary>The key list shown on the title screen and in the pause menu. One place, so both always agree
    /// with what the game actually reads (FirstPersonController, PlayerInteractor, PhoneUI, ScooterRide, Door).</summary>
    public static class ControlsPage
    {
        public static readonly (string group, (string keys, string what)[] rows)[] Groups =
        {
            ("On foot", new[]
            {
                ("W A S D", "Walk"),
                ("Mouse", "Look around"),
                ("Left Shift", "Run (uses stamina)"),
                ("C  or  Left Ctrl", "Crouch"),
                ("E", "Use, talk, pick up, open"),
                ("G", "Put down what you are carrying"),
                ("E  (holding food)", "Eat or drink it"),
                ("L", "Lock or unlock the door you are looking at"),
            }),
            ("Phone and talking", new[]
            {
                ("Tab", "Take out or put away the phone"),
                ("Right click  or  Backspace", "Back on the phone"),
                ("E, Space or left click", "Next line"),
                ("1 - 4", "Choose an answer"),
            }),
            ("Scooter", new[]
            {
                ("E", "Get on, get off"),
                ("W / S", "Accelerate / brake and reverse"),
                ("A / D", "Steer"),
                ("Hold R", "Put the scooter back on the road"),
            }),
            ("Game", new[]
            {
                ("Esc", "Pause, back"),
                ("F11  or  Alt + Enter", "Fullscreen on or off"),
            }),
        };

        public static int RowCount { get { int n = 0; foreach (var g in Groups) n += g.rows.Length; return n; } }

        /// <summary>Fills a column with the key list.</summary>
        public static void Fill(Transform col, float width, TextAnchor align, int size = 19)
        {
            foreach (var (group, rows) in Groups)
            {
                UIKit.Spacer(col, 8);
                UIKit.Label(col, group.ToUpperInvariant(), size + 1, width, align, UIKit.Dim);
                foreach (var (keys, what) in rows)
                    UIKit.Label(col, $"<color=#e9dfbf>{keys}</color>   <color=#8a8c80>{what}</color>", size, width, align);
            }
        }
    }
}
