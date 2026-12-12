using UnityEngine;

namespace NightShift.Shift
{
    /// <summary>Who comes in, when, what they buy and what they say (Swiss German, subtitled).</summary>
    public class CustomerProfile
    {
        public string name = "Customer";
        public int shiftMinute;            // minutes after 22:00
        public bool byCar;
        public Color carColor = new Color(0.3f, 0.32f, 0.35f);
        public int pump = 1;
        public float fuelLitres;
        public string[] basket = { };
        public bool paysCash;
        public string greeting = "Grüezi.";
        public string request = "";         // said after greeting, e.g. what they want from behind the counter
        public string nag = "Hallo? Isch öpper da?";
        public string farewell = "Merci, ade.";
        public string angry = "Denn halt nöd.";
        /// <summary>Dialogue played at the counter instead of greeting/request (DialogueContent id). Empty = none.</summary>
        public string conversation = "";
        public float patience = 95f;        // real seconds at the counter before walking out
        public int browseStops = 1;
        public float walkSpeed = 1.25f;

        // Look
        /// <summary>Blender character id (Resources/Characters/&lt;model&gt;). Empty = chosen from the name, see NpcBody.ModelFor.</summary>
        public string model = "";
        public Color jacket = new Color(0.2f, 0.22f, 0.25f), pants = new Color(0.15f, 0.15f, 0.17f), skin = new Color(0.86f, 0.7f, 0.6f), hair = new Color(0.2f, 0.15f, 0.1f);
        public float height = 1.76f;
        public bool hood, cap, beanie, glasses;
        public bool longHair, longCoat, slim, barefoot;
        public bool strange;               // the quiet ones. Phase 5 will do more with them.
    }
}
