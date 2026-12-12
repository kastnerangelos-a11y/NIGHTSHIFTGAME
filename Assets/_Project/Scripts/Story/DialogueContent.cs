using System.Collections.Generic;
using NightShift.SaveSystem;

namespace NightShift.Story
{
    /// <summary>
    /// All spoken conversations. Swiss German (central Swiss) as spoken, English as subtitle.
    /// Choices are short and in character (friendly / neutral / curt) and move trust, not the plot skeleton.
    /// See Docs/NarrativeDesign.md §7 and §10.
    /// </summary>
    public static class DialogueContent
    {
        private const string S = "Sandra", W = "Old man", WN = "Walter", K = "Frau Kälin", R = "Reto", G = "Goran", U = "Herr Ulrich", J = "Jasmin";

        private static bool F(string f) => SaveManager.HasFlag(f);
        private static int T(string who) => SaveManager.GetCounter(who + "_trust");
        private static string Walter => F("journal_p_walter") ? WN : W;

        private static Conversation Lines(string id, params (string who, string swiss, string english)[] lines)
        {
            var c = new Conversation(id).Node("start");
            foreach (var l in lines) c.Say(l.who, l.swiss, l.english, 0.3f);
            return c;
        }

        public static IEnumerable<Conversation> Build()
        {
            // ================================================================ NIGHT 1
            var c = new Conversation("sandra_n1");
            c.Node("start")
                .Say(S, "Ah, da bisch jo! Pünktlich, das gfallt mer.", "Ah, there you are! On time, I like that.")
                .Say(S, "Gopf, das Wätter hüt. Bisch pflotschnass?", "God, this weather. Are you soaked?")
                .Choice("\"A bit. It's fine.\"", "Es bitzeli. Es goht scho.", "A bit. It's fine.", "till", "friendly").Counter("sandra_trust", 1)
                .Choice("\"Yeah.\"", "Jo.", "Yeah.", "till")
                .Choice("\"Can we just get started?\"", "Chönd mer grad afange?", "Can we just get started?", "till_short", "closed").Counter("sandra_trust", -1);
            c.Node("till")
                .Say(S, "Dini erschti richtigi Nachtschicht, gäll? Kei Angst, znacht isch es ruhig.", "Your first proper night shift, right? Don't worry, nights are quiet.")
                .Say(S, "Kasse kännsch. Bar, Charte, Twint. D Zigis nur ab achtzäh, und denn wirklich luege.", "You know the till. Cash, card, Twint. Cigarettes only over eighteen, and actually check.")
                .Say(S, "D Kafimaschine bruucht um Mitternacht frischi Bohne. Und de Bode bim Ygang... bi däm Räge.", "The coffee machine needs fresh beans at midnight. And the floor by the entrance... in this rain.")
                .Say(S, "Und ganz wichtig.", "And this is important.", 0.8f)
                .Say(S, "D Hindertür bliibt zue. Immer. Das isch em Marco sini Regle.", "The back door stays shut. Always. That's Marco's rule.")
                .Choice("\"Why, actually?\"", "Wieso eigentli?", "Why, actually?", "why")
                .Choice("\"Got it.\"", "Alles klar.", "Got it.", "bye");
            c.Node("why")
                .Say(S, "Wäg em Alarm. Und...", "Because of the alarm. And...")
                .Say(S, "Ach, nüt. Alti Gschichte. Frog de Marco, wenn d wotsch.", "Oh, nothing. Old stories. Ask Marco if you want.", 1.2f)
                .Journal("q_backdoor").Then("bye");
            c.Node("till_short")
                .Say(S, "Jo, jo. Kasse kännsch. Kafi um Mitternacht, Bode bim Ygang.", "Sure, sure. You know the till. Coffee at midnight, floor by the entrance.")
                .Say(S, "D Hindertür bliibt zue. Das isch alles.", "The back door stays shut. That's all.")
                .Then("bye");
            c.Node("bye")
                .Say(S, "Ich han der es Zettali gschribe, liit bi de Kasse. Und iss öppis, gäll?", "I wrote you a little note, it's by the till. And eat something, okay?", 0f, () => T("sandra") >= 1)
                .Say(S, "D Notiz liit bi de Kasse. Tschüss zäme.", "The note's by the till. Bye then.", 0f, () => T("sandra") < 1)
                .Say(S, "Und wenn öppis isch... chasch mi aalüte. Ich schlof die Wuche eh nöd viel.", "And if anything comes up... you can call me. I don't sleep much this week anyway.")
                .Journal("p_sandra").Flag("handover_done_1");
            yield return c;

            c = new Conversation("walter_n1");
            c.Node("start")
                .Say(W, "Guete Abig.", "Good evening.")
                .Say(W, "En Kafi, bitte. Schwarz.", "A coffee, please. Black.", 0.6f)
                .Choice("\"Of course. Does you good in this weather.\"", "Gärn. Bi däm Wätter tuet das guet.", "Of course. Does you good in this weather.", "w2", "friendly").Counter("walter_trust", 1)
                .Choice("\"Four twenty.\"", "Vier Franke zwänzg.", "Four twenty.", "w2")
                .Choice("(Say nothing.)", null, null, "w2", "closed");
            c.Node("w2")
                .Say(W, "...", "...", 0.8f)
                .Say(W, "Sie wohned doch a de Kleinmatt. Im Zwöite.", "You live at Kleinmatt, don't you. Second floor.")
                .Say(W, "Mached Sie s Fänschter zue, wenn Sie gönd. De Räge chunnt sit Wuche vo de Siite.", "Close your window when you leave. The rain has been coming in sideways for weeks.")
                .Choice("\"Do we know each other?\"", "Kenned mir eus?", "Do we know each other?", "w3")
                .Choice("\"Thanks. I will.\"", "Merci. Mach ich.", "Thanks. I will.", "end", "friendly").Counter("walter_trust", 1)
                .Choice("\"That's none of your business.\"", "Das goht Sie nüt aa.", "That's none of your business.", "end", "closed").Counter("walter_trust", -1);
            c.Node("w3")
                .Say(W, "Ich gseh Sie mängisch. Vom Stägehuus us.", "I see you sometimes. From the stairwell.")
                .Then("end");
            c.Node("end")
                .Say(W, "Gueti Nacht. Passed Sie uf sich uf.", "Good night. Take care of yourself.", 0.5f)
                .Journal("p_raincoat");
            yield return c;

            c = new Conversation("kaelin_n1");
            c.Node("start")
                .Say(K, "Grüezi Liebs! Isch d Zitig scho do?", "Hello, dear! Is the paper in yet?")
                .Say(K, "Und zwöi Mailänderli, wie immer.", "And two Mailänderli, as always.")
                .Choice("\"They say more rain tomorrow.\"", "Morn sell s no meh rägne, säged s.", "They say more rain tomorrow.", "rain", "friendly").Counter("kaelin_trust", 1)
                .Choice("\"Here you go, Frau Kälin.\"", "Bitte schön, Frau Kälin.", "Here you go, Frau Kälin.", "end");
            c.Node("rain")
                .Say(K, "Jesses. Denn bliib ich dihei bi de Chatz und luege SRF.", "Goodness. Then I'll stay home with the cat and watch TV.")
                .Then("end");
            c.Node("end")
                .Say(K, "Sie sind e Liebi. Nöd so wie dä vom letschte Johr. Dä het nie gredt.", "You're a sweetheart. Not like the one last year. He never talked.")
                .Journal("p_kaelin");
            yield return c;

            c = new Conversation("reto_n1");
            c.Node("start")
                .Say(R, "Hoi. Es Red Bull und es Sandwich. Was halt no do isch.", "Hi. A Red Bull and a sandwich. Whatever's left.")
                .Say(R, "Zwänzg Minute Verspötig. En Baum uf de Gleis bi Küssnacht.", "Twenty minutes late. A tree on the tracks near Küssnacht.")
                .Choice("\"Long day?\"", "Lange Tag gsi?", "Long day?", "long", "friendly").Counter("reto_trust", 1)
                .Choice("(Just ring it up.)", null, null, "end");
            c.Node("long")
                .Say(R, "Im Dezember sind alli lang. Alli wänd hei, niemer wott warte.", "In December they're all long. Everyone wants to get home, nobody wants to wait.")
                .Then("end");
            c.Node("end")
                .Say(R, "Merci. Bis morn.", "Thanks. See you tomorrow.")
                .Journal("p_reto");
            yield return c;

            c = new Conversation("ulrich_n1");
            c.Node("start")
                .Say(U, "Zwöi Cervelat, es Kola, es Kaugummi. Wie immer.", "Two Cervelat, one cola, one chewing gum. As always.")
                .Say(U, "Hüt nöd, ich zahle bar.", "Not today, I'm paying cash.", 0f, () => true)
                .Then("end");
            c.Node("end").Say(U, "Merci. Ade.", "Thanks. Bye.");
            yield return c;

            // ================================================================ NIGHT 2
            c = new Conversation("sandra_n2");
            c.Node("start")
                .Say(S, "Hoi! Und? Hesch d Nacht guet überstande?", "Hi! So? Did you survive the night?")
                .Choice("\"The door chimed. Nobody was there.\"", "D Tür het gschället. Und niemer isch do gsi.", "The door chimed. And nobody was there.", "chime").Counter("sandra_trust", 1)
                .Choice("\"All quiet.\"", "Alles ruhig.", "All quiet.", "quiet");
            c.Node("chime")
                .Say(S, "...", "...", 0.6f)
                .Say(S, "De Sensor. Dä spinnt sit Johre. Ich säg s em Marco scho lang.", "The sensor. It's been acting up for years. I keep telling Marco.")
                .Say(S, "Hüt isch de Achti, weisch. Ich bi immer echli komisch am Achti.", "It's the eighth today, you know. I'm always a bit strange on the eighth.")
                .Journal("p_sandra_2").Then("bye");
            c.Node("quiet")
                .Say(S, "Guet. Guet so.", "Good. That's good.")
                .Then("bye");
            c.Node("bye")
                .Say(S, "Merci übrigens für d Harasse geschter. Hettsch nöd müesse.", "Thanks for doing the crates yesterday, by the way. You didn't have to.")
                .Choice("\"What crates?\"", "Wele Harasse?", "What crates?", "crates")
                .Choice("\"No problem.\"", "Kei Problem.", "No problem.", "end");
            c.Node("crates")
                .Say(S, "D Getränk im Lager. Die sind ufgstaplet gsi wie im Bilderbuech.", "The drinks in the storeroom. Stacked like a picture book.")
                .Say(S, "Bisch müed, Schatz. Trink en Kafi.", "You're tired, love. Have a coffee.", 0f, () => T("sandra") >= 2)
                .Say(S, "Bisch müed. Trink en Kafi.", "You're tired. Have a coffee.", 0f, () => T("sandra") < 2)
                .Then("end");
            c.Node("end").Say(S, "Bis morn. Tür zue, gäll.", "See you tomorrow. Door shut, okay.");
            yield return c;

            c = new Conversation("walter_n2");
            c.Node("start")
                .Say(Walter, "Guete Abig. En Kafi.", "Good evening. A coffee.")
                .Say(Walter, "...", "...", 1.0f)
                .Say(Walter, "Händ Sie Ihri Schlüssel gfunde hüt?", "Did you find your keys today?")
                .Say(Walter, "Si wärded so chalt im Chüehlschrank.", "They get so cold in the fridge.", 0.8f)
                .Choice("\"How do you know that?\"", "Wohär wüssed Sie das?", "How do you know that?", "how")
                .Choice("\"Have you been in my flat?\"", "Sind Sie i minere Wohnig gsi?", "Have you been in my flat?", "flat", "closed").Counter("walter_trust", -1)
                .Choice("\"...Yes. I found them.\"", "...Jo. Ich ha si gfunde.", "...Yes. I found them.", "found", "friendly").Counter("walter_trust", 1);
            c.Node("how")
                .Say(Walter, "Mer vergässed vill, znacht. Ich au.", "We forget a lot, at night. Me too.")
                .Then("end");
            c.Node("flat")
                .Say(Walter, "Ich bi en alte Maa. Ich gange nümme vill.", "I'm an old man. I don't go many places any more.")
                .Then("end");
            c.Node("found")
                .Say(Walter, "Guet. Das isch guet.", "Good. That's good.")
                .Then("end");
            c.Node("end")
                .Say(Walter, "Ich heisse Odermatt. Walter. Ich wohne obe, im Füfte.", "My name is Odermatt. Walter. I live upstairs, on the fifth floor.", 0f, () => T("walter") >= 1)
                .Say(Walter, "Gueti Nacht.", "Good night.", 0.4f)
                .OnEnter(() => { if (T("walter") >= 1) Journal.Discover("p_walter"); })
                .Journal("i_keys");
            yield return c;

            c = new Conversation("goran_n2");
            c.Node("start")
                .Say(G, "Morge, morge! Beck-Liferig. Wo wotsch es ha?", "Morning, morning! Bakery delivery. Where do you want it?")
                .Say(G, "Du bisch neu, oder? Ich kenn jedi Tankstell am See, aber di nöd.", "You're new, right? I know every petrol station on the lake, but not you.")
                .Choice("\"Since October.\"", "Sit Oktober.", "Since October.", "end", "friendly").Counter("goran_trust", 1)
                .Choice("\"Just leave it by the door.\"", "Stell s eifach bi de Tür ab.", "Just leave it by the door.", "end");
            c.Node("end")
                .Say(G, "Underschrift do, bitte. Ah nei, hesch jo scho underschribe.", "Signature here, please. Oh no wait, you've already signed.", 0.4f)
                .Journal("d_delivery");
            yield return c;

            // ================================================================ NIGHT 3
            c = new Conversation("reto_n3");
            c.Node("start")
                .Say(R, "Du scho wieder? Hesch nöd geschter gseit, du hörsch uf?", "You again? Didn't you say yesterday you were quitting?")
                .Choice("\"I never said that.\"", "Das han ich nie gseit.", "I never said that.", "never")
                .Choice("\"Changed my mind.\"", "Han s mer anders überleit.", "Changed my mind.", "end");
            c.Node("never")
                .Say(R, "Doch. Du bisch da hine bi de Tür gstande und häsch gseit, sie lös di nöd go.", "Yes you did. You were standing back there by the door and said she won't let you go.")
                .Say(R, "Egal. Ich bi au müed.", "Whatever. I'm tired too.", 0.8f)
                .Then("end");
            c.Node("end").Say(R, "Es Red Bull. Merci.", "A Red Bull. Thanks.");
            yield return c;

            c = new Conversation("walter_n3");
            c.Node("start")
                .Say(Walter, "Guete Abig.", "Good evening.")
                .Say(Walter, "Ich bi früener bi de SBB gsi. Stellwärter. Vierzg Johr.", "I used to work for the SBB. Signalman. Forty years.")
                .Say(Walter, "Mini Frau het immer gseit, ich ghör d Züg no im Schlof.", "My wife always said I could still hear the trains in my sleep.")
                .Choice("\"Is she still alive?\"", "Läbt sie no?", "Is she still alive?", "wife", "friendly").Counter("walter_trust", 1)
                .Choice("\"Coffee, as usual?\"", "En Kafi, wie immer?", "Coffee, as usual?", "girl");
            c.Node("wife")
                .Say(Walter, "Nei. Sit nüün Johr.", "No. Nine years now.", 0.8f)
                .Say(Walter, "Merci, dass Sie froged. Das macht niemer meh.", "Thank you for asking. Nobody does any more.")
                .Then("girl");
            c.Node("girl")
                .Say(Walter, "Es het do mol es Meitli gschaffet. Au znacht.", "A girl used to work here once. Nights too.", 1.0f)
                .Say(Walter, "Sie het au so chalti Händ gha.", "She had cold hands too.", 0.8f)
                .Choice("\"Lea? Lea Imhof?\"", "D Lea? D Lea Imhof?", "Lea? Lea Imhof?", "lea", "neutral", () => F("journal_p_lea"))
                .Choice("\"What happened to her?\"", "Was isch mit ere passiert?", "What happened to her?", "lea")
                .Choice("\"I should get back to work.\"", "Ich sött wieder schaffe.", "I should get back to work.", "end", "closed");
            c.Node("lea")
                .Say(Walter, "...", "...", 1.4f)
                .Say(Walter, "Das wüssed alli. Und niemer.", "Everybody knows that. And nobody does.")
                .Journal("q_raincoat").Then("end");
            c.Node("end").Say(Walter, "Gueti Nacht. Lönd Sie d Tür zue.", "Good night. Keep the door shut.", 0.5f);
            yield return c;

            c = new Conversation("sandra_n3");
            c.Node("start")
                .Say(S, "Hoi. Ich bi früe, ich weiss. Ich ha nöd chönne schlofe.", "Hi. I'm early, I know. I couldn't sleep.")
                .Say(S, "Und? Wie isch d Nacht gsi? Ehrlich.", "So? How was the night? Honestly.", 0.6f)
                .Choice("\"Pump 2 said HILF MIR.\"", "D Zapfsüüle zwöi het HILF MIR aazeigt.", "Pump two said HILF MIR. Help me.", "pump", "neutral", () => F("journal_i_pump"))
                .Choice("\"Strange. Tell me about Lea.\"", "Komisch. Verzell mer vo de Lea.", "Strange. Tell me about Lea.", "lea", "friendly", () => F("journal_p_lea")).Counter("sandra_trust", 1)
                .Choice("\"Fine.\"", "Guet.", "Fine.", "fine");
            c.Node("fine")
                .Say(S, "Lüg mi nöd aa. Du gsehsch us wie... wie sie alli usgseh händ.", "Don't lie to me. You look like... like they all looked.")
                .Then("others");
            c.Node("pump")
                .Say(S, "Jesses.", "Oh God.", 0.6f)
                .Then("others");
            c.Node("lea")
                .Say(S, "D Lea. Ich ha sie ygarbeitet. Es liebs Meitli, gschyd, het immer de See zeichnet.", "Lea. I trained her. A lovely girl, clever, always drawing the lake.")
                .Say(S, "Sie het nöd kündet. Gopf, sie het nöd kündet. Egal, was de Marco seit.", "She didn't resign. God, she did not resign. Whatever Marco says.")
                .Journal("q_resigned").Then("others");
            c.Node("others")
                .Say(S, "Es isch immer die Wuche. Immer di zwöiti Dezämberwuche.", "It's always this week. Always the second week of December.")
                .Say(S, "Zwöitusigeinezwänzg de Patrick. Nach drei Nächt uf und dervo. \"Es chlopfet a de Hindertür.\"", "Twenty twenty-one, Patrick. Gone after three nights. \"Someone knocks at the back door.\"")
                .Say(S, "Zwöiedrüezwänzg d Mirjam. Vier Nächt. \"D Zapfsüüle het um Hilf grüeft.\"", "Twenty twenty-three, Mirjam. Four nights. \"The pump asked for help.\"")
                .Say(S, "Und letscht Johr de Yusuf. Dä het alli füf Nächt gmacht. Und denn het er nüme gredt.", "And last year Yusuf. He did all five nights. And then he stopped talking.", 0.6f)
                .Choice("\"Why does Marco keep hiring for this week?\"", "Wieso stellt de Marco für die Wuche immer wieder öpper y?", "Why does Marco keep hiring someone for this week?", "marco")
                .Choice("\"Why do you sit in your car at night?\"", "Wieso hocksch du znacht im Auto?", "Why do you sit in your car at night?", "car", "neutral", () => F("journal_d_receipt"))
                .Choice("\"I'm not quitting.\"", "Ich hör nöd uf.", "I'm not quitting.", "stay", "friendly").Counter("sandra_trust", 1);
            c.Node("marco")
                .Say(S, "Will er öppis z verliere het. Frog en mol nach de Kamera hine.", "Because he has something to lose. Ask him about the back camera some time.")
                .Journal("q_backdoor").Then("end");
            c.Node("car")
                .Say(S, "...", "...", 1.2f)
                .Say(S, "Will ich s ihre schulde bin. Damit öpper do isch. Das mol.", "Because I owe it to her. So someone is there. This time.")
                .Counter("sandra_trust", 1).Then("end");
            c.Node("stay")
                .Say(S, "Ich weiss. Das het de Yusuf au gseit.", "I know. Yusuf said that too.")
                .Then("end");
            c.Node("end")
                .Say(S, "Gang hei, Schatz. Schlof. Und schliess dini Tür ab.", "Go home, love. Sleep. And lock your door.", 0f, () => T("sandra") >= 2)
                .Say(S, "Gang hei. Schlof echli.", "Go home. Get some sleep.", 0f, () => T("sandra") < 2)
                .Journal("p_sandra_2").Flag("sandra_talked_n3");
            yield return c;

            // ================================================================ NIGHT 4
            c = new Conversation("sandra_car_n4");
            c.Node("start")
                .Say(S, "Jesses! Hesch mi verschreckt.", "Jesus! You scared me.")
                .Say(S, "Ich bi chrank, gäll. Offiziell.", "I'm off sick, okay. Officially.", 0.6f)
                .Choice("\"I'm glad you're here.\"", "Ich bi froh, bisch do.", "I'm glad you're here.", "glad", "friendly").Counter("sandra_trust", 1)
                .Choice("\"You should go home.\"", "Du söttsch hei.", "You should go home.", "home");
            c.Node("glad")
                .Say(S, "Ich han der en Kafi gno. Zwee. Wie jedes Johr.", "I got you a coffee. Two. Like every year.")
                .Then("safe");
            c.Node("home")
                .Say(S, "Ich gange, wenn s halbi vieri isch. Nöd vorher.", "I'll go when it's half past three. Not before.")
                .Then("safe");
            c.Node("safe")
                .Say(S, "Lose. De Marco het öppis im Tresor. Sit zwöitusignünzäh.", "Listen. Marco keeps something in the safe. Since twenty nineteen.")
                .Say(S, "Er änderet nie Code. Er nimmt Sache, won er nöd cha vergässe.", "He never changes codes. He uses things he can't forget.", 0.6f)
                .Say(S, "Was het er nöd chönne vergässe, us säbere Nacht?", "What couldn't he forget, from that night?", 0.8f)
                .Flag("hint_safe").Then("end");
            c.Node("end").Say(S, "Gang ine. Ich bi do.", "Go inside. I'm here.");
            yield return c;

            c = new Conversation("ulrich_n4");
            c.Node("start")
                .Say(U, "Es Bier und es Päckli Zigarette. Wie immer.", "A beer and a pack of cigarettes. As always.")
                .Choice("\"You always buy Cervelat and cola.\"", "Sie chaufed doch immer Cervelat und Kola.", "You always buy Cervelat and cola.", "always")
                .Choice("(Ring it up.)", null, null, "end");
            c.Node("always")
                .Say(U, "Ich? Nie im Läbe. Ich rauch sit zwänzg Johr.", "Me? Never in my life. I've smoked for twenty years.")
                .Journal("i_clocks").Then("end");
            c.Node("end").Say(U, "Ade.", "Bye.");
            yield return c;

            // ================================================================ NIGHT 5
            c = new Conversation("jasmin_n5");
            c.Node("start")
                .Say(J, "Zapfsüüle zwöi. Bar.", "Pump two. Cash.")
                .Say(J, "...", "...", 1.0f)
                .Say(J, "Gönd Sie hüt nöd use. Bitte.", "Don't go outside tonight. Please.");
            yield return c;

            // ================================================================ regulars, short (no choices: you keep working)
            yield return Lines("kaelin_n2", (K, "Grüezi Liebs. D Zitig. Und hüt nur eis Mailänderli, ich mues uf d Linie luege.", "Hello dear. The paper. And only one Mailänderli today, I have to watch my figure."));
            yield return Lines("kaelin_n3", (K, "Isch das nöd komisch? Bi de Imhofs brennt wieder e Cherze im Fänschter.", "Isn't that strange? There's a candle in the Imhofs' window again."),
                                            (K, "Jedes Johr am Achte. Die arme Lüüt.", "Every year on the eighth. Those poor people."));
            yield return Lines("kaelin_n4", (K, "Sie gsehnd müed us, Liebs. Schlofed Sie eigentli?", "You look tired, dear. Do you actually sleep?"));
            yield return Lines("kaelin_n5", (K, "Hüt chauf ich zwöi Zitige. Eini für morn. Me weiss jo nie.", "Today I'm buying two papers. One for tomorrow. You never know."));
            yield return Lines("reto_n2", (R, "Hoi. Es Red Bull. Hüt sind mer pünktlich gsi, stell der vor.", "Hi. A Red Bull. We were on time today, imagine that."));
            yield return Lines("reto_n4", (R, "D Uhr am Perron z Merlischache isch stah blibe. Drü Uhr vierzäh. Scho de ganz Obig.", "The clock on the platform in Merlischachen has stopped. Three fourteen. All evening."));
            yield return Lines("ulrich_n2", (U, "Zwöi Cervelat, es Kola, es Kaugummi.", "Two Cervelat, one cola, one chewing gum."));
            yield return Lines("ulrich_n3", (U, "Zwöi Cervelat, es Kola, es Kaugummi. Wie immer.", "Two Cervelat, one cola, one chewing gum. As always."));
            yield return Lines("goran_n4", (G, "Morge! Hüt nur halb so vill Brot, d Beckerei het e Stromusfall gha. Um drü Uhr vierzäh, stell der vor.", "Morning! Only half the bread today, the bakery had a power cut. At three fourteen, imagine."));
            yield return Lines("lorry_n1", ("Lorry driver", "Säule eis, voll. Und Zigarette. Gits do no öppis Warms?", "Pump one, full. And cigarettes. Anything warm here?"));

            c = new Conversation("walter_pier");
            c.Node("start")
                .Say(WN, "Sie sind cho.", "You came.")
                .Say(WN, "Ich ha gwüsst, dass Sie chömed. Sie händ glost.", "I knew you would. You listened.", 0.8f)
                .Say(WN, "Am achte Dezämber zwöitusignünzäh, am drüü-zwänzg, bin ich do gstande. Grad do.", "On the eighth of December twenty nineteen, at three twenty, I stood here. Right here.", 1.0f)
                .Say(WN, "Es Meitli isch a mer verbi. Barfuess. Im Räge. Zum See abe.", "A girl walked past me. Barefoot. In the rain. Down to the lake.")
                .Say(WN, "Ich ha dänkt, sie isch betrunke. Ich bi heigange.", "I thought she was drunk. I went home.", 1.2f)
                .Choice("\"You saw Lea.\"", "Sie händ d Lea gseh.", "You saw Lea.", "saw")
                .Choice("\"Why were you in my flat?\"", "Wieso sind Sie i minere Wohnig gsi?", "Why were you in my flat?", "flat");
            c.Node("saw")
                .Say(WN, "Ich ha sie gseh. Und ich ha nüt gmacht. Siebe Johr.", "I saw her. And I did nothing. Seven years.")
                .Then("letter");
            c.Node("flat")
                .Say(WN, "Ich ha wölle, dass öpper merkt. Dass öpper ihre noche goht.", "I wanted someone to notice. Someone to follow her.")
                .Say(WN, "Nöd elei loht. So wie ich.", "Not leave her alone. Like I did.", 0.6f)
                .Then("letter");
            c.Node("letter")
                .Say(WN, "Das isch für d Imhofs. Ich ha s nie abgschickt.", "This is for the Imhofs. I never sent it.", 1.0f)
                .Choice("\"Give it to them yourself. I'll come with you.\"", "Gänd Sie s ne sälber. Ich chume mit.", "Give it to them yourself. I'll come with you.", "end", "friendly").Flag("walter_will_confess")
                .Choice("\"I'll take it to the police.\"", "Ich bring s de Polizei.", "I'll take it to the police.", "end").Flag("walter_letter_police");
            c.Node("end")
                .Say(WN, "...", "...", 1.0f)
                .Say(WN, "Si isch nümme do. Gsehnd Sie? Si isch nümme do.", "She's not there any more. You see? She's not there any more.")
                .Journal("d_walterletter").Flag("walter_pier_done");
            yield return c;
        }
    }
}
