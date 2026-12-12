using NightShift.Apartment;
using NightShift.Interaction;
using UnityEngine;
using static NightShift.EditorTools.BuildKit;

namespace NightShift.EditorTools
{
    /// <summary>
    /// Furniture, clutter and interactables for the flat. Living room here;
    /// kitchen, bathroom and entrance in ApartmentPropsRooms.cs.
    /// </summary>
    public static partial class ApartmentProps
    {
        public static void Build()
        {
            var props = Group("Props");
            var prev = Parent; Parent = props;
            LivingRoom();
            Kitchen();
            Bathroom();
            Entrance();
            RoutineProps();
            Parent = prev;
        }

        /// <summary>Marks a prop as one that is different on nights where the change key is active.</summary>
        private static Story.FamiliarityProp Familiar(Transform t, string key, Vector3 changedPos, Vector3 changedEuler,
            Story.FamiliarityProp.Kind kind = Story.FamiliarityProp.Kind.Move)
        {
            var f = t.gameObject.AddComponent<Story.FamiliarityProp>();
            f.changeKey = key; f.kind = kind; f.changedLocalPosition = changedPos; f.changedLocalEuler = changedEuler;
            foreach (var tr in t.GetComponentsInChildren<Transform>(true)) UnityEditor.GameObjectUtility.SetStaticEditorFlags(tr.gameObject, 0);
            return f;
        }

        private static void LivingRoom()
        {
            var room = Group("LivingRoom");
            var prev = Parent; Parent = room;
            var fabricGrey = Mat("FabricArmchair", new Color(0.36f, 0.33f, 0.3f), 0.35f, 0.02f, 0.7f);

            // --- Bed against the north-west corner (the sleep interaction).
            var bedRoot = PropKit.Bed(room, new Vector3(0.56f, 0, 5.9f), 0);
            var bed = bedRoot.gameObject.AddComponent<Bed>();
            Set(bed, "displayName", "bed");
            var wake = new GameObject("WakePoint").transform;
            wake.SetParent(room, false); wake.localPosition = new Vector3(1.5f, 0.05f, 5.6f); wake.localEulerAngles = new Vector3(0, 120, 0);
            Set(bed, "wakePoint", wake);
            PropKit.ClothesPile(room, new Vector3(0.7f, 0.5f, 5.2f));          // clothes thrown on the bed

            // Nightstand with alarm clock, ashtray, water bottle, charger cable
            var ns = Box("Nightstand", new Vector3(1.32f, 0.25f, 6.65f), new Vector3(0.4f, 0.5f, 0.4f), PropKit.DarkWood);
            Box("Nightstand_Drawer", new Vector3(1.32f, 0.38f, 6.445f), new Vector3(0.36f, 0.15f, 0.01f), PropKit.Wood, null, true, false);
            var alarm = Box("AlarmClock", new Vector3(1.22f, 0.55f, 6.7f), new Vector3(0.14f, 0.09f, 0.07f), PropKit.Black, null, false);
            alarm.transform.localEulerAngles = new Vector3(0, 200, 0);
            Box("AlarmFace", new Vector3(0, 0, -0.51f), new Vector3(0.8f, 0.6f, 0.02f), Mat("ClockFaceRed", new Color(0.3f, 0.05f, 0.04f), 0.05f, 0.3f, 0f, new Color(0.9f, 0.08f, 0.05f)), alarm.transform, false, false);
            var ci = alarm.AddComponent<ClockInteractable>(); Set(ci, "displayName", "alarm clock");
            PropKit.Ashtray(room, new Vector3(1.42f, 0.5f, 6.58f));
            PropKit.Bottle(room, new Vector3(1.42f, 0.5f, 6.76f), 0.3f, Mat("PETClear", new Color(0.7f, 0.8f, 0.85f), 0.1f, 0.8f));
            Prim(PrimitiveType.Cylinder, "ChargerCable", new Vector3(1.3f, 0.26f, 6.44f), new Vector3(0.006f, 0.25f, 0.006f), PropKit.WhitePlastic, null, new Vector3(8, 0, 0), false);

            // --- Desk with old PC on the east wall.
            PropKit.Table(room, new Vector3(5.6f, 0, 5.4f), 90, new Vector3(1.3f, 0.74f, 0.65f), Mat("DeskLaminate", new Color(0.62f, 0.55f, 0.45f), 0.35f, 0.3f, 0.4f));
            var plastic = Mat("PlasticBeige", new Color(0.72f, 0.68f, 0.58f), 0.3f, 0.3f, 0.3f);
            // (desk faces west: models are built facing +Z and turned -90 so their front looks at the chair)
            var west = Quaternion.Euler(0, -90f, 0);
            var keyMat = ModelKit.Plastic("KeycapBeige", new Color(0.8f, 0.77f, 0.68f), 0.3f, 0.15f);
            var monitor = ModelKit.Make("PC_Monitor", room, new Vector3(5.74f, 0.74f, 5.5f), west, mb => PropModels.Monitor(mb, plastic), false);
            ModelKit.Box(monitor, new Vector3(0, 0.25f, -0.01f), new Vector3(0.46f, 0.36f, 0.1f));
            var screen = Box("PC_Screen", new Vector3(0, 0.25f, 0.0148f), new Vector3(0.39f, 0.285f, 0.002f), Mat("CRTScreen", new Color(0.05f, 0.08f, 0.06f), 0.1f, 0.8f, 0f, new Color(0.08f, 0.22f, 0.12f)), monitor.transform, false, false);
            var comp = monitor.AddComponent<ComputerInteractable>();
            Set(comp, "displayName", "computer"); Set(comp, "monitor", screen.GetComponent<Renderer>());
            Set(comp, "inboxPerDay", new[]
            {
                "INBOX (2)\n\nFrom: Rigiblick Tankstelle & Shop - Schichtleitung\nSubject: Nachtschicht / night shift\n\n22:00 to 06:00. Count the till at the start and the end. Restock the drinks fridge. Mop the shop floor before 05:00, the bakery delivery comes at 05:30.\n\nDo not leave the counter for long. If the phone in the office rings after 03:00 you do not need to answer it.\n\n- R. Achermann\n\nFrom: Verwaltung Seeblick Immobilien\nSubject: Mietzins Dezember\n\nReminder: the rent for November and December is outstanding. CHF 1'180.- each.",
                "INBOX (3)\n\nFrom: Verwaltung Seeblick Immobilien\nSubject: Lärmklage / noise complaint\n\nAnother neighbour has complained about knocking from your flat between 02:00 and 04:00.\n\nYou work nights. Who is in your flat at 03:00?\n\nFrom: (no sender)\nSubject: (no subject)\n\n(empty message)",
            });
            PropKit.Bottle(room, new Vector3(5.75f, 0.74f, 6.0f), 0.32f);
            ModelKit.Make("PC_Keyboard", room, new Vector3(5.42f, 0.742f, 5.5f), west * Quaternion.Euler(0, 0, 0), mb => PropModels.Keyboard(mb, plastic, keyMat), false);
            ModelKit.Make("PC_Mouse", room, new Vector3(5.43f, 0.742f, 5.08f), west * Quaternion.Euler(0, 12f, 0), mb => PropModels.Mouse(mb, plastic), false);
            ModelKit.Make("MousePad", room, new Vector3(5.43f, 0.741f, 5.08f), mb => mb.RoundedBox(ModelKit.Plastic("MousePadBlue", new Color(0.12f, 0.16f, 0.28f), 0.1f, 0.2f), Vector3.zero, new Vector3(0.22f, 0.003f, 0.19f), 0.0014f, Quaternion.Euler(0, 8f, 0), 1), false);
            ModelKit.Make("PC_Tower", room, new Vector3(5.65f, 0.004f, 5.95f), west, mb => PropModels.Tower(mb, plastic), true);
            ModelKit.Make("PC_Speaker", room, new Vector3(5.78f, 0.74f, 5.12f), west * Quaternion.Euler(0, 15f, 0), mb => PropModels.Speaker(mb, PropKit.Black), false);
            ModelKit.Make("PC_Speaker", room, new Vector3(5.78f, 0.74f, 5.9f), west * Quaternion.Euler(0, -15f, 0), mb => PropModels.Speaker(mb, PropKit.Black), false);
            PropKit.Mug(room, new Vector3(5.5f, 0.74f, 6.0f));
            PropKit.Can(room, new Vector3(5.38f, 0.74f, 4.9f), false);
            PropKit.Can(room, new Vector3(5.46f, 0.74f, 4.84f), true);
            for (int i = 0; i < 5; i++) PropKit.PaperSheet(room, new Vector3(5.55f + (i % 2) * 0.05f, 0.745f + i * 0.002f, 4.95f));
            PointLight("PC_Glow", new Vector3(5.25f, 0.98f, 5.5f), new Color(0.3f, 0.8f, 0.45f), 0.25f, 1.6f, null, LightShadows.None);
            PropKit.Chair(room, new Vector3(5.0f, 0, 5.45f), -100, Mat("ChairBlackFabric", new Color(0.12f, 0.12f, 0.13f), 0.3f, 0.05f, 0.5f));
            PropKit.PowerStrip(room, new Vector3(5.5f, 0, 4.7f), 20);
            PropKit.Poster(room, new Vector3(5.93f, 1.55f, 5.4f), 90, new Vector2(0.42f, 0.6f), new Color(0.25f, 0.3f, 0.45f));
            var cal = Box("WasteCalendar", new Vector3(5.93f, 1.35f, 4.6f), new Vector3(0.005f, 0.42f, 0.3f), PropKit.Paper, null, false);
            var calE = cal.AddComponent<ExamineInteractable>();
            calE.Configure("calendar", "Read", "\"Abfuhrkalender Küssnacht\" - the bin calendar. Grey bags out on Tuesday morning, paper every second Friday. You've missed three Tuesdays.");

            // --- Bookshelf left of the window, wardrobe against the partition wall.
            PropKit.Bookshelf(room, new Vector3(4.85f, 0, 6.8f), 0, 0.8f, 5);
            PropKit.Wardrobe(room, new Vector3(4.95f, 0, 3.36f), 180);

            // --- TV on a low cabinet, facing the room.
            var cabinet = Mat("TVCabinetBlackAsh", new Color(0.16f, 0.14f, 0.13f), 0.3f, 0.35f);
            Box("TV_Cabinet", new Vector3(3.2f, 0.22f, 3.3f), new Vector3(1.0f, 0.44f, 0.4f), cabinet);
            Box("DVDs", new Vector3(3.0f, 0.12f, 3.3f), new Vector3(0.4f, 0.16f, 0.15f), Mat("Book3", Color.gray), null, true, false);
            var tvBody = Box("TV", new Vector3(3.2f, 0.68f, 3.32f), new Vector3(0.58f, 0.46f, 0.44f), PropKit.Black, null, false);
            var tvScreen = Box("TV_Screen", new Vector3(0, 0.02f, 0.51f), new Vector3(0.82f, 0.8f, 0.02f), Mat("TVScreen", new Color(0.04f, 0.05f, 0.05f), 0.1f, 0.85f), tvBody.transform, false, false);
            var tvGlow = PointLight("TV_Glow", new Vector3(3.2f, 0.7f, 3.85f), new Color(0.55f, 0.65f, 0.9f), 0.9f, 4.5f, null, LightShadows.Soft);
            var tv = tvBody.AddComponent<Television>();
            var tvAudio = tvBody.AddComponent<AudioSource>(); tvAudio.playOnAwake = false;
            Set(tv, "displayName", "TV"); Set(tv, "screen", tvScreen.GetComponent<Renderer>()); Set(tv, "glow", tvGlow); Set(tv, "audioSource", tvAudio);
            tvGlow.enabled = false;
            Box("SetTopBox", new Vector3(3.5f, 0.465f, 3.25f), new Vector3(0.22f, 0.05f, 0.18f), PropKit.Black, null, false, false);
            Box("Remote", new Vector3(2.95f, 0.36f, 4.4f), new Vector3(0.05f, 0.02f, 0.17f), PropKit.Black, null, false, false);

            // --- Coffee table + worn armchair facing the TV.
            PropKit.Table(room, new Vector3(3.0f, 0, 4.4f), 0, new Vector3(0.8f, 0.35f, 0.5f), Mat("CoffeeTableGlassTop", new Color(0.3f, 0.32f, 0.3f), 0.25f, 0.8f));
            PropKit.Ashtray(room, new Vector3(3.2f, 0.35f, 4.35f));
            PropKit.Can(room, new Vector3(2.8f, 0.35f, 4.5f));
            PropKit.Can(room, new Vector3(2.75f, 0.35f, 4.3f), true);
            var noodle = Prim(PrimitiveType.Cylinder, "EmptyNoodleCup", new Vector3(3.05f, 0.41f, 4.5f), new Vector3(0.1f, 0.06f, 0.1f), Mat("CupNoodleWhite", new Color(0.82f, 0.8f, 0.72f), 0.25f, 0.3f));
            noodle.AddComponent<ExamineInteractable>().Configure("instant noodles", "Look at", "Three days old. The broth has grown a skin.");
            var chair = new GameObject("Armchair").transform; chair.SetParent(room, false); chair.localPosition = new Vector3(3.0f, 0, 5.35f);
            Familiar(chair, "armchair_turned", new Vector3(2.3f, 0, 5.2f), new Vector3(0, 112f, 0));   // some nights it faces the bed
            Box("Seat", new Vector3(0, 0.25f, 0), new Vector3(0.8f, 0.3f, 0.75f), fabricGrey, chair);
            Box("Back", new Vector3(0, 0.6f, 0.32f), new Vector3(0.8f, 0.6f, 0.15f), fabricGrey, chair).transform.localEulerAngles = new Vector3(-8, 0, 0);
            Box("Arm_L", new Vector3(-0.36f, 0.45f, 0), new Vector3(0.12f, 0.25f, 0.75f), fabricGrey, chair, true, false);
            Box("Arm_R", new Vector3(0.36f, 0.45f, 0), new Vector3(0.12f, 0.25f, 0.75f), fabricGrey, chair, true, false);
            Box("Blanket", new Vector3(0.1f, 0.43f, -0.05f), new Vector3(0.6f, 0.05f, 0.55f), Mat("BlanketWool", new Color(0.45f, 0.3f, 0.28f), 0.35f, 0.02f, 0.5f), chair, true, false).transform.localEulerAngles = new Vector3(0, 12, 3);

            // --- Laundry drying rack (Wäscheständer) by the radiator, with grey socks and shirts.
            var rack = new GameObject("DryingRack").transform; rack.SetParent(room, false); rack.localPosition = new Vector3(4.05f, 0, 5.75f); rack.localEulerAngles = new Vector3(0, 8, 0);
            for (int i = 0; i < 6; i++) Prim(PrimitiveType.Cylinder, "Rod", new Vector3(0, 0.85f, -0.25f + i * 0.1f), new Vector3(0.012f, 0.45f, 0.012f), PropKit.WhitePlastic, rack, new Vector3(0, 0, 90), false);
            foreach (var x in new[] { -0.42f, 0.42f }) foreach (var z in new[] { -0.3f, 0.3f })
                Prim(PrimitiveType.Cylinder, "Leg", new Vector3(x, 0.42f, z * 0.8f), new Vector3(0.015f, 0.44f, 0.015f), PropKit.WhitePlastic, rack, new Vector3(z > 0 ? 12 : -12, 0, 0), false);
            for (int i = 0; i < 5; i++) Box("Laundry", new Vector3(-0.3f + i * 0.15f, 0.7f, -0.15f + (i % 3) * 0.1f), new Vector3(0.12f, 0.3f, 0.01f), Mat("Cloth" + (i % 5), Color.gray), rack, false, false);

            // --- Floor mess.
            PropKit.ClothesPile(room, new Vector3(1.6f, 0, 4.4f));
            PropKit.ClothesPile(room, new Vector3(0.45f, 0, 3.7f));
            PropKit.Shoes(room, new Vector3(1.55f, 0, 6.3f), 30);
            PropKit.PizzaBox(room, new Vector3(1.55f, 0, 5.0f), 3);
            var crate = Box("BottleCrate", new Vector3(2.15f, 0.15f, 6.55f), new Vector3(0.4f, 0.3f, 0.3f), Mat("CrateRed", new Color(0.5f, 0.12f, 0.1f), 0.3f, 0.3f));
            for (int i = 0; i < 6; i++) PropKit.Bottle(room, new Vector3(2.02f + (i % 3) * 0.13f, 0.3f, 6.47f + (i / 3) * 0.15f), 0.3f);
            for (int i = 0; i < 4; i++) PropKit.Bottle(room, new Vector3(2.6f + i * 0.1f, 0f, 5.8f + (i % 2) * 0.1f), 0.28f, null, i == 3);
            TrashBag(new Vector3(2.15f, 0.22f, 3.4f), 0.45f);
            TrashBag(new Vector3(2.5f, 0.18f, 3.35f), 0.36f);
            PropKit.Plant(room, new Vector3(2.45f, 0.86f, 6.86f), true);
            PropKit.Clutter(room, new Vector3(3.6f, 0.86f, 6.86f), 0.7f, 0.1f, 4);

            // --- Wear and tear: water stains on the ceiling and walls, peeling paint.
            var stain = new Color(0.32f, 0.27f, 0.15f);
            PropKit.Stain(room, new Vector3(3.8f, ApartmentBuilder.H - 0.002f, 6.3f), new Vector3(-90, 0, 0), 1.1f, stain);
            PropKit.Stain(room, new Vector3(0.9f, ApartmentBuilder.H - 0.002f, 3.6f), new Vector3(-90, 0, 0), 0.7f, stain);
            PropKit.Stain(room, new Vector3(0.065f, 2.0f, 4.1f), new Vector3(0, -90, 0), 0.6f, stain);
            PropKit.Stain(room, new Vector3(5.935f, 0.4f, 3.6f), new Vector3(0, 90, 0), 0.5f, new Color(0.1f, 0.12f, 0.08f)); // mould
            PeelingPaint(new Vector3(0.07f, 2.1f, 4.8f), new Vector3(0, -90, 0));
            PeelingPaint(new Vector3(5.93f, 2.2f, 4.0f), new Vector3(0, 90, 0));

            Parent = prev;
        }

        // ------------------------------------------------------------------ shared helpers

        private static void TrashBag(Vector3 pos, float size)
        {
            // Grey official fee bag ("Gebührensack") - the only bag the garbage collection takes.
            var bag = Mat("FeeBagGrey", new Color(0.42f, 0.43f, 0.44f), 0.2f, 0.55f);
            var go = Prim(PrimitiveType.Sphere, "TrashBag", pos, new Vector3(size, size * 0.85f, size * 0.9f), bag);
            Prim(PrimitiveType.Sphere, "Knot", new Vector3(0, 0.5f, 0), Vector3.one * 0.2f, bag, go.transform, null, false);
            Box("PrintBand", new Vector3(0, 0.1f, -0.49f), new Vector3(0.6f, 0.15f, 0.02f), Mat("FeeBagPrint", new Color(0.5f, 0.12f, 0.1f), 0.2f, 0.5f), go.transform, false, false);
            go.AddComponent<ExamineInteractable>().Configure("garbage bag", "Look at", "Official grey bag, CHF 2.- each. Collection is Tuesday. It's been here since October.");
        }

        private static void PeelingPaint(Vector3 pos, Vector3 euler)
        {
            var flap = Box("PeelingPaint", pos, new Vector3(0.3f, 0.45f, 0.004f), Mat("WallRaufaser", Color.white), null, false, false);
            flap.transform.localEulerAngles = euler + new Vector3(-12, 0, 4);
        }

        private static void Examine(GameObject go, string name, string verb, string text)
        {
            if (!go.GetComponent<Collider>())
            {
                var bc = go.AddComponent<BoxCollider>();
                // Group objects without their own mesh: fit the collider around the children.
                var rs = go.GetComponentsInChildren<Renderer>();
                if (go.GetComponent<Renderer>() == null && rs.Length > 0)
                {
                    var b = rs[0].bounds;
                    foreach (var r in rs) b.Encapsulate(r.bounds);
                    bc.center = go.transform.InverseTransformPoint(b.center);
                    var s = go.transform.InverseTransformVector(b.size);
                    bc.size = new Vector3(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z)) + Vector3.one * 0.02f;
                }
            }
            go.AddComponent<ExamineInteractable>().Configure(name, verb, text);
        }

        private static void Food(string id, PrimitiveType type, Vector3 pos, Vector3 scale, Material m, string label, float nutrition, string msg)
        {
            var go = Prim(type, id, pos, scale, m);
            var c = go.AddComponent<Carryable>();
            Set(c, "displayName", label); Set(c, "nutrition", nutrition); Set(c, "eatMessage", msg);
            var rb = go.GetComponent<Rigidbody>(); rb.mass = 0.3f; rb.isKinematic = true;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
        }
    }
}
