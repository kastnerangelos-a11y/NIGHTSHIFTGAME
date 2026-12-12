namespace NightShift.Story
{
    /// <summary>The four endings (Docs/NarrativeDesign.md §9). Hints are shown in Extras before an ending is found.</summary>
    public class EndingInfo
    {
        public string id, title, summary, hint;

        public static readonly EndingInfo[] All =
        {
            new EndingInfo { id = "standard", title = "Same Time Next Year",
                summary = "You stayed at the till. Nothing happened. Every December you read the news from Merlischachen.",
                hint = "Stay at your post until the end of the last night." },
            new EndingInfo { id = "investigation", title = "The Six Minutes",
                summary = "You stayed, and you brought the proof. The case of Lea Imhof was reopened.",
                hint = "Stay at your post, and bring proof of what was hidden in 2019." },
            new EndingInfo { id = "alternative", title = "The Night Shift",
                summary = "You followed her to the lake. In the morning the till was open and the coffee was cold.",
                hint = "On the last night, open the back door." },
            new EndingInfo { id = "secret", title = "Cold Hands",
                summary = "You followed her, and someone was waiting on the pier who had waited seven years.",
                hint = "Open the back door, having listened to the old man and read every note she left." },
        };
    }
}
