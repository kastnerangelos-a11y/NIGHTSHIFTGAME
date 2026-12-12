using NightShift.Apartment;
using NightShift.Audio;
using NightShift.Interaction;
using UnityEngine;
using static NightShift.EditorTools.BuildKit;

namespace NightShift.EditorTools
{
    /// <summary>Kitchen, bathroom and entrance of the flat.</summary>
    public static partial class ApartmentProps
    {
        // ------------------------------------------------------------------ kitchen (along the south wall of the hall)

        private static void Kitchen()
        {
            var k = Group("Kitchen");
            var prev = Parent; Parent = k;
            var front = Mat("KitchenFrontOrange", new Color(0.62f, 0.4f, 0.2f), 0.35f, 0.3f, 0.5f);   // 70s orange-brown fronts
            var top = Mat("WorktopBeige", new Color(0.72f, 0.68f, 0.58f), 0.3f, 0.4f, 0.5f);
            var steel = Mat("SteelSink", new Color(0.6f, 0.62f, 0.62f), 0.3f, 0.6f, 0.4f);

            // Base cabinets with door gaps, worktop, sink and ceramic hob
            Box("BaseCabinets", new Vector3(2.65f, 0.43f, 0.36f), new Vector3(1.7f, 0.86f, 0.6f), front);
            for (int i = 1; i < 4; i++) Box("DoorGap", new Vector3(1.8f + i * 0.425f, 0.45f, 0.059f + 0.6f), new Vector3(0.006f, 0.76f, 0.004f), PropKit.Black, null, true, false);
            for (int i = 0; i < 4; i++) Box("Knob", new Vector3(1.8f + i * 0.425f + 0.36f, 0.7f, 0.67f), new Vector3(0.02f, 0.02f, 0.02f), PropKit.Chrome, null, true, false);
            Box("Plinth", new Vector3(2.65f, 0.04f, 0.64f), new Vector3(1.7f, 0.08f, 0.02f), PropKit.Black, null, true, false);
            Box("Worktop", new Vector3(2.65f, 0.88f, 0.36f), new Vector3(1.72f, 0.04f, 0.62f), top);
            Box("Sink_Basin", new Vector3(2.15f, 0.895f, 0.38f), new Vector3(0.5f, 0.01f, 0.4f), steel, null, true, false);
            Box("Sink_Drain", new Vector3(2.15f, 0.9f, 0.38f), new Vector3(0.06f, 0.005f, 0.06f), PropKit.Black, null, true, false);
            Prim(PrimitiveType.Cylinder, "Tap", new Vector3(2.15f, 1.0f, 0.13f), new Vector3(0.03f, 0.1f, 0.03f), PropKit.Chrome, null, null, false);
            Box("TapSpout", new Vector3(2.15f, 1.09f, 0.2f), new Vector3(0.025f, 0.025f, 0.15f), PropKit.Chrome, null, false, false);
            Box("Hob", new Vector3(2.95f, 0.902f, 0.36f), new Vector3(0.55f, 0.005f, 0.5f), Mat("HobGlassBlack", new Color(0.03f, 0.03f, 0.03f), 0.1f, 0.9f), null, true, false);
            var ring = Mat("HobRing", new Color(0.2f, 0.2f, 0.2f), 0.1f, 0.6f);
            foreach (var p in new[] { new Vector2(2.82f, 0.25f), new Vector2(3.08f, 0.25f), new Vector2(2.82f, 0.48f), new Vector2(3.08f, 0.48f) })
                Prim(PrimitiveType.Cylinder, "HobRing", new Vector3(p.x, 0.906f, p.y), new Vector3(0.17f, 0.001f, 0.17f), ring, null, null, false);

            // Pan with old oil, kettle, dish rack, soap, sponge, cutlery jar, coffee machine
            ModelKit.Make("FryingPan", k, new Vector3(2.82f, 0.905f, 0.45f), Quaternion.Euler(0, 10f, 0), PropModels.Pan, false);
            ModelKit.Make("Kettle", k, new Vector3(3.36f, 0.9f, 0.2f), Quaternion.Euler(0, 200f, 0), mb => PropModels.Kettle(mb, PropKit.WhitePlastic), false);
            ModelKit.Make("Toaster", k, new Vector3(3.3f, 0.9f, 0.62f), Quaternion.Euler(0, 95f, 0), mb => PropModels.Toaster(mb, ModelKit.Metal("ToasterSteel", new Color(0.7f, 0.7f, 0.68f), 0.5f, 0.5f, 0.2f)), false);
            var rack = new GameObject("DishRack").transform; rack.SetParent(k, false); rack.localPosition = new Vector3(2.5f, 0.9f, 0.38f);
            ModelKit.Make("DishRackModel", rack, Vector3.zero, Quaternion.identity, mb => PropModels.DishRack(mb, PropKit.Ceramic), false);
            PropKit.Mug(k, new Vector3(2.5f, 0.92f, 0.55f));
            var dishes = new GameObject("DirtyDishes"); dishes.transform.SetParent(k, false); dishes.transform.localPosition = new Vector3(2.15f, 0.9f, 0.38f);
            var food = Mat("DriedSauce", new Color(0.45f, 0.18f, 0.08f), 0.4f, 0.4f);
            ModelKit.Make("DirtyPlateStack", dishes.transform, Vector3.zero, Quaternion.identity, mb =>
            {
                for (int i = 0; i < 4; i++) PropModels.Plate(mb, PropKit.Ceramic, new Vector3(i * 0.012f, i * 0.016f, i * -0.006f), Quaternion.Euler(0, i * 17f, 0));
                mb.Lathe(food, new Vector3(0.05f, 0.058f, -0.03f), Quaternion.identity, ModelKit.P(0.035f, 0, 0.02f, 0.003f, 0, 0.004f), 10);
                mb.Tube(PropKit.Chrome, new[] { new Vector3(-0.06f, 0.07f, -0.02f), new Vector3(0.1f, 0.075f, 0.04f) }, 0.004f, 6);   // fork
            }, false);
            var dc = dishes.AddComponent<BoxCollider>(); dc.center = new Vector3(0.02f, 0.04f, 0); dc.size = new Vector3(0.26f, 0.09f, 0.26f);
            Examine(dishes, "dishes", "Look at", "You'll wash them tomorrow. You said that yesterday.");
            PropKit.Bottle(k, new Vector3(2.05f, 0.9f, 0.62f), 0.22f, Mat("DishSoapGreen", new Color(0.2f, 0.5f, 0.25f), 0.1f, 0.6f));
            Box("Sponge", new Vector3(2.0f, 0.915f, 0.35f), new Vector3(0.09f, 0.03f, 0.06f), Mat("SpongeYellow", new Color(0.75f, 0.65f, 0.2f), 0.4f, 0.05f), null, false, false);
            ModelKit.Make("CutleryJar", k, new Vector3(3.35f, 0.9f, 0.45f), Quaternion.identity, mb =>
            {
                mb.Lathe(PropKit.Ceramic, Vector3.zero, Quaternion.identity, ModelKit.P(0.04f, 0, 0.045f, 0.005f, 0.045f, 0.12f, 0.042f, 0.12f, 0.042f, 0.01f, 0, 0.01f), 18);
                for (int i = 0; i < 6; i++)
                {
                    float a = i * 1.05f; var b = new Vector3(Mathf.Cos(a) * 0.015f, 0.02f, Mathf.Sin(a) * 0.015f); var top = b + new Vector3(Mathf.Cos(a) * 0.03f, 0.17f, Mathf.Sin(a) * 0.03f);
                    mb.Tube(i % 3 == 0 ? PropKit.Black : PropKit.Chrome, new[] { b, top }, i % 3 == 0 ? 0.008f : 0.004f, 6);
                    if (i % 3 == 1) mb.Lathe(PropKit.Chrome, top, Quaternion.FromToRotation(Vector3.up, top - b), ModelKit.P(0.01f, 0, 0.012f, 0.02f, 0, 0.028f), 8);   // spoon bowls
                }
            }, false);
            ModelKit.Make("FilterCoffeeMachine", k, new Vector3(1.95f, 0.9f, 0.2f), Quaternion.identity, mb =>
            {
                var blk = PropModels.BlackPlastic;
                mb.RoundedBox(blk, new Vector3(0, 0.02f, 0.02f), new Vector3(0.18f, 0.04f, 0.24f), 0.012f, Quaternion.identity, 2);
                mb.RoundedBox(blk, new Vector3(0, 0.17f, -0.07f), new Vector3(0.18f, 0.3f, 0.09f), 0.02f, Quaternion.identity, 2);
                mb.RoundedBox(blk, new Vector3(0, 0.29f, 0.02f), new Vector3(0.18f, 0.07f, 0.22f), 0.02f, Quaternion.identity, 2);
                mb.Lathe(PropKit.Glass, new Vector3(0, 0.04f, 0.04f), Quaternion.identity, ModelKit.P(0.055f, 0, 0.065f, 0.03f, 0.065f, 0.08f, 0.045f, 0.12f, 0.045f, 0.13f), 18, true, false);
                mb.Lathe(ModelKit.Plastic("OldCoffee", new Color(0.12f, 0.06f, 0.03f), 0.8f), new Vector3(0, 0.04f, 0.04f), Quaternion.identity, ModelKit.P(0.054f, 0.002f, 0.06f, 0.025f, 0, 0.025f), 18);
                mb.RoundedBox(ModelKit.Plastic("SwitchRed", new Color(0.75f, 0.1f, 0.08f), 0.5f, 0.05f), new Vector3(0.05f, 0.03f, 0.14f), new Vector3(0.02f, 0.012f, 0.01f), 0.003f, Quaternion.identity, 1);
            }, false);

            // Upper cabinets + extractor hood
            Box("UpperCabinets", new Vector3(2.35f, 1.92f, 0.23f), new Vector3(1.1f, 0.7f, 0.34f), front);
            for (int i = 1; i < 3; i++) Box("UpperGap", new Vector3(1.8f + i * 0.367f, 1.92f, 0.402f), new Vector3(0.006f, 0.66f, 0.004f), PropKit.Black, null, true, false);
            Box("Hood", new Vector3(3.2f, 1.75f, 0.27f), new Vector3(0.6f, 0.15f, 0.45f), steel);
            Box("HoodDuct", new Vector3(3.2f, 2.1f, 0.18f), new Vector3(0.25f, 0.6f, 0.2f), steel, null, true, false);
            Box("GreaseFilm", new Vector3(3.2f, 1.672f, 0.27f), new Vector3(0.56f, 0.003f, 0.41f), Mat("Grease", new Color(0.25f, 0.2f, 0.1f), 0.2f, 0.7f), null, false, false);

            // Food you can eat
            Food("InstantNoodles", PrimitiveType.Cylinder, new Vector3(1.88f, 0.96f, 0.52f), new Vector3(0.1f, 0.06f, 0.1f),
                Mat("CupNoodleRed", new Color(0.7f, 0.2f, 0.15f), 0.2f, 0.3f), "instant noodles", 25f, "You eat them dry, straight from the cup. It's not food so much as salt.");

            // Small fridge against the west wall: hollow body + hinged door with interior light.
            var fridgeMat = Mat("FridgeWhite", new Color(0.78f, 0.78f, 0.72f), 0.35f, 0.4f, 0.5f);
            var fridge = Group("Fridge");
            Box("Back", new Vector3(0.09f, 0.7f, 1.9f), new Vector3(0.05f, 1.4f, 0.6f), fridgeMat, fridge);
            Box("SideL", new Vector3(0.38f, 0.7f, 1.62f), new Vector3(0.6f, 1.4f, 0.04f), fridgeMat, fridge);
            Box("SideR", new Vector3(0.38f, 0.7f, 2.18f), new Vector3(0.6f, 1.4f, 0.04f), fridgeMat, fridge);
            Box("Top", new Vector3(0.38f, 1.38f, 1.9f), new Vector3(0.6f, 0.04f, 0.6f), fridgeMat, fridge);
            Box("Bottom", new Vector3(0.38f, 0.04f, 1.9f), new Vector3(0.6f, 0.08f, 0.6f), fridgeMat, fridge);
            Box("Shelf", new Vector3(0.38f, 0.7f, 1.9f), new Vector3(0.55f, 0.015f, 0.52f), Mat("FridgeShelf", new Color(0.7f, 0.75f, 0.75f), 0.2f, 0.6f), fridge);
            var fridgeLight = PointLight("FridgeLight", new Vector3(0.45f, 1.25f, 1.9f), new Color(0.9f, 0.95f, 1f), 0.8f, 1.8f, fridge, LightShadows.None);
            ApartmentBuilder.AddAmbient(fridge.Find("Back").gameObject, AmbientKind.FridgeHum, 0.06f, 1f, 3f);
            Box("Fridge_Magnets", new Vector3(0.7f, 1.2f, 2.05f), new Vector3(0.005f, 0.05f, 0.05f), Mat("MagnetRed", new Color(0.6f, 0.1f, 0.1f)), fridge, false, false);
            Box("Fridge_TopJunk", new Vector3(0.35f, 1.48f, 1.85f), new Vector3(0.3f, 0.16f, 0.25f), PropKit.Cardboard, fridge, false, false);
            PropKit.Bottle(fridge, new Vector3(0.3f, 1.4f, 2.05f), 0.3f);

            var hinge = new GameObject("FridgeDoor").transform;
            hinge.SetParent(fridge, false); hinge.localPosition = new Vector3(0.69f, 0, 1.6f); hinge.localEulerAngles = new Vector3(0, -90, 0);
            Box("Panel", new Vector3(0.3f, 0.7f, 0), new Vector3(0.6f, 1.38f, 0.04f), fridgeMat, hinge, false);
            Box("Handle", new Vector3(0.55f, 0.95f, -0.04f), new Vector3(0.03f, 0.25f, 0.03f), PropKit.Metal, hinge, false, false);
            var fdoor = hinge.gameObject.AddComponent<Door>();
            Set(fdoor, "displayName", "fridge"); Set(fdoor, "openAngle", 100f); Set(fdoor, "creak", false);
            Set(fdoor, "interiorLight", fridgeLight); Set(fdoor, "speed", 5f);
            Set(fdoor, "lockable", false); Set(fdoor, "locked", false);

            Food("Sandwich", PrimitiveType.Cube, new Vector3(0.35f, 0.76f, 1.8f), new Vector3(0.14f, 0.05f, 0.08f),
                Mat("SandwichWrap", new Color(0.85f, 0.85f, 0.8f), 0.15f, 0.4f), "sandwich", 35f, "Ham sandwich from the station shop. Best before yesterday. Tastes fine. Probably.");
            Food("Yogurt", PrimitiveType.Cylinder, new Vector3(0.45f, 0.77f, 2.0f), new Vector3(0.07f, 0.04f, 0.07f),
                Mat("YogurtCup", new Color(0.9f, 0.88f, 0.8f), 0.15f, 0.3f), "yogurt", 15f, "Strawberry. The lid was already open.");
            Food("Milk", PrimitiveType.Cube, new Vector3(0.3f, 0.2f, 2.0f), new Vector3(0.08f, 0.2f, 0.08f),
                Mat("MilkCarton", new Color(0.8f, 0.82f, 0.85f), 0.2f, 0.2f), "milk", 10f, "Sour. You drink it anyway.");
            PropKit.Bottle(fridge, new Vector3(0.5f, 0.08f, 1.8f), 0.3f, Mat("BeerBrown", new Color(0.35f, 0.2f, 0.08f), 0.1f, 0.8f));

            // set dressing: a letter on the fridge, a receipt on the worktop (no story in the flat)
            Box("Note_Verwaltung", new Vector3(0.3f, 1.05f, -0.025f), new Vector3(0.15f, 0.2f, 0.004f), PropKit.Paper, hinge, false, false);
            Box("Receipt", new Vector3(2.6f, 0.903f, 0.6f), new Vector3(0.07f, 0.002f, 0.18f), PropKit.Paper, null, false, false).transform.localEulerAngles = new Vector3(0, 12, 0);

            // Recycling corner: PET bottles and cans in bags
            var bagPET = Mat("RecyclingBagBlue", new Color(0.25f, 0.35f, 0.55f), 0.2f, 0.4f);
            Prim(PrimitiveType.Cylinder, "PETBag", new Vector3(3.35f, 0.25f, 0.95f), new Vector3(0.35f, 0.25f, 0.35f), bagPET);
            for (int i = 0; i < 5; i++) PropKit.Bottle(k, new Vector3(3.25f + (i % 3) * 0.08f, 0.45f, 0.9f + (i / 3) * 0.08f), 0.3f, Mat("PETClear", Color.white));
            for (int i = 0; i < 4; i++) PropKit.Can(k, new Vector3(3.1f + i * 0.07f, 0, 1.3f), i % 2 == 0);
            var stain = new Color(0.3f, 0.25f, 0.15f);
            PropKit.Stain(k, new Vector3(2.6f, 0.002f, 1.0f), new Vector3(90, 0, 0), 0.5f, stain);

            Parent = prev;
        }

        // ------------------------------------------------------------------ bathroom

        private static void Bathroom()
        {
            var b = Group("Bathroom");
            var prev = Parent; Parent = b;
            var enamel = Mat("EnamelWhite", new Color(0.85f, 0.85f, 0.82f), 0.25f, 0.75f, 0.3f);

            // Bathtub along the east wall with shower curtain on a rail
            Box("Tub_Body", new Vector3(5.55f, 0.27f, 0.95f), new Vector3(0.75f, 0.54f, 1.7f), enamel);
            var water = Box("Tub_Water", new Vector3(5.55f, 0.48f, 0.95f), new Vector3(0.6f, 0.04f, 1.55f), Mat("TubWaterGrey", new Color(0.15f, 0.17f, 0.16f), 0.2f, 0.95f), null, false);
            Examine(water, "bathtub", "Look at", "Grey, still water. You don't remember running a bath.");
            Box("Tub_Rim_W", new Vector3(5.19f, 0.55f, 0.95f), new Vector3(0.04f, 0.04f, 1.7f), enamel, null, true, false);
            Box("CurtainRail", new Vector3(5.17f, 2.0f, 0.95f), new Vector3(0.02f, 0.02f, 1.75f), PropKit.Chrome, null, true, false);
            var curtain = Mat("ShowerCurtainMildew", new Color(0.65f, 0.7f, 0.7f), 0.45f, 0.3f, 0.9f);
            for (int i = 0; i < 6; i++) Box("CurtainFold", new Vector3(5.17f + ((i % 2) == 0 ? 0.02f : -0.02f), 1.3f, 0.12f + i * 0.09f), new Vector3(0.01f, 1.4f, 0.1f), curtain, null, false, false).transform.localEulerAngles = new Vector3(0, (i % 2 == 0 ? 25 : -25), 0);
            Prim(PrimitiveType.Cylinder, "ShowerHead", new Vector3(5.8f, 1.85f, 0.3f), new Vector3(0.09f, 0.02f, 0.09f), PropKit.Chrome, null, new Vector3(0, 0, 70), false);
            Prim(PrimitiveType.Cylinder, "ShowerHose", new Vector3(5.85f, 1.2f, 0.3f), new Vector3(0.012f, 0.6f, 0.012f), PropKit.Chrome, null, null, false);
            for (int i = 0; i < 3; i++) PropKit.Bottle(b, new Vector3(5.85f, 0.54f, 1.55f + i * 0.08f), 0.2f, Mat("Shampoo" + i, Color.HSVToRGB(0.1f + i * 0.3f, 0.4f, 0.6f), 0.2f, 0.5f));

            // Toilet against the south wall
            Prim(PrimitiveType.Cylinder, "Toilet_Bowl", new Vector3(4.2f, 0.2f, 0.42f), new Vector3(0.36f, 0.2f, 0.45f), PropKit.Ceramic);
            Prim(PrimitiveType.Cylinder, "Toilet_Seat", new Vector3(4.2f, 0.41f, 0.42f), new Vector3(0.38f, 0.015f, 0.46f), PropKit.WhitePlastic, null, null, false);
            Box("Toilet_Lid", new Vector3(4.2f, 0.62f, 0.2f), new Vector3(0.36f, 0.42f, 0.02f), PropKit.WhitePlastic, null, false, false).transform.localEulerAngles = new Vector3(-12, 0, 0);
            Box("Toilet_Cistern", new Vector3(4.2f, 0.95f, 0.12f), new Vector3(0.4f, 0.35f, 0.14f), PropKit.Ceramic, null, true);
            Prim(PrimitiveType.Cylinder, "ToiletRoll", new Vector3(4.55f, 0.65f, 0.1f), new Vector3(0.11f, 0.05f, 0.11f), PropKit.Paper, null, new Vector3(0, 0, 90), false);
            Prim(PrimitiveType.Cylinder, "BrushHolder", new Vector3(3.85f, 0.15f, 0.15f), new Vector3(0.1f, 0.15f, 0.1f), PropKit.WhitePlastic, null, null, false);

            // Sink + mirror cabinet on the north wall
            Box("Sink", new Vector3(4.2f, 0.82f, 2.72f), new Vector3(0.5f, 0.14f, 0.38f), PropKit.Ceramic);
            Prim(PrimitiveType.Cylinder, "Sink_Pedestal", new Vector3(4.2f, 0.38f, 2.8f), new Vector3(0.16f, 0.38f, 0.16f), PropKit.Ceramic);
            Prim(PrimitiveType.Cylinder, "Sink_Tap", new Vector3(4.2f, 0.95f, 2.86f), new Vector3(0.025f, 0.06f, 0.025f), PropKit.Chrome, null, null, false);
            var cabinet = Box("MirrorCabinet", new Vector3(4.2f, 1.5f, 2.86f), new Vector3(0.55f, 0.6f, 0.14f), PropKit.WhitePlastic);
            var mirror = Box("Mirror", new Vector3(4.2f, 1.5f, 2.785f), new Vector3(0.5f, 0.55f, 0.01f), Mat("MirrorDirty", new Color(0.35f, 0.38f, 0.38f), 0.35f, 0.92f, 0.4f), null, false);
            Examine(mirror, "mirror", "Look in", "You look tired. You always look tired. There's a handprint on the glass at head height - on the other side.");
            Prim(PrimitiveType.Cylinder, "ToothCup", new Vector3(4.42f, 0.93f, 2.75f), new Vector3(0.06f, 0.05f, 0.06f), MakeTransparent(Mat("CupGlassFrosted", new Color(0.8f, 0.85f, 0.85f), 0.1f, 0.6f), 0.6f), null, null, false);
            Box("Toothbrush", new Vector3(4.42f, 1.0f, 2.75f), new Vector3(0.012f, 0.16f, 0.012f), Mat("ToothbrushBlue", new Color(0.2f, 0.35f, 0.6f)), null, false, false).transform.localEulerAngles = new Vector3(0, 0, 10);
            Box("SoapBar", new Vector3(4.0f, 0.9f, 2.75f), new Vector3(0.08f, 0.025f, 0.05f), Mat("SoapGreen", new Color(0.5f, 0.6f, 0.45f), 0.1f, 0.4f), null, false, false);

            // Towel on a hook, bath mat, mould
            Box("TowelHook", new Vector3(4.9f, 1.6f, 2.93f), new Vector3(0.03f, 0.03f, 0.05f), PropKit.Chrome, null, true, false);
            Box("Towel", new Vector3(4.9f, 1.25f, 2.9f), new Vector3(0.4f, 0.65f, 0.03f), Mat("TowelBlue", new Color(0.3f, 0.38f, 0.5f), 0.4f, 0.02f, 0.5f), null, false, false);
            Box("BathMat", new Vector3(4.9f, 0.006f, 1.2f), new Vector3(0.45f, 0.012f, 0.7f), Mat("BathMatBeige", new Color(0.6f, 0.55f, 0.45f), 0.45f, 0.02f, 0.5f), null, true, false);
            var mould = new Color(0.08f, 0.1f, 0.07f);
            PropKit.Stain(b, new Vector3(5.93f, 2.2f, 0.2f), new Vector3(0, 90, 0), 0.6f, mould);
            PropKit.Stain(b, new Vector3(5.6f, ApartmentBuilder.H - 0.002f, 0.4f), new Vector3(-90, 0, 0), 0.8f, mould);
            PropKit.Stain(b, new Vector3(5.2f, 0.002f, 1.9f), new Vector3(90, 0, 0), 0.4f, new Color(0.25f, 0.2f, 0.1f));

            var amb = new GameObject("BathAmbience");
            amb.transform.SetParent(b, false); amb.transform.localPosition = new Vector3(5.5f, 0.8f, 0.95f);
            ApartmentBuilder.AddAmbient(amb, AmbientKind.Static, 0.02f, 1f, 4f);

            Parent = prev;
        }

        // ------------------------------------------------------------------ entrance

        private static void Entrance()
        {
            var g = Group("Entrance");
            var prev = Parent; Parent = g;

            // Shoe cabinet with key bowl and mail, coat hooks above
            Box("ShoeCabinet", new Vector3(0.22f, 0.45f, 1.22f), new Vector3(0.3f, 0.9f, 0.6f), PropKit.DarkWood);
            var bowlMat = Mat("BowlGlazeBlue", new Color(0.25f, 0.38f, 0.55f), 0.12f, 0.75f);
            ModelKit.Make("KeyBowl", g, new Vector3(0.22f, 0.9f, 1.05f), Quaternion.identity, mb => PropModels.Bowl(mb, bowlMat), false);
            // (the keyring itself is a BelongingPickup, see ApartmentRoutineProps)
            Box("Mail", new Vector3(0.22f, 0.915f, 1.35f), new Vector3(0.16f, 0.02f, 0.23f), PropKit.Paper, null, false, false);
            for (int i = 0; i < 4; i++) PropKit.PaperSheet(g, new Vector3(0.22f + i * 0.01f, 0.92f + i * 0.003f, 1.32f), 0.15f);

            var hookRail = Box("CoatHookRail", new Vector3(0.075f, 1.7f, 1.15f), new Vector3(0.02f, 0.08f, 0.7f), PropKit.DarkWood, null, true, false);
            for (int i = 0; i < 4; i++) Box("Hook", new Vector3(0.1f, 1.68f, 0.88f + i * 0.18f), new Vector3(0.04f, 0.02f, 0.02f), PropKit.Chrome, null, true, false);
            PropKit.Jacket(g, new Vector3(0.15f, 1.65f, 0.9f), 90, new Color(0.15f, 0.17f, 0.2f));
            PropKit.Jacket(g, new Vector3(0.15f, 1.65f, 1.25f), 90, new Color(0.35f, 0.15f, 0.12f));
            var vest = Box("WorkVest", new Vector3(0.14f, 1.35f, 1.45f), new Vector3(0.06f, 0.55f, 0.38f), Mat("VestStationRed", new Color(0.6f, 0.15f, 0.12f), 0.3f, 0.1f), null, false);
            vest.AddComponent<ExamineInteractable>().Configure("work vest", "Look at", "Rigiblick Tankstelle. Your name tag is still clipped on, but the letters have worn off.");

            PropKit.Shoes(g, new Vector3(0.55f, 0, 0.6f), 10);
            Familiar(g.GetChild(g.childCount - 1), "shoes_paired", new Vector3(0.3f, 0, 0.32f), Vector3.zero);
            PropKit.Shoes(g, new Vector3(0.9f, 0, 0.5f), -20);
            Familiar(g.GetChild(g.childCount - 1), "shoes_paired", new Vector3(0.62f, 0, 0.32f), Vector3.zero);
            Prim(PrimitiveType.Cylinder, "Umbrella", new Vector3(1.4f, 0.45f, 0.2f), new Vector3(0.05f, 0.45f, 0.05f), Mat("UmbrellaBlack", new Color(0.08f, 0.08f, 0.1f), 0.2f, 0.4f), null, new Vector3(6, 0, 4), false);

            // Intercom and fuse box - both will matter later
            var intercom = Box("Intercom", new Vector3(1.6f, 1.45f, 0.075f), new Vector3(0.1f, 0.2f, 0.03f), PropKit.WhitePlastic, null, false);
            Box("Intercom_Handset", new Vector3(0, 0.1f, -0.9f), new Vector3(0.6f, 0.75f, 0.8f), PropKit.WhitePlastic, intercom.transform, false, false);
            intercom.AddComponent<ExamineInteractable>().Configure("intercom", "Use", "You lift the handset. Rain, a car passing on Luzernerstrasse. Nobody is at the door downstairs.");
            var fuse = Box("FuseBox", new Vector3(3.528f, 1.8f, 0.6f), new Vector3(0.02f, 0.4f, 0.3f), Mat("FuseBoxGrey", new Color(0.55f, 0.56f, 0.55f), 0.3f, 0.3f), null, false);
            fuse.AddComponent<ExamineInteractable>().Configure("fuse box", "Open", "Six old fuses, neatly labelled by a previous tenant.");

            Parent = prev;
        }
    }
}
