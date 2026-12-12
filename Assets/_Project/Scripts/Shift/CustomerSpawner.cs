using System.Collections.Generic;
using NightShift.Core;
using UnityEngine;

namespace NightShift.Shift
{
    /// <summary>Spawns the night's customers at their scheduled times (on foot from the village, or by car).</summary>
    public class CustomerSpawner : MonoBehaviour
    {
        public static CustomerSpawner Instance { get; private set; }

        [SerializeField] private Material npcMaterial;
        [SerializeField] private Material carLightMaterial;
        [SerializeField] private Material carTailMaterial;

        public Material NpcMaterial => npcMaterial;

        private static int spawnedDay = -1, spawnedSession = -1;
        private static readonly HashSet<int> spawned = new HashSet<int>();
        private List<CustomerProfile> schedule;

        private void Awake() => Instance = this;

        private void Start()
        {
            int day = GameClock.Instance != null ? GameClock.Instance.Day : 1;
            if (spawnedDay != day || spawnedSession != SaveSystem.SaveManager.SessionId) { spawnedDay = day; spawnedSession = SaveSystem.SaveManager.SessionId; spawned.Clear(); }
            schedule = Schedule(day);
            // Anyone whose time has passed by more than 20 minutes is gone already (e.g. after walking back from home).
            float sm = ShiftManager.ShiftMinutes;
            for (int i = 0; i < schedule.Count; i++) if (sm > schedule[i].shiftMinute + 20) spawned.Add(i);
            if (GameClock.Instance != null) GameClock.Instance.MinuteChanged += OnMinute;
        }

        private void OnDestroy() { if (GameClock.Instance != null) GameClock.Instance.MinuteChanged -= OnMinute; }

        private void OnMinute(int h, int m)
        {
            float sm = ShiftManager.ShiftMinutes;
            for (int i = 0; i < schedule.Count; i++)
                if (!spawned.Contains(i) && sm >= schedule[i].shiftMinute && sm < schedule[i].shiftMinute + 20) SpawnIndex(i);
        }

        /// <summary>Spawns schedule entry i now (also used by the smoke test).</summary>
        public void SpawnIndex(int i)
        {
            if (schedule == null || i < 0 || i >= schedule.Count || spawned.Contains(i)) return;
            var nav = ShopNav.Instance;
            if (nav == null) return;
            spawned.Add(i);
            var p = schedule[i];
            if (p.byCar) CustomerCar.Spawn(p, npcMaterial, carLightMaterial, carTailMaterial);
            else
            {
                var a = nav.P("WalkSpawn"); var b = nav.P("WalkApproach");
                var dir = b - a; dir.y = 0;
                Customer.Spawn(p, a, Quaternion.LookRotation(dir.sqrMagnitude > 0.01f ? dir : Vector3.forward), npcMaterial, null);
            }
        }

        public int IndexOfFirstCar() { for (int i = 0; i < schedule.Count; i++) if (schedule[i].byCar) return i; return -1; }
        public int IndexOfFirstWalker() { for (int i = 0; i < schedule.Count; i++) if (!schedule[i].byCar) return i; return -1; }

        public static int ScheduleCount(int day) => Schedule(day).Count;

        // ------------------------------------------------------------------ who comes when

        public static List<CustomerProfile> Schedule(int day)
        {
            if (day <= 1) return NightOne();
            if (day <= 5) return StoryNight(day);
            return RandomNight(day);
        }

        // ------------------------------------------------------------------ the regulars (Docs/NarrativeDesign.md §3)

        private static CustomerProfile Kaelin(int minute, int day) => new CustomerProfile
        {
            name = "Frau Kälin", shiftMinute = minute, basket = day == 2 ? new[] { "paper" } : new[] { "paper", "mailaender" }, paysCash = true,
            conversation = $"kaelin_n{day}", greeting = "Grüezi.", farewell = "Ade. Passed Sie uf sich uf.", nag = "Jungs, ich warte.", angry = "So öppis.",
            jacket = new Color(0.68f, 0.6f, 0.47f), pants = new Color(0.3f, 0.28f, 0.26f), skin = new Color(0.88f, 0.76f, 0.7f), hair = new Color(0.86f, 0.86f, 0.84f),
            glasses = true, beanie = true, longCoat = true, height = 1.58f, walkSpeed = 0.7f, browseStops = 1, patience = 160f,
        };

        private static CustomerProfile Reto(int minute, int day) => new CustomerProfile
        {
            name = "Reto", shiftMinute = minute, basket = day == 1 ? new[] { "energy", "sandwich" } : new[] { "energy" },
            conversation = $"reto_n{day}", greeting = "Hoi.", farewell = "Merci, ciao.", nag = "Hallo?", angry = "Denn halt nöd.",
            jacket = new Color(0.95f, 0.42f, 0.08f), pants = new Color(0.1f, 0.12f, 0.2f), skin = new Color(0.82f, 0.66f, 0.55f), hair = new Color(0.2f, 0.15f, 0.1f),
            height = 1.8f, walkSpeed = 1.15f, browseStops = 1,
        };

        private static CustomerProfile Walter(int minute, int day) => new CustomerProfile
        {
            name = "Man in the green raincoat", shiftMinute = minute, basket = new[] { "coffee" }, paysCash = true, strange = true,
            conversation = $"walter_n{day}", greeting = "...", farewell = "...", nag = "...", angry = "...",
            jacket = new Color(0.16f, 0.18f, 0.14f), pants = new Color(0.12f, 0.12f, 0.12f), skin = new Color(0.72f, 0.72f, 0.7f),
            hood = true, longCoat = true, height = 1.86f, walkSpeed = 0.75f, patience = 220f, browseStops = 0,
        };

        private static CustomerProfile Ulrich(int minute, int day) => new CustomerProfile
        {
            name = "Herr Ulrich", shiftMinute = minute, basket = day == 4 ? new[] { "beer", "cigs" } : new[] { "cervelat", "cola", "gum" }, paysCash = day != 1,
            conversation = $"ulrich_n{day}", greeting = "N'Abig.", farewell = "Merci, ade.", nag = "Hallo?", angry = "Unglaublich.",
            jacket = new Color(0.14f, 0.3f, 0.26f), pants = new Color(0.12f, 0.12f, 0.14f), skin = new Color(0.8f, 0.68f, 0.6f), hair = new Color(0.3f, 0.28f, 0.26f),
            cap = true, height = 1.76f, walkSpeed = 1.3f, browseStops = 1,
        };

        private static CustomerProfile Goran(int minute, int day) => new CustomerProfile
        {
            name = "Goran", shiftMinute = minute, basket = new[] { "coffee" }, paysCash = false,
            conversation = $"goran_n{day}", greeting = "Morge!", farewell = "Ciao!", nag = "Hallo, Chef?", angry = "Okay, denn nöd.",
            jacket = new Color(0.42f, 0.43f, 0.44f), pants = new Color(0.16f, 0.17f, 0.2f), skin = new Color(0.78f, 0.62f, 0.5f), hair = new Color(0.08f, 0.06f, 0.05f),
            cap = true, height = 1.84f, walkSpeed = 1.25f, browseStops = 0,
        };

        private static CustomerProfile Jasmin(int minute, int day) => new CustomerProfile
        {
            name = "Jasmin", shiftMinute = minute, byCar = true, carColor = new Color(0.08f, 0.09f, 0.1f), pump = 2, fuelLitres = 24.6f, paysCash = true,
            basket = new string[0], conversation = day == 5 ? "jasmin_n5" : "", greeting = "Säule zwei.", farewell = "Merci.", nag = "...", angry = "...",
            jacket = new Color(0.1f, 0.1f, 0.12f), pants = new Color(0.12f, 0.12f, 0.14f), skin = new Color(0.86f, 0.72f, 0.62f), hair = new Color(0.1f, 0.06f, 0.04f),
            hood = true, longHair = true, slim = true, height = 1.66f, browseStops = 0,
        };

        private static CustomerProfile Lorry(int minute) => new CustomerProfile
        {
            name = "Lorry driver", shiftMinute = minute, byCar = true, carColor = new Color(0.7f, 0.12f, 0.1f), pump = 1, fuelLitres = 61.2f,
            basket = new[] { "cigs", "hotdog" }, conversation = "lorry_n1", greeting = "N'Abig.", farewell = "Schöni Nacht no.",
            jacket = new Color(0.2f, 0.24f, 0.3f), pants = new Color(0.15f, 0.15f, 0.18f), skin = new Color(0.8f, 0.64f, 0.52f), hair = new Color(0.25f, 0.22f, 0.2f),
            beanie = true, height = 1.88f, browseStops = 1,
        };

        /// <summary>Nights 2–5: the regulars at their times plus a few strangers. Night 5 goes quiet after 03:00.</summary>
        /// <summary>The area manager looks in once, unannounced, on the third night. An ordinary, unfriendly visit.</summary>
        private static CustomerProfile Zgraggen(int minute) => new CustomerProfile
        {
            name = "Herr Zgraggen", model = "zgraggen", shiftMinute = minute, byCar = true, carColor = new Color(0.05f, 0.05f, 0.06f), pump = 2,
            fuelLitres = 31.8f, basket = new[] { "coffee" }, paysCash = false,
            greeting = "Grüezi. Zgraggen, Gebietsleitig. Ich lueg nur churz ine.",
            request = "En Kafi. Und d Regal sind hoffentli ufgfüllt, wenn ich s nöchscht Mol chume.",
            farewell = "Guet. Wiitermache.", nag = "Ich ha nöd de ganz Abig Zyt.", angry = "Das gaht i Rapport.",
            height = 1.78f, walkSpeed = 1.25f, patience = 70f, browseStops = 2,
        };

        private static List<CustomerProfile> StoryNight(int day)
        {
            var list = new List<CustomerProfile> { Kaelin(10, day), Reto(100, day), Ulrich(150, day) };
            if (day == 2 || day == 3) list.Add(Walter(day == 2 ? 120 : 130, day));
            if (day == 2 || day == 4) list.Add(Goran(435, day));
            if (day == 5) list.Add(Jasmin(180, day));
            if (day == 3) list.Add(Zgraggen(55));
            foreach (var p in RandomNight(day))
            {
                if (list.Count >= 8) break;
                if (day == 5 && p.shiftMinute > 280) continue;
                if (day == 5 && p.shiftMinute < 290) list.Add(p);
                else if (day != 5 && p.shiftMinute % 3 == 0) list.Add(p);
            }
            list.Sort((a, b) => a.shiftMinute.CompareTo(b.shiftMinute));
            return list;
        }

        private static List<CustomerProfile> NightOne() => new List<CustomerProfile>
        {
            Kaelin(10, 1),
            Reto(100, 1),
            Walter(118, 1),
            Ulrich(150, 1),
            Lorry(270),
            new CustomerProfile
            {
                name = "Jogger", shiftMinute = 40, basket = new[] { "energy", "bar" },
                greeting = "Hoi.", farewell = "Merci, ciao.", nag = "Sorry... isch öpper da?", angry = "Okay. Denn nöd.",
                jacket = new Color(0.12f, 0.3f, 0.55f), pants = new Color(0.1f, 0.1f, 0.12f), hair = new Color(0.35f, 0.25f, 0.15f), beanie = true, walkSpeed = 1.5f,
            },
            new CustomerProfile
            {
                name = "Tradesman", shiftMinute = 65, byCar = true, carColor = new Color(0.85f, 0.85f, 0.82f), pump = 2, fuelLitres = 38.4f,
                basket = new[] { "cervelat", "beer", "beer" }, paysCash = true,
                greeting = "N'Abig.", request = "Säule zwei, bitte. Und d'Cervelats.", farewell = "Schöne Abig no.", nag = "Hallo-o? Ich ha nöd ewig Zyt.", angry = "Unglaublich. Ich zahl morn.",
                jacket = new Color(0.85f, 0.45f, 0.1f), pants = new Color(0.2f, 0.22f, 0.3f), skin = new Color(0.8f, 0.62f, 0.5f), cap = true, hair = new Color(0.15f, 0.15f, 0.18f), height = 1.82f,
            },
            new CustomerProfile
            {
                name = "Nurse", shiftMinute = 340, byCar = true, carColor = new Color(0.1f, 0.15f, 0.3f), pump = 1, fuelLitres = 22.15f,
                basket = new[] { "gipfeli", "coffee" },
                greeting = "Morge... oder no Nacht?", request = "Säule eis. Und en Kafi, bitte. Ganz en grosse.", farewell = "Merci. Guet Nacht, gäll.", nag = "Entschuldigung?", angry = "Ich ha kei Zyt für das.",
                jacket = new Color(0.55f, 0.6f, 0.62f), pants = new Color(0.3f, 0.45f, 0.5f), skin = new Color(0.78f, 0.6f, 0.48f), hair = new Color(0.1f, 0.07f, 0.05f), height = 1.68f,
            },
            new CustomerProfile
            {
                name = "Baker", shiftMinute = 435, basket = new[] { "paper", "gum" }, paysCash = true,
                greeting = "Morge.", request = "Isch de Anzeiger scho do?", farewell = "Merci, schöne Tag dänn.", nag = "Hallo?", angry = "Denn halt bim Coop.",
                jacket = new Color(0.9f, 0.9f, 0.88f), pants = new Color(0.4f, 0.38f, 0.35f), hair = new Color(0.25f, 0.2f, 0.15f), cap = true, height = 1.74f,
            },
        };

        private static List<CustomerProfile> RandomNight(int day)
        {
            var r = new System.Random(day * 7919);
            string[] names = { "Commuter", "Student", "Taxi driver", "Lorry driver", "Night owl", "Pensioner", "Cyclist" };
            string[][] baskets = { new[] { "cola", "chips" }, new[] { "sandwich", "water" }, new[] { "cigs", "lighter" }, new[] { "coffee", "gipfeli" }, new[] { "beer", "beer", "chips" }, new[] { "hotdog", "icetea" }, new[] { "lottery", "paper" } };
            var list = new List<CustomerProfile>();
            int n = 6 + r.Next(3);
            for (int i = 0; i < n; i++)
            {
                bool car = r.NextDouble() < 0.45;
                list.Add(new CustomerProfile
                {
                    name = names[r.Next(names.Length)], shiftMinute = 15 + i * (440 / n) + r.Next(20), byCar = car,
                    carColor = Color.HSVToRGB((float)r.NextDouble(), 0.3f, 0.2f + (float)r.NextDouble() * 0.6f), pump = 1 + r.Next(2),
                    fuelLitres = car ? 15f + (float)r.NextDouble() * 35f : 0f, basket = baskets[r.Next(baskets.Length)], paysCash = r.NextDouble() < 0.4,
                    greeting = r.NextDouble() < 0.5 ? "Grüezi." : "N'Abig.", farewell = r.NextDouble() < 0.5 ? "Merci, ade." : "Schöni Nacht no.",
                    jacket = Color.HSVToRGB((float)r.NextDouble(), 0.4f, 0.15f + (float)r.NextDouble() * 0.4f),
                    pants = Color.HSVToRGB(0.6f, 0.2f, 0.1f + (float)r.NextDouble() * 0.2f),
                    hair = Color.HSVToRGB(0.08f, 0.5f, 0.05f + (float)r.NextDouble() * 0.4f),
                    beanie = r.NextDouble() < 0.25, cap = r.NextDouble() < 0.2, glasses = r.NextDouble() < 0.25,
                    height = 1.6f + (float)r.NextDouble() * 0.3f,
                });
            }
            if (day > 5 && Story.DailyChanges.IsActive("customer_knows", day)) list.Add(KnowsYou(day, 230 + r.Next(60)));
            list.Sort((a, b) => a.shiftMinute.CompareTo(b.shiftMinute));
            return list;
        }

        /// <summary>A polite older man nobody has seen before. He knows where you live, when you leave, what happened at home today.</summary>
        private static CustomerProfile KnowsYou(int day, int minute)
        {
            string request;
            if (Story.DailyChanges.IsActive("keys_fridge", day)) request = "En Kafi, bitte. ... Händ Sie Ihri Schlüssel hüt gfunde? Im Chüelschrank wärded s' so chalt.";
            else if (Story.DailyChanges.IsActive("keys_bath", day) || Story.DailyChanges.IsActive("keys_bed", day)) request = "En Kafi. ... Sie sötted Ihri Schlüssel nöd eifach so umeligge laa.";
            else if (Story.DailyChanges.IsActive("wet_jacket", day)) request = "En Kafi, bitte. ... Ihri Jagge isch hüt nass gsi, gäll? Es hät dä ganz Tag nöd grägnet.";
            else if (Story.DailyChanges.IsActive("photo_at_station", day)) request = "En Kafi. ... Schöns Foti händ Sie. Uf em Rigi, gäll? Dä Bueb näbe Ihne lachet so schön.";
            else request = "En Kafi, bitte. ... Sie laufed jede Abig am Viertel vor zähni d'Luzernerstrass ab. Immer uf de glich Siite.";
            return new CustomerProfile
            {
                name = "Man in the grey coat", shiftMinute = minute, basket = new[] { "coffee" }, paysCash = true, strange = true,
                greeting = "Grüezi. Sie sind doch vo de Kleinmatt, oder?", request = request,
                farewell = day >= 4 ? "Bis spöter. Ich wart dänn dihei." : "Bis morn. Ich weiss ja, wänn Sie Fiirabig händ.",
                nag = "Ich ha Zyt.", angry = "Mir gsehnd üs.",
                jacket = new Color(0.38f, 0.38f, 0.37f), pants = new Color(0.16f, 0.16f, 0.17f), skin = new Color(0.8f, 0.7f, 0.64f),
                hair = new Color(0.7f, 0.7f, 0.68f), glasses = true, longCoat = true, height = 1.78f, walkSpeed = 0.95f, patience = 180f, browseStops = 0,
            };
        }
    }
}
