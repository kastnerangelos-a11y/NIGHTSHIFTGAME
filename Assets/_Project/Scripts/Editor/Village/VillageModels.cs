using System.Collections.Generic;
using UnityEngine;
using static NightShift.EditorTools.BuildKit;

namespace NightShift.EditorTools.Village
{
    /// <summary>
    /// Modelled (non-primitive) objects for the Rigiblick: fuel pumps with hoses/nozzles/terminals, pump islands with
    /// lathe bollards, the coffee machine, paper cups, the counter's card terminal / scanner / receipt printer, and the
    /// product shapes (bottles, cans, bags, cups, cartons, jugs) used by the shelves.
    /// </summary>
    public static partial class VillageBuilder
    {
        private static readonly Quaternion Q0 = Quaternion.identity;

        // ------------------------------------------------------------------ materials

        private static Material MBody => Mat("PumpBodyWhite", new Color(0.86f, 0.87f, 0.86f), 0.16f, 0.5f, 0.25f);
        private static Material MDark => ModelKit.Plastic("PlasticDarkGrey", new Color(0.13f, 0.135f, 0.14f), 0.35f);
        private static Material MBlack => ModelKit.Plastic("PlasticBlack", new Color(0.035f, 0.035f, 0.04f), 0.45f);
        private static Material MSteel => ModelKit.Metal("BrushedSteel", new Color(0.72f, 0.72f, 0.7f), 0.5f, 0.55f);
        private static Material MRubber => ModelKit.Plastic("HoseRubber", new Color(0.045f, 0.045f, 0.05f), 0.3f, 0.12f);
        private static Material MBrand => Mat("RigiblickGreen", new Color(0.08f, 0.35f, 0.22f), 0.2f, 0.5f, 0f, new Color(0.03f, 0.25f, 0.13f));

        // ------------------------------------------------------------------ fuel pump

        private static readonly Color[] GradeCol = { new Color(0.1f, 0.55f, 0.25f), new Color(0.12f, 0.3f, 0.72f), new Color(0.1f, 0.1f, 0.1f) };
        private static readonly string[] GradeName = { "95", "98", "D" };

        /// <summary>Pump housing, local origin on the island top, display faces on ±X, ends on ±Z.</summary>
        private static void PumpMesh(MeshBuilder mb)
        {
            var body = MBody; var dark = MDark; var steel = MSteel; var rubber = MRubber; var green = MBrand;
            var screen = Mat("PumpScreen", new Color(0.1f, 0.15f, 0.1f), 0.05f, 0.6f, 0f, new Color(0.3f, 0.8f, 0.4f));
            var keypad = Mat("TerminalScreen", new Color(0.12f, 0.2f, 0.25f), 0.02f, 0.6f, 0f, new Color(0.12f, 0.28f, 0.38f));
            var grade = new Material[3];
            for (int k = 0; k < 3; k++) grade[k] = ModelKit.Plastic("NozzleGrade" + GradeName[k], GradeCol[k], 0.45f);

            mb.RoundedBox(dark, new Vector3(0, 0.05f, 0), new Vector3(0.68f, 0.1f, 1.18f), 0.02f, Q0, 2);          // plinth
            mb.RoundedBox(body, new Vector3(0, 0.52f, 0), new Vector3(0.54f, 0.84f, 1.04f), 0.035f, Q0, 3);        // cabinet
            mb.RoundedBox(green, new Vector3(0, 0.955f, 0), new Vector3(0.57f, 0.05f, 1.07f), 0.012f, Q0, 2);      // waist band
            mb.RoundedBox(body, new Vector3(0, 1.17f, 0), new Vector3(0.6f, 0.38f, 1.1f), 0.045f, Q0, 3);          // head
            mb.RoundedBox(green, new Vector3(0, 1.49f, 0), new Vector3(0.64f, 0.24f, 1.14f), 0.03f, Q0, 2);        // brand header
            mb.RoundedBox(body, new Vector3(0, 1.625f, 0), new Vector3(0.6f, 0.03f, 1.1f), 0.012f, Q0, 2);         // top cap

            foreach (float s in new[] { -1f, 1f })
            {
                // service door with louvres and a lock
                mb.RoundedBox(body, new Vector3(s * 0.272f, 0.48f, 0.02f), new Vector3(0.012f, 0.62f, 0.86f), 0.004f, Q0, 1);
                for (int i = 0; i < 6; i++) mb.Box(dark, new Vector3(s * 0.279f, 0.22f + i * 0.024f, 0.02f), new Vector3(0.004f, 0.009f, 0.52f), 0f);
                mb.Lathe(steel, new Vector3(s * 0.278f, 0.7f, 0.38f), Quaternion.Euler(0, 0, -s * 90f), ModelKit.P(0.014f, 0, 0.014f, 0.006f, 0.01f, 0.009f, 0, 0.009f), 10);
                // display bezel + screen (the PumpDisplay TextMesh sits at x = ±0.322)
                mb.RoundedBox(dark, new Vector3(s * 0.302f, 1.16f, 0), new Vector3(0.016f, 0.3f, 0.5f), 0.008f, Q0, 2);
                mb.Box(screen, new Vector3(s * 0.311f, 1.16f, 0), new Vector3(0.004f, 0.24f, 0.44f), 0f);
                for (int k = 0; k < 3; k++)
                {
                    float z = -0.3f + k * 0.3f;
                    // grade select button
                    mb.RoundedBox(grade[k], new Vector3(s * 0.275f, 0.87f, z), new Vector3(0.02f, 0.05f, 0.16f), 0.008f, Q0, 2);
                    // nozzle holster
                    mb.RoundedBox(dark, new Vector3(s * 0.3f, 0.7f, z), new Vector3(0.07f, 0.14f, 0.085f), 0.014f, Q0, 2);
                    // nozzle: grip, trigger guard, spout
                    var tilt = Quaternion.Euler(0, 0, -s * 14f);
                    mb.RoundedBox(grade[k], new Vector3(s * 0.352f, 0.76f, z), new Vector3(0.042f, 0.16f, 0.05f), 0.016f, tilt, 2);
                    mb.Tube(steel, MeshBuilder.Curve(new[] { new Vector3(s * 0.335f, 0.69f, z), new Vector3(s * 0.385f, 0.665f, z), new Vector3(s * 0.392f, 0.72f, z) }, 4), 0.006f, 6);
                    mb.Tube(steel, new[] { new Vector3(s * 0.345f, 0.685f, z), new Vector3(s * 0.322f, 0.6f, z) }, 0.011f, 8);
                    // hose: out of the head, sagging to the island and back up into the nozzle grip
                    var hose = MeshBuilder.Curve(new[]
                    {
                        new Vector3(s * 0.29f, 1.0f, z * 0.85f), new Vector3(s * 0.4f, 0.97f, z), new Vector3(s * 0.56f, 0.6f, z + 0.04f),
                        new Vector3(s * 0.5f, 0.3f, z + 0.02f), new Vector3(s * 0.41f, 0.52f, z), new Vector3(s * 0.365f, 0.84f, z)
                    }, 6);
                    mb.Tube(rubber, hose, 0.014f, 8);
                }
            }
            // payment terminals on both ends (cars pull in from either side)
            foreach (float e in new[] { -1f, 1f })
            {
                float zf = e * 0.55f;
                var r = e > 0 ? Q0 : Quaternion.Euler(0, 180, 0);
                mb.RoundedBox(dark, new Vector3(0, 1.12f, zf + e * 0.012f), new Vector3(0.26f, 0.22f, 0.025f), 0.01f, Q0, 2);
                mb.Box(keypad, new Vector3(0, 1.19f, zf + e * 0.026f), new Vector3(0.13f, 0.05f, 0.003f), 0f);
                for (int row = 0; row < 4; row++)
                for (int c = 0; c < 3; c++)
                    mb.RoundedBox(steel, new Vector3(-0.04f + c * 0.04f, 1.145f - row * 0.026f, zf + e * 0.028f), new Vector3(0.03f, 0.019f, 0.008f), 0.003f, r, 1);
                mb.Box(MBlack, new Vector3(0.095f, 1.1f, zf + e * 0.026f), new Vector3(0.012f, 0.09f, 0.004f), 0f);   // card slot
            }
        }

        private static void IslandMesh(MeshBuilder mb)
        {
            var concrete = Mat("IslandConcrete", new Color(0.55f, 0.55f, 0.52f), 0.45f, 0.2f, 0.55f);
            var yellow = Mat("BollardYellow", new Color(0.8f, 0.65f, 0.1f), 0.4f, 0.3f);
            var black = MBlack;
            mb.RoundedBox(concrete, new Vector3(0, 0.1f, 0), new Vector3(1.2f, 0.2f, 5.5f), 0.05f, Q0, 2);
            foreach (float e in new[] { -1f, 1f })
            {
                mb.RoundedBox(yellow, new Vector3(0, 0.1f, e * 2.62f), new Vector3(1.215f, 0.205f, 0.28f), 0.05f, Q0, 2);
                for (int i = 0; i < 3; i++) mb.Box(black, new Vector3(-0.4f + i * 0.4f, 0.1f, e * 2.752f), new Vector3(0.14f, 0.16f, 0.004f), e * 0f);
                // bollard (lathe) with reflective bands
                var b = new Vector3(0, 0.2f, e * 2.3f);
                mb.Lathe(yellow, b, Q0, ModelKit.P(0.11f, 0, 0.11f, 0.025f, 0.09f, 0.045f, 0.088f, 0.86f, 0.078f, 0.92f, 0.045f, 0.965f, 0, 0.975f), 16);
                mb.Lathe(black, b, Q0, ModelKit.P(0.0905f, 0.6f, 0.0905f, 0.68f), 16, false, false);
                mb.Lathe(black, b, Q0, ModelKit.P(0.0905f, 0.74f, 0.0905f, 0.78f), 16, false, false);
            }
        }

        /// <summary>Pump island + modelled pump + PumpDisplay faces. x = island centre (local to the station).</summary>
        private static void BuildPump(Transform t, int p, float x)
        {
            var island = ModelKit.Make("PumpIsland", t, new Vector3(x, 0, 3f), IslandMesh, false);
            ModelKit.Box(island, new Vector3(0, 0.1f, 0), new Vector3(1.2f, 0.2f, 5.5f));
            foreach (float e in new[] { -1f, 1f }) ModelKit.Box(island, new Vector3(0, 0.7f, e * 2.3f), new Vector3(0.22f, 1.0f, 0.22f));
            // Blender model (BlenderSource/props/FuelPump.blend); code-built mesh only if it has not been exported
            var pump = PropAssets.Place("FuelPump", t, new Vector3(x, 0.2f, 3f)) ?? ModelKit.Make("FuelPump", t, new Vector3(x, 0.2f, 3f), PumpMesh, false);
            ModelKit.Box(pump, new Vector3(0, 0.82f, 0), new Vector3(0.6f, 1.64f, 1.12f));
            var pt = pump.transform;
            var faces = new List<TextMesh>();
            foreach (float s in new[] { -1f, 1f })
            {
                float yaw = s > 0 ? -90f : 90f;   // +X face needs yaw -90, -X face yaw 90
                faces.Add(LocalText($"PUMP {p + 1}", new Vector3(s * 0.322f, 1.16f, 0), yaw, 0.055f, new Color(0.55f, 1f, 0.6f), pt));
                LocalText("RIGIBLICK", new Vector3(s * 0.323f, 1.49f, 0), yaw, 0.1f, Color.white, pt);
                for (int k = 0; k < 3; k++)
                    LocalText(GradeName[k], new Vector3(s * 0.287f, 0.87f, -0.3f + k * 0.3f), yaw, 0.032f, Color.white, pt);
                LocalText("Bleifrei 95   1.84\nBleifrei 98   1.97\nDiesel           1.92\nCHF / Liter", new Vector3(s * 0.2805f, 0.5f, 0.02f), yaw, 0.022f, new Color(0.15f, 0.15f, 0.15f), pt);
            }
            foreach (float e in new[] { -1f, 1f })
                LocalText((p + 1).ToString(), new Vector3(0, 1.49f, e * 0.575f), e > 0 ? 180f : 0f, 0.16f, Color.white, pt);
            var pd = new GameObject($"PumpDisplay_{p + 1}").AddComponent<NightShift.Shift.PumpDisplay>();
            pd.transform.SetParent(t, false); pd.transform.localPosition = new Vector3(x, 1.36f, 3f);
            Set(pd, "faces", faces.ToArray()); Set(pd, "pumpNumber", p + 1);
        }

        // ------------------------------------------------------------------ coffee machine

        private static void CoffeeMachineMesh(MeshBuilder mb)
        {
            var shell = ModelKit.Plastic("CoffeeShellBlack", new Color(0.06f, 0.06f, 0.065f), 0.55f);
            var steel = MSteel; var recess = ModelKit.Plastic("CoffeeRecess", new Color(0.025f, 0.025f, 0.025f), 0.2f);
            var smoke = MakeTransparent(Mat("SmokedPlastic", new Color(0.28f, 0.22f, 0.18f), 0.02f, 0.85f), 0.5f);
            var beans = Mat("CoffeeBeans", new Color(0.22f, 0.12f, 0.06f), 0.6f, 0.45f, 0.3f);
            var disp = Mat("CoffeeDisplay", new Color(0.05f, 0.1f, 0.15f), 0.02f, 0.5f, 0f, new Color(0.1f, 0.3f, 0.5f));
            var btn = ModelKit.Plastic("CoffeeButton", new Color(0.55f, 0.56f, 0.58f), 0.6f);

            mb.RoundedBox(shell, new Vector3(0, 0.06f, 0), new Vector3(0.46f, 0.12f, 0.48f), 0.02f, Q0, 2);          // base
            mb.RoundedBox(shell, new Vector3(0, 0.48f, 0), new Vector3(0.46f, 0.48f, 0.48f), 0.03f, Q0, 3);          // upper body
            mb.RoundedBox(shell, new Vector3(0, 0.18f, -0.09f), new Vector3(0.46f, 0.26f, 0.3f), 0.01f, Q0, 1);      // column behind the cup area
            foreach (float s in new[] { -1f, 1f })
            {
                mb.RoundedBox(shell, new Vector3(s * 0.205f, 0.18f, 0.12f), new Vector3(0.05f, 0.26f, 0.24f), 0.012f, Q0, 2); // cheeks
                for (int i = 0; i < 5; i++) mb.Box(recess, new Vector3(s * 0.231f, 0.52f + i * 0.026f, -0.05f), new Vector3(0.003f, 0.009f, 0.24f), 0f);
            }
            mb.Box(recess, new Vector3(0, 0.18f, 0.062f), new Vector3(0.36f, 0.24f, 0.004f), 0f);                   // cup area back wall
            mb.RoundedBox(steel, new Vector3(0, 0.49f, 0.243f), new Vector3(0.42f, 0.42f, 0.012f), 0.008f, Q0, 2);  // brushed fascia
            mb.RoundedBox(recess, new Vector3(0, 0.62f, 0.251f), new Vector3(0.22f, 0.09f, 0.006f), 0.004f, Q0, 1); // display bezel
            mb.Box(disp, new Vector3(0, 0.62f, 0.2545f), new Vector3(0.19f, 0.065f, 0.002f), 0f);
            for (int r = 0; r < 2; r++)
            for (int c = 0; c < 3; c++)
                mb.Lathe(btn, new Vector3(-0.11f + c * 0.11f, 0.5f - r * 0.075f, 0.249f), Quaternion.Euler(90, 0, 0),
                    ModelKit.P(0.017f, 0, 0.017f, 0.005f, 0.014f, 0.009f, 0, 0.0095f), 14);
            // outlet head with twin spouts
            mb.RoundedBox(steel, new Vector3(0, 0.226f, 0.15f), new Vector3(0.11f, 0.03f, 0.07f), 0.01f, Q0, 2);
            foreach (float s in new[] { -1f, 1f })
                mb.Lathe(steel, new Vector3(s * 0.022f, 0.193f, 0.15f), Q0, ModelKit.P(0.005f, 0, 0.008f, 0.012f, 0.009f, 0.02f, 0, 0.02f), 10);
            // drip tray with grid
            mb.RoundedBox(steel, new Vector3(0, 0.135f, 0.165f), new Vector3(0.33f, 0.03f, 0.17f), 0.008f, Q0, 2);
            for (int i = 0; i < 9; i++) mb.Box(recess, new Vector3(-0.14f + i * 0.035f, 0.1505f, 0.165f), new Vector3(0.012f, 0.002f, 0.14f), 0f);
            // bean hopper: beans behind smoked plastic, lid with knob
            mb.RoundedBox(beans, new Vector3(0, 0.77f, -0.06f), new Vector3(0.26f, 0.08f, 0.22f), 0.02f, Q0, 2);
            mb.RoundedBox(smoke, new Vector3(0, 0.79f, -0.06f), new Vector3(0.29f, 0.13f, 0.25f), 0.03f, Q0, 2);
            mb.RoundedBox(shell, new Vector3(0, 0.865f, -0.06f), new Vector3(0.3f, 0.025f, 0.26f), 0.012f, Q0, 2);
            mb.Lathe(steel, new Vector3(0, 0.877f, -0.06f), Q0, ModelKit.P(0.025f, 0, 0.025f, 0.008f, 0.012f, 0.014f, 0.012f, 0.03f, 0, 0.034f), 14);
            // steam wand
            mb.Tube(steel, MeshBuilder.Curve(new[] { new Vector3(0.225f, 0.34f, 0.18f), new Vector3(0.26f, 0.33f, 0.2f), new Vector3(0.27f, 0.22f, 0.22f), new Vector3(0.27f, 0.15f, 0.22f) }, 6), 0.006f, 8);
            mb.Lathe(MBlack, new Vector3(0.225f, 0.34f, 0.18f), Quaternion.Euler(0, 0, -90), ModelKit.P(0.012f, 0, 0.012f, 0.03f, 0, 0.03f), 10);
        }

        private static void PaperCupMesh(MeshBuilder mb)
        {
            var paper = ModelKit.Plastic("PaperCupWhite", new Color(0.93f, 0.92f, 0.88f), 0.2f);
            var sleeve = Mat("CupSleeve", new Color(0.45f, 0.3f, 0.18f), 0.2f, 0.15f);
            mb.Lathe(paper, Vector3.zero, Q0, ModelKit.P(0.026f, 0, 0.026f, 0.003f, 0.039f, 0.098f, 0.042f, 0.1f, 0.042f, 0.104f, 0.038f, 0.104f), 16, true, false);
            mb.Lathe(MBlack, new Vector3(0, 0.1f, 0), Q0, ModelKit.P(0.043f, 0, 0.043f, 0.008f, 0.03f, 0.014f, 0, 0.016f), 16, true, true);  // lid
            mb.Lathe(sleeve, Vector3.zero, Q0, ModelKit.P(0.0343f, 0.038f, 0.0378f, 0.075f), 16, false, false);
        }

        private static void CupStackMesh(MeshBuilder mb)
        {
            var paper = ModelKit.Plastic("PaperCupWhite", new Color(0.93f, 0.92f, 0.88f), 0.2f);
            var prof = new List<Vector2> { new Vector2(0.026f, 0), new Vector2(0.026f, 0.003f), new Vector2(0.039f, 0.098f) };
            for (int k = 0; k < 18; k++)
            {
                float y = 0.1f + k * 0.011f;
                prof.Add(new Vector2(0.042f, y)); prof.Add(new Vector2(0.042f, y + 0.003f)); prof.Add(new Vector2(0.0395f, y + 0.004f));
            }
            prof.Add(new Vector2(0.0395f, prof[prof.Count - 1].y)); prof.Add(new Vector2(0, prof[prof.Count - 1].y));
            mb.Lathe(paper, Vector3.zero, Q0, prof, 16);
        }

        private static GameObject BuildCoffeeMachine(Transform parent, Vector3 pos)
        {
            var root = new GameObject("CoffeeMachine").transform;
            root.SetParent(parent, false); root.localPosition = pos;
            if (PropAssets.Place("CoffeeMachine", root, Vector3.zero) == null)
                ModelKit.Make("CoffeeMachineModel", root, Vector3.zero, CoffeeMachineMesh, false);
            ModelKit.Make("PaperCup", root, new Vector3(0, 0.151f, 0.165f), PaperCupMesh, false);
            var bc = root.gameObject.AddComponent<BoxCollider>(); bc.center = new Vector3(0, 0.45f, 0); bc.size = new Vector3(0.48f, 0.9f, 0.5f);
            LocalText("Rigi Caffè", new Vector3(0, 0.69f, 0.252f), 180f, 0.016f, new Color(0.75f, 0.75f, 0.72f), root);
            string[] lbl = { "Espresso", "Café Crème", "Cappuccino", "Latte", "Hot Choc", "Hot Water" };
            for (int r = 0; r < 2; r++)
            for (int c = 0; c < 3; c++)
                LocalText(lbl[r * 3 + c], new Vector3(-0.11f + c * 0.11f, 0.53f - r * 0.075f, 0.251f), 180f, 0.0075f, new Color(0.15f, 0.15f, 0.15f), root);
            return root.gameObject;
        }

        // ------------------------------------------------------------------ counter equipment

        private static void CardTerminalMesh(MeshBuilder mb)
        {
            var dark = MBlack; var key = ModelKit.Plastic("KeyGrey", new Color(0.32f, 0.33f, 0.35f), 0.45f);
            var scr = Mat("TerminalGlow", new Color(0.3f, 0.5f, 0.6f), 0.02f, 0.5f, 0f, new Color(0.15f, 0.3f, 0.4f));
            // cradle + tilted terminal (customer stands on +Z)
            mb.RoundedBox(MDark, new Vector3(0, 0.012f, 0), new Vector3(0.1f, 0.024f, 0.19f), 0.008f, Q0, 2);
            var tilt = Quaternion.Euler(-14f, 0, 0);
            mb.Push(new Vector3(0, 0.045f, 0), tilt);
            mb.RoundedBox(dark, Vector3.zero, new Vector3(0.082f, 0.026f, 0.172f), 0.011f, Q0, 3);
            mb.Box(scr, new Vector3(0, 0.0135f, -0.045f), new Vector3(0.062f, 0.002f, 0.05f), 0f);
            for (int r = 0; r < 4; r++)
            for (int c = 0; c < 3; c++)
                mb.RoundedBox(key, new Vector3(-0.022f + c * 0.022f, 0.0145f, 0.0f + r * 0.016f), new Vector3(0.017f, 0.004f, 0.011f), 0.0018f, Q0, 1);
            var cols = new[] { new Color(0.75f, 0.1f, 0.1f), new Color(0.9f, 0.75f, 0.1f), new Color(0.1f, 0.6f, 0.2f) };
            for (int c = 0; c < 3; c++)
                mb.RoundedBox(ModelKit.Plastic("KeyColor" + c, cols[c], 0.45f), new Vector3(-0.022f + c * 0.022f, 0.0145f, 0.068f), new Vector3(0.017f, 0.004f, 0.011f), 0.0018f, Q0, 1);
            mb.Box(MDark, new Vector3(0, 0.002f, -0.087f), new Vector3(0.06f, 0.006f, 0.002f), 0f);   // card slot
            mb.ResetXf();
        }

        private static void ScannerMesh(MeshBuilder mb)
        {
            var dark = MBlack; var win = Mat("ScannerWindow", new Color(0.5f, 0.05f, 0.05f), 0.02f, 0.8f, 0f, new Color(0.6f, 0.04f, 0.04f));
            mb.RoundedBox(MDark, new Vector3(0, 0.01f, 0), new Vector3(0.09f, 0.02f, 0.11f), 0.008f, Q0, 2);   // stand
            mb.Push(new Vector3(0, 0.07f, -0.01f), Quaternion.Euler(-25f, 0, 0));
            mb.RoundedBox(dark, Vector3.zero, new Vector3(0.036f, 0.12f, 0.042f), 0.014f, Q0, 2);              // handle
            mb.RoundedBox(dark, new Vector3(0, 0.07f, 0.03f), new Vector3(0.07f, 0.05f, 0.1f), 0.018f, Q0, 2); // head
            mb.Box(win, new Vector3(0, 0.07f, 0.0805f), new Vector3(0.05f, 0.03f, 0.002f), 0f);
            mb.RoundedBox(ModelKit.Plastic("ScannerTrigger", new Color(0.8f, 0.55f, 0.1f), 0.4f), new Vector3(0, 0.025f, 0.023f), new Vector3(0.016f, 0.03f, 0.012f), 0.005f, Q0, 1);
            mb.ResetXf();
            mb.Tube(dark, MeshBuilder.Curve(new[] { new Vector3(0, 0.02f, -0.04f), new Vector3(0, 0.0f, -0.09f), new Vector3(0.05f, 0.004f, -0.16f), new Vector3(0.14f, 0.004f, -0.18f) }, 6), 0.004f, 6);
        }

        private static void ReceiptPrinterMesh(MeshBuilder mb)
        {
            var paper = ModelKit.Plastic("ReceiptPaper", new Color(0.95f, 0.95f, 0.93f), 0.15f);
            mb.RoundedBox(MDark, new Vector3(0, 0.06f, 0), new Vector3(0.14f, 0.12f, 0.19f), 0.015f, Q0, 3);
            mb.Box(MBlack, new Vector3(0, 0.121f, 0.045f), new Vector3(0.1f, 0.002f, 0.004f), 0f);       // paper slot
            mb.Box(MBlack, new Vector3(0.05f, 0.121f, -0.06f), new Vector3(0.018f, 0.002f, 0.018f), 0f); // feed button
            // receipt curling out of the slot
            var curl = new List<Vector3>();
            for (int i = 0; i <= 8; i++) { float a = i / 8f; curl.Add(new Vector3(0, 0.122f + Mathf.Sin(a * 2f) * 0.05f, 0.045f + a * 0.06f)); }
            for (int i = 0; i < curl.Count - 1; i++)
            {
                Vector3 a = curl[i], b = curl[i + 1], w = new Vector3(0.04f, 0, 0);
                mb.Quad(paper, a - w, b - w, b + w, a + w, Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
                mb.Quad(paper, a + w, b + w, b - w, a - w, Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
            }
        }

        /// <summary>POS base, tilted staff touchscreen on a neck, customer pole display. Origin on the counter top.</summary>
        private static void TillMesh(MeshBuilder mb)
        {
            var dark = MDark; var black = MBlack; var steel = MSteel;
            var glow = Mat("TillScreenGlow", new Color(0.05f, 0.12f, 0.08f), 0.02f, 0.6f, 0f, new Color(0.04f, 0.15f, 0.08f));
            mb.RoundedBox(dark, new Vector3(0, 0.045f, 0), new Vector3(0.42f, 0.09f, 0.38f), 0.018f, Q0, 3);
            mb.Box(black, new Vector3(0, 0.06f, -0.191f), new Vector3(0.38f, 0.004f, 0.002f), 0f);           // seam
            mb.Lathe(steel, new Vector3(0, 0.09f, 0.08f), Q0, ModelKit.P(0.06f, 0, 0.06f, 0.008f, 0.02f, 0.014f, 0.018f, 0.16f, 0, 0.16f), 16);
            mb.Push(new Vector3(0, 0.3f, 0.06f), Quaternion.Euler(-15f, 0, 0));
            mb.RoundedBox(black, Vector3.zero, new Vector3(0.37f, 0.26f, 0.03f), 0.012f, Q0, 2);
            mb.RoundedBox(black, new Vector3(0, -0.01f, 0.025f), new Vector3(0.2f, 0.14f, 0.03f), 0.015f, Q0, 2);
            mb.Box(glow, new Vector3(0, 0.005f, -0.0155f), new Vector3(0.33f, 0.21f, 0.002f), 0f);
            mb.ResetXf();
            // customer pole display
            mb.Lathe(dark, new Vector3(-0.3f, 0, 0.25f), Q0, ModelKit.P(0.06f, 0, 0.06f, 0.01f, 0.015f, 0.016f, 0.015f, 0.4f, 0, 0.4f), 14);
            mb.RoundedBox(black, new Vector3(-0.3f, 0.45f, 0.25f), new Vector3(0.3f, 0.11f, 0.05f), 0.016f, Q0, 2);
            mb.Box(Mat("PoleGlow", new Color(0.03f, 0.08f, 0.1f), 0.02f, 0.6f, 0f, new Color(0.03f, 0.12f, 0.16f)), new Vector3(-0.3f, 0.45f, 0.2755f), new Vector3(0.26f, 0.07f, 0.002f), 0f);
        }

        /// <summary>Cash drawer: shell + coin cups + note slots, visible when it slides out to the staff side.</summary>
        private static void DrawerMesh(MeshBuilder mb)
        {
            var dark = MDark; var tray = ModelKit.Plastic("DrawerTray", new Color(0.08f, 0.08f, 0.09f), 0.3f);
            var note = ModelKit.Plastic("BanknotesMix", new Color(0.75f, 0.55f, 0.35f), 0.15f, 0.2f);
            var coin = ModelKit.Metal("Coins", new Color(0.75f, 0.72f, 0.62f), 0.6f, 0.6f, 0.2f);
            mb.RoundedBox(dark, new Vector3(0, -0.03f, 0), new Vector3(0.4f, 0.04f, 0.38f), 0.008f, Q0, 1);
            foreach (float s in new[] { -1f, 1f }) mb.Box(dark, new Vector3(s * 0.195f, 0.01f, 0), new Vector3(0.01f, 0.06f, 0.38f), 0f);
            mb.Box(dark, new Vector3(0, 0.01f, -0.185f), new Vector3(0.4f, 0.06f, 0.01f), 0f);
            mb.Box(tray, new Vector3(0, -0.008f, 0), new Vector3(0.38f, 0.004f, 0.36f), 0f);
            for (int i = 0; i < 4; i++)
            {
                float x = -0.135f + i * 0.09f;
                mb.Box(tray, new Vector3(x + 0.045f, 0.01f, 0.06f), new Vector3(0.004f, 0.036f, 0.24f), 0f);
                mb.Box(note, new Vector3(x, 0.004f + i * 0.002f, 0.06f), new Vector3(0.075f, 0.012f, 0.14f), 0f);
            }
            for (int i = 0; i < 6; i++)
            {
                var c = new Vector3(-0.15f + i * 0.06f, -0.004f, -0.12f);
                mb.Lathe(tray, c, Q0, ModelKit.P(0.025f, 0, 0.025f, 0.03f), 12, false, false);
                mb.Lathe(coin, c, Q0, ModelKit.P(0.021f, 0, 0.021f, 0.008f + (i % 3) * 0.004f, 0, 0.008f + (i % 3) * 0.004f), 12);
            }
        }

        private static void TipJarMesh(MeshBuilder mb)
        {
            var coin = ModelKit.Metal("Coins", new Color(0.75f, 0.72f, 0.62f), 0.6f, 0.6f, 0.2f);
            var copper = ModelKit.Metal("CoinsCopper", new Color(0.7f, 0.45f, 0.25f), 0.5f, 0.6f, 0.2f);
            mb.Lathe(coin, Vector3.zero, Q0, ModelKit.P(0.042f, 0.004f, 0.042f, 0.03f, 0.025f, 0.042f, 0, 0.044f), 14);    // coin heap
            for (int i = 0; i < 7; i++) { float a = i * 2.1f; mb.Lathe(i % 2 == 0 ? copper : coin, new Vector3(Mathf.Cos(a) * 0.02f, 0.045f + i * 0.002f, Mathf.Sin(a) * 0.02f), Quaternion.Euler(i * 23f, 0, i * 17f), ModelKit.P(0.012f, 0, 0.012f, 0.002f, 0, 0.002f), 10); }
            mb.Lathe(PropKit.Glass, Vector3.zero, Q0, ModelKit.P(0.045f, 0, 0.05f, 0.006f, 0.05f, 0.13f, 0.04f, 0.15f, 0.04f, 0.17f, 0.043f, 0.172f), 18, true, false);
        }

        private static void CharityBoxMesh(MeshBuilder mb)
        {
            var red = Mat("CharityRed", new Color(0.75f, 0.1f, 0.1f), 0.2f, 0.3f);
            mb.RoundedBox(red, new Vector3(0, 0.07f, 0), new Vector3(0.12f, 0.14f, 0.1f), 0.012f, Q0, 2);
            mb.Box(MBlack, new Vector3(0, 0.1405f, 0), new Vector3(0.06f, 0.002f, 0.008f), 0f);
            mb.Lathe(MSteel, new Vector3(0, 0.07f, -0.05f), Quaternion.Euler(-90, 0, 0), ModelKit.P(0.012f, 0, 0.012f, 0.004f, 0, 0.004f), 10);
        }

        private static void LotteryStandMesh(MeshBuilder mb)
        {
            var acrylic = MakeTransparent(Mat("Acrylic", new Color(0.85f, 0.88f, 0.9f), 0.02f, 0.9f), 0.35f);
            var cols = new[] { new Color(0.95f, 0.75f, 0.1f), new Color(0.2f, 0.55f, 0.85f), new Color(0.85f, 0.2f, 0.25f), new Color(0.3f, 0.7f, 0.3f) };
            for (int tier = 0; tier < 3; tier++)
            {
                float y = 0.02f + tier * 0.11f, z = -tier * 0.05f;
                mb.Box(acrylic, new Vector3(0, y, z), new Vector3(0.34f, 0.004f, 0.06f), 0f);
                mb.Box(acrylic, new Vector3(0, y + 0.04f, z + 0.03f), new Vector3(0.34f, 0.08f, 0.004f), 0f);
                for (int k = 0; k < 4; k++)
                {
                    var m = ModelKit.Plastic("Lotto" + ((k + tier) % 4), cols[(k + tier) % 4], 0.3f);
                    mb.Box(m, new Vector3(-0.12f + k * 0.08f, y + 0.045f, z + 0.005f), new Vector3(0.065f, 0.085f, 0.04f), 0f);
                }
            }
            foreach (float s in new[] { -1f, 1f }) mb.Box(acrylic, new Vector3(s * 0.17f, 0.15f, -0.05f), new Vector3(0.004f, 0.3f, 0.2f), 0f);
        }

        private static void HotDogRollerMesh(MeshBuilder mb)
        {
            var steel = MSteel; var black = MBlack;
            var sausage = Mat("Sausage", new Color(0.6f, 0.3f, 0.18f), 0.1f, 0.6f);
            var glass = PropKit.Glass;
            mb.RoundedBox(steel, new Vector3(0, 0.05f, 0), new Vector3(0.5f, 0.1f, 0.4f), 0.012f, Q0, 2);
            mb.RoundedBox(black, new Vector3(0, 0.05f, 0.2f), new Vector3(0.4f, 0.06f, 0.006f), 0.003f, Q0, 1);
            foreach (float x in new[] { -0.12f, 0.12f })
                mb.Lathe(black, new Vector3(x, 0.05f, 0.203f), Quaternion.Euler(90, 0, 0), ModelKit.P(0.015f, 0, 0.015f, 0.01f, 0.012f, 0.014f, 0, 0.014f), 12);
            var side = Quaternion.Euler(0, 0, 90);
            for (int i = 0; i < 7; i++)
            {
                float z = -0.15f + i * 0.05f;
                mb.Lathe(steel, new Vector3(0.22f, 0.12f, z), side, ModelKit.P(0.012f, 0, 0.012f, 0.44f), 10, true, true);
                if (i % 2 == 0 && i != 4)
                    mb.Lathe(sausage, new Vector3(0.09f - i * 0.012f, 0.145f, z + 0.012f), side,
                        ModelKit.P(0.004f, 0, 0.012f, 0.004f, 0.014f, 0.012f, 0.014f, 0.16f, 0.012f, 0.168f, 0.004f, 0.172f, 0, 0.172f), 10);
            }
            // curved sneeze guard
            var arc = new List<Vector3>();
            for (int k = 0; k <= 6; k++) { float a = k / 6f * Mathf.PI * 0.55f; arc.Add(new Vector3(0, 0.12f + Mathf.Sin(a) * 0.17f, 0.2f - (1f - Mathf.Cos(a)) * 0.32f)); }
            for (int k = 0; k < arc.Count - 1; k++)
            {
                Vector3 a = arc[k], b = arc[k + 1], w = new Vector3(0.24f, 0, 0);
                mb.Quad(glass, a - w, b - w, b + w, a + w, Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
                mb.Quad(glass, a + w, b + w, b - w, a - w, Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
            }
            foreach (float s in new[] { -1f, 1f }) mb.Tube(steel, arc.ConvertAll(p => p + new Vector3(s * 0.245f, 0, 0)), 0.005f, 6);
        }

        private static void PedalBinMesh(MeshBuilder mb)
        {
            var body = ModelKit.Plastic("BinWhitePlastic", new Color(0.86f, 0.86f, 0.84f), 0.35f, 0.12f);
            var bag = ModelKit.Plastic("BinLinerGrey", new Color(0.2f, 0.2f, 0.22f), 0.5f);
            mb.RoundedBox(body, new Vector3(0, 0.33f, 0), new Vector3(0.32f, 0.66f, 0.32f), 0.05f, Q0, 3);
            mb.RoundedBox(bag, new Vector3(0, 0.665f, 0), new Vector3(0.3f, 0.02f, 0.3f), 0.04f, Q0, 2);
            mb.RoundedBox(body, new Vector3(0, 0.69f, 0), new Vector3(0.33f, 0.04f, 0.33f), 0.018f, Q0, 2);
            mb.RoundedBox(MDark, new Vector3(0, 0.03f, 0.17f), new Vector3(0.14f, 0.025f, 0.06f), 0.008f, Q0, 1);  // pedal
        }

        // ------------------------------------------------------------------ product shapes

        private const int ShapeBox = 0, ShapeBottle = 1, ShapeCan = 2, ShapeBag = 3, ShapeCarton = 4, ShapeJug = 5, ShapeCup = 6;

        /// <summary>One product facing (c = centre of its bounding box, front faces local +Z rotated by yaw).</summary>
        /// <summary>Stamps a Blender product shape (unit box, base at y 0) into the mesh. False if it is not imported.</summary>
        private static bool Stamp(MeshBuilder mb, Material m, string shape, Vector3 basePos, Quaternion rot, Vector3 scale)
        {
            var s = PropAssets.GetShape(shape);
            if (s == null) return false;
            int b0 = mb.VertexCount;
            var inv = new Vector3(1f / scale.x, 1f / scale.y, 1f / scale.z);
            for (int i = 0; i < s.v.Length; i++)
                mb.Vert(basePos + rot * Vector3.Scale(s.v[i], scale), s.uv[i], rot * Vector3.Scale(s.n[i], inv).normalized);
            for (int i = 0; i < s.t.Length; i += 3) mb.Tri(m, b0 + s.t[i], b0 + s.t[i + 1], b0 + s.t[i + 2]);
            return true;
        }

        /// <summary>hero: the facing the customer sees gets the Blender shape; the rows hidden behind it stay cheap.</summary>
        private static void Product(MeshBuilder mb, Material m, Vector3 c, Vector3 size, float yaw, int shape, bool hero = false)
        {
            var rot = Quaternion.Euler(0, yaw, 0);
            float H = size.y, R = Mathf.Min(size.x, size.z) * 0.5f;
            var b = c - Vector3.up * (H * 0.5f);
            if (hero)
            {
                var round = new Vector3(R * 2f, H, R * 2f);
                switch (shape)
                {
                    case ShapeBottle: if (Stamp(mb, m, "Bottle", b, rot, round)) return; break;
                    case ShapeCan: if (Stamp(mb, m, "Can", b, rot, round)) return; break;
                    case ShapeCup: if (Stamp(mb, m, "Cup", b, rot, round)) return; break;
                    case ShapeBag: if (Stamp(mb, m, "Bag", b, rot, size)) return; break;
                    case ShapeJug:
                        if (Stamp(mb, m, "Jug", b, rot, size))
                        {
                            Stamp(mb, m, "Cap", b + Vector3.up * (H * 0.915f) + rot * new Vector3(size.x * 0.22f, 0, 0), rot, new Vector3(R * 0.9f, H * 0.11f, R * 0.9f));
                            return;
                        }
                        break;
                }
            }
            switch (shape)
            {
                case ShapeBottle:
                    mb.Lathe(m, b, rot, ModelKit.P(R * 0.85f, 0, R, H * 0.03f, R, H * 0.56f, R * 0.92f, H * 0.64f, R * 0.5f, H * 0.79f,
                        R * 0.34f, H * 0.86f, R * 0.34f, H * 0.9f, R * 0.4f, H * 0.905f, R * 0.4f, H, 0, H), 12, true, true, 1f, ModelKit.FrontStart);
                    break;
                case ShapeCan:
                    mb.Lathe(m, b, rot, ModelKit.P(R * 0.82f, 0, R, H * 0.05f, R, H * 0.9f, R * 0.84f, H * 0.98f, R * 0.84f, H, 0, H), 12, true, true, 1f, ModelKit.FrontStart);
                    break;
                case ShapeCup:
                    mb.Lathe(m, b, rot, ModelKit.P(R * 0.74f, 0, R * 0.97f, H * 0.93f, R, H * 0.94f, R, H, 0, H), 12, true, true, 1f, ModelKit.FrontStart);
                    break;
                case ShapeBag:
                    mb.Pillow(m, c, size, rot, 5, 0.07f);
                    break;
                case ShapeCarton:
                    mb.RoundedBox(m, c, size, Mathf.Min(size.x, Mathf.Min(size.y, size.z)) * 0.16f, rot, 1, true);
                    break;
                case ShapeJug:
                {
                    float bodyH = H * 0.84f;
                    mb.RoundedBox(m, b + Vector3.up * (bodyH * 0.5f), new Vector3(size.x, bodyH, size.z), Mathf.Min(size.x, size.z) * 0.22f, rot, 2, true);
                    var neck = b + Vector3.up * bodyH + rot * new Vector3(size.x * 0.22f, 0, 0);
                    mb.Lathe(m, neck, rot, ModelKit.P(R * 0.45f, 0, R * 0.45f, H * 0.16f, 0, H * 0.16f), 10);
                    break;
                }
                default:
                    mb.BoxUnit(m, c, size, yaw);
                    break;
            }
        }
    }
}
