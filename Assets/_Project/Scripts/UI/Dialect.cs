using System.Collections.Generic;

namespace NightShift.UI
{
    /// <summary>
    /// English translations for the spoken Swiss German lines. The voices stay in dialect (that is who these people
    /// are); the subtitle shows the dialect line and, below it, the English meaning. Unknown lines show as they are.
    /// </summary>
    public static class Dialect
    {
        private static readonly Dictionary<string, string> En = new Dictionary<string, string>
        {
            // greetings / small talk
            { "Hoi.", "Hi." }, { "Grüezi.", "Good evening." }, { "N'Abig.", "Evening." }, { "Morge.", "Morning." },
            { "Morge... oder no Nacht?", "Morning... or still night?" },
            { "Merci, ciao.", "Thanks, bye." }, { "Merci, ade.", "Thanks, bye." }, { "Schöni Nacht no.", "Have a good night." },
            { "Schöne Abig no.", "Have a nice evening." }, { "Merci, schöne Tag dänn.", "Thanks, have a nice day then." },
            { "Merci. Guet Nacht, gäll.", "Thanks. Good night, okay?" }, { "Ade. Passed Sie uf sich uf.", "Goodbye. Take care of yourself." },
            // impatience
            { "Hallo? Isch öpper da?", "Hello? Is anyone there?" }, { "Sorry... isch öpper da?", "Sorry... is anyone there?" },
            { "Hallo-o? Ich ha nöd ewig Zyt.", "Hello-o? I don't have all day." }, { "Jungs, ich warte.", "Young man, I'm waiting." },
            { "Entschuldigung?", "Excuse me?" }, { "Hallo?", "Hello?" },
            { "Denn halt nöd.", "Fine, then not." }, { "Okay. Denn nöd.", "Okay. Never mind." }, { "Unglaublich. Ich zahl morn.", "Unbelievable. I'll pay tomorrow." },
            { "So öppis.", "Well I never." }, { "Ich ha kei Zyt für das.", "I don't have time for this." }, { "Denn halt bim Coop.", "Then I'll go to the Coop." },
            // requests
            { "Säule zwei, bitte. Und d'Cervelats.", "Pump two, please. And the cervelats." },
            { "Mini Zigarette, bitte. Die blaue. Sie wüssed scho.", "My cigarettes, please. The blue ones. You know." },
            { "Säule eis. Und en Kafi, bitte. Ganz en grosse.", "Pump one. And a coffee, please. A really big one." },
            { "Isch de Anzeiger scho do?", "Is the Anzeiger in yet?" },
            // the man in the green raincoat
            { "Händ Sie das Meitli gseh? Uf em Zettel.", "Have you seen the girl? On the flyer." },
            { "Sie sött nöd elei laufe. Nöd uf dere Strass.", "She shouldn't walk alone. Not on this road." },
            // the man who knows you
            { "Grüezi. Sie sind doch vo de Kleinmatt, oder?", "Good evening. You're from Kleinmatt, aren't you?" },
            { "En Kafi, bitte. ... Händ Sie Ihri Schlüssel hüt gfunde? Im Chüelschrank wärded s' so chalt.", "A coffee, please. ... Did you find your keys today? They get so cold in the fridge." },
            { "En Kafi. ... Sie sötted Ihri Schlüssel nöd eifach so umeligge laa.", "A coffee. ... You shouldn't leave your keys lying around like that." },
            { "En Kafi, bitte. ... Ihri Jagge isch hüt nass gsi, gäll? Es hät dä ganz Tag nöd grägnet.", "A coffee, please. ... Your jacket was wet today, wasn't it? It didn't rain all day." },
            { "En Kafi. ... Schöns Foti händ Sie. Uf em Rigi, gäll? Dä Bueb näbe Ihne lachet so schön.", "A coffee. ... Lovely photo you have. On the Rigi, isn't it? The boy next to you has such a nice laugh." },
            { "En Kafi, bitte. ... Sie laufed jede Abig am Viertel vor zähni d'Luzernerstrass ab. Immer uf de glich Siite.", "A coffee, please. ... Every evening at a quarter to ten you walk down Luzernerstrasse. Always on the same side." },
            { "Bis spöter. Ich wart dänn dihei.", "See you later. I'll wait at home." },
            { "Bis morn. Ich weiss ja, wänn Sie Fiirabig händ.", "See you tomorrow. I know when you finish." },
            { "Ich ha Zyt.", "I have time." }, { "Mir gsehnd üs.", "We'll see each other." },
            // knocking at the emergency exit
            { "Hallo...?", "Hello...?" }, { "Machsch bitte uf? Es isch so chalt dusse.", "Will you open, please? It's so cold outside." },
            { "Ich weiss, dass du do bisch. Ich ha di gseh.", "I know you're there. I saw you." }, { "Bitte. Nur churz.", "Please. Just for a moment." },
            { "Wieso machsch nöd uf?", "Why won't you open?" }, { "Du hesch mi gseh.", "You saw me." },
            // radio
            { "Radio Rigi. D Nachrichte, am vieri.", "Radio Rigi. The news, at four." },
            { "D Kantonspolizei Schwyz suecht e nüünzähjährigi Frau us Merlischache.", "Schwyz cantonal police are looking for a nineteen-year-old woman from Merlischachen." },
            { "Sie isch i de Nacht uf hüt, de achti Dezämber, zletscht bi de Tankstell Rigiblick gseh worde.", "She was last seen during the night to today, the eighth of December, at the Rigiblick petrol station." },
            { "Sie treit en graue Hoodie und isch möglicherwiis barfuess unterwägs.", "She is wearing a grey hoodie and may be barefoot." },
            { "Hiiwiis nimmt jede Polizeiposte entgege. ... S Wätter: Räge, bis am Morge.", "Any police station will take information. ... The weather: rain, until morning." },
        };

        public static string English(string line)
        {
            if (string.IsNullOrEmpty(line)) return null;
            return En.TryGetValue(line.Trim(), out var e) ? e : null;
        }

        /// <summary>Subtitles on/off (settings). Translations are part of the subtitle.</summary>
        public static bool SubtitlesOn = UnityEngine.PlayerPrefs.GetInt("settings.subtitles", 1) == 1;
    }
}
