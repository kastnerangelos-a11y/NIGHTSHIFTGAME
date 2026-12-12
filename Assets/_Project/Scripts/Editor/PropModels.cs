using System.Collections.Generic;
using NightShift.EditorTools.Village;
using UnityEngine;
using static NightShift.EditorTools.BuildKit;

namespace NightShift.EditorTools
{
    /// <summary>
    /// Modelled versions of the everyday props (PropKit + apartment): lathe mugs/bottles/cans/bowls/plates,
    /// Swiss T13 sockets, panel radiators, chairs with turned legs, books, sneakers, keys with real bitting,
    /// the desk computer (LCD, keyboard with keys, mouse, tower), kettle, pan... Every builder works in local
    /// space with the "front" on +Z unless stated otherwise.
    /// </summary>
    public static class PropModels
    {
        private static readonly Quaternion Q0 = Quaternion.identity;
        public static Vector2[] P(params float[] xy) => ModelKit.P(xy);

        public static Material Steel => ModelKit.Metal("BrushedSteel", new Color(0.72f, 0.72f, 0.7f), 0.5f, 0.55f);
        public static Material Brass => ModelKit.Metal("BrassKey", new Color(0.78f, 0.62f, 0.3f), 0.55f, 0.65f, 0.15f);
        public static Material KeySteel => ModelKit.Metal("KeyNickel", new Color(0.78f, 0.79f, 0.8f), 0.6f, 0.65f, 0.1f);
        public static Material DarkPlastic => ModelKit.Plastic("PlasticDarkGrey", new Color(0.13f, 0.135f, 0.14f), 0.35f);
        public static Material BlackPlastic => ModelKit.Plastic("PlasticBlack", new Color(0.035f, 0.035f, 0.04f), 0.45f);
        public static Material Rubber => ModelKit.Plastic("HoseRubber", new Color(0.045f, 0.045f, 0.05f), 0.3f, 0.12f);
        public static Material Hole => ModelKit.Plastic("HoleBlack", new Color(0.01f, 0.01f, 0.01f), 0.05f, 0f);

        // ------------------------------------------------------------------ tableware

        public static void Mug(MeshBuilder mb, Material m, bool coffee = true)
        {
            mb.Lathe(m, Vector3.zero, Q0, P(0.034f, 0, 0.038f, 0.004f, 0.04f, 0.012f, 0.04f, 0.094f, 0.0385f, 0.1f, 0.0355f, 0.099f, 0.035f, 0.012f, 0, 0.012f), 18, true, false);
            if (coffee) mb.Lathe(ModelKit.Plastic("CoffeeDried", new Color(0.12f, 0.07f, 0.04f), 0.8f), new Vector3(0, 0.055f, 0), Q0, P(0.0352f, 0, 0, 0), 18, true, false);
            var h = MeshBuilder.Curve(new[] { new Vector3(0.036f, 0.082f, 0), new Vector3(0.062f, 0.08f, 0), new Vector3(0.068f, 0.05f, 0), new Vector3(0.06f, 0.024f, 0), new Vector3(0.036f, 0.022f, 0) }, 5);
            mb.Tube(m, h, 0.0065f, 8);
        }

        public static void Plate(MeshBuilder mb, Material m, Vector3 at, Quaternion rot, float r = 0.11f)
        {
            mb.Lathe(m, at, rot, P(r * 0.55f, 0, r * 0.6f, 0.004f, r * 0.62f, 0.006f, r * 0.95f, 0.016f, r, 0.019f, r * 0.97f, 0.02f, r * 0.6f, 0.01f, 0, 0.009f), 24, true, false);
        }

        public static void Bowl(MeshBuilder mb, Material m)
        {
            mb.Lathe(m, Vector3.zero, Q0, P(0.045f, 0, 0.05f, 0.004f, 0.072f, 0.03f, 0.084f, 0.05f, 0.083f, 0.054f, 0.078f, 0.053f, 0.068f, 0.04f, 0.048f, 0.03f, 0, 0.029f), 28, true, false);
        }

        /// <summary>Glass/plastic bottle with paper label band and cap. h = height.</summary>
        public static void Bottle(MeshBuilder mb, Material glass, Material label, Material cap, float h, float r = 0.034f)
        {
            mb.Lathe(glass, Vector3.zero, Q0, P(r * 0.9f, 0, r, h * 0.02f, r, h * 0.55f, r * 0.94f, h * 0.62f, r * 0.42f, h * 0.76f, r * 0.36f, h * 0.88f, r * 0.4f, h * 0.9f, r * 0.36f, h * 0.92f, 0, h * 0.92f), 16);
            if (label) mb.Lathe(label, Vector3.zero, Q0, P(r * 1.012f, h * 0.18f, r * 1.012f, h * 0.45f), 16, false, false, 1f, ModelKit.FrontStart);
            if (cap) mb.Lathe(cap, new Vector3(0, h * 0.915f, 0), Q0, P(r * 0.42f, 0, r * 0.42f, h * 0.075f, r * 0.38f, h * 0.085f, 0, h * 0.085f), 14);
        }

        public static void Can(MeshBuilder mb, Material m, bool crushed)
        {
            var prof = P(0.028f, 0, 0.033f, 0.006f, 0.033f, 0.108f, 0.028f, 0.118f, 0.028f, 0.12f, 0, 0.12f);
            if (!crushed) { mb.Lathe(m, Vector3.zero, Q0, prof, 16, true, true, 1f, ModelKit.FrontStart); return; }
            // crushed: squashed in the middle, lying on its side
            var c = P(0.03f, 0, 0.034f, 0.008f, 0.022f, 0.035f, 0.036f, 0.05f, 0.02f, 0.065f, 0.034f, 0.08f, 0.028f, 0.088f, 0, 0.088f);
            mb.Lathe(m, new Vector3(-0.044f, 0.03f, 0), Quaternion.Euler(0, 0, -90) * Quaternion.Euler(0, 0, 0), c, 14);
        }

        public static void Jar(MeshBuilder mb, Material glass, Material lid)
        {
            mb.Lathe(glass, Vector3.zero, Q0, P(0.03f, 0, 0.036f, 0.005f, 0.036f, 0.085f, 0.03f, 0.095f, 0.03f, 0.1f, 0, 0.1f), 16);
            mb.Lathe(lid, new Vector3(0, 0.097f, 0), Q0, P(0.032f, 0, 0.032f, 0.014f, 0, 0.014f), 16);
        }

        // ------------------------------------------------------------------ electrics

        /// <summary>Swiss T13 socket plate facing -Z (wall at +Z). gangs side by side.</summary>
        public static void Socket(MeshBuilder mb, int gangs)
        {
            var plate = ModelKit.Plastic("SocketPlateWhite", new Color(0.9f, 0.89f, 0.85f), 0.35f, 0.08f);
            var insert = ModelKit.Plastic("SocketInsert", new Color(0.82f, 0.81f, 0.77f), 0.25f, 0.1f);
            mb.RoundedBox(plate, Vector3.zero, new Vector3(0.075f * gangs + 0.008f, 0.083f, 0.012f), 0.006f, Q0, 2);
            var hex = new List<Vector2>();
            for (int i = 0; i < 6; i++) { float a = i * Mathf.PI / 3f + Mathf.PI / 6f; hex.Add(new Vector2(Mathf.Cos(a) * 0.021f, Mathf.Sin(a) * 0.021f)); }
            for (int g = 0; g < gangs; g++)
            {
                float x = (g - (gangs - 1) / 2f) * 0.075f;
                mb.Extrude(insert, hex, 0.003f, new Vector3(x, 0, -0.0065f), Q0);
                foreach (var hp in new[] { new Vector2(-0.0095f, 0.0035f), new Vector2(0.0095f, 0.0035f), new Vector2(0, -0.0065f) })
                    mb.Lathe(Hole, new Vector3(x + hp.x, hp.y, -0.0081f), Quaternion.Euler(-90, 0, 0), P(0.0026f, 0, 0.0026f, 0.0002f, 0, 0.0002f), 10);
            }
        }

        public static void PowerStrip(MeshBuilder mb)
        {
            var white = ModelKit.Plastic("SocketPlateWhite", new Color(0.9f, 0.89f, 0.85f), 0.35f, 0.08f);
            mb.RoundedBox(white, new Vector3(0, 0.02f, 0), new Vector3(0.36f, 0.04f, 0.06f), 0.012f, Q0, 2);
            for (int i = 0; i < 4; i++)
            {
                float x = -0.13f + i * 0.075f;
                mb.Lathe(ModelKit.Plastic("SocketInsert", new Color(0.82f, 0.81f, 0.77f), 0.25f, 0.1f), new Vector3(x, 0.04f, 0), Q0, P(0.02f, 0, 0.02f, 0.001f, 0, 0.001f), 6);
                foreach (var hp in new[] { new Vector2(-0.0095f, 0.0035f), new Vector2(0.0095f, 0.0035f), new Vector2(0, -0.0065f) })
                    mb.Lathe(Hole, new Vector3(x + hp.x, 0.0412f, hp.y), Q0, P(0.0026f, 0, 0.0026f, 0.0003f, 0, 0.0003f), 8);
            }
            mb.RoundedBox(ModelKit.Plastic("SwitchRed", new Color(0.75f, 0.1f, 0.08f), 0.5f, 0.05f), new Vector3(0.155f, 0.042f, 0), new Vector3(0.025f, 0.012f, 0.03f), 0.004f, Q0, 1);
            // two black plugs + cables
            for (int i = 0; i < 2; i++)
            {
                float x = -0.13f + i * 0.075f;
                mb.RoundedBox(BlackPlastic, new Vector3(x, 0.055f, 0), new Vector3(0.035f, 0.03f, 0.04f), 0.008f, Q0, 2);
                mb.Tube(BlackPlastic, MeshBuilder.Curve(new[] { new Vector3(x, 0.065f, 0.015f), new Vector3(x, 0.07f, 0.06f), new Vector3(x + 0.05f, 0.004f, 0.16f), new Vector3(x + 0.2f, 0.004f, 0.3f) }, 6), 0.0035f, 6);
            }
            mb.Tube(white, MeshBuilder.Curve(new[] { new Vector3(0.18f, 0.02f, 0), new Vector3(0.25f, 0.005f, 0.02f), new Vector3(0.5f, 0.004f, -0.05f), new Vector3(0.75f, 0.004f, 0.05f) }, 8), 0.004f, 6);
        }

        // ------------------------------------------------------------------ furniture

        public static void Radiator(MeshBuilder mb, float length)
        {
            var paint = Mat("RadiatorPaint", new Color(0.86f, 0.85f, 0.8f), 0.2f, 0.4f, 0.35f);
            var valve = ModelKit.Plastic("ValveWhite", new Color(0.92f, 0.92f, 0.9f), 0.4f);
            float h = 0.55f, y = 0.33f;
            foreach (float z in new[] { -0.025f, 0.025f })
            {
                mb.RoundedBox(paint, new Vector3(0, y, z), new Vector3(length, h, 0.018f), 0.008f, Q0, 2);
                int ribs = Mathf.RoundToInt(length / 0.033f);
                for (int i = 0; i < ribs; i++)
                    mb.RoundedBox(paint, new Vector3(-length / 2 + 0.0165f + i * 0.033f, y, z + Mathf.Sign(z) * 0.011f), new Vector3(0.016f, h - 0.04f, 0.006f), 0.003f, Q0, 1);
            }
            mb.Box(paint, new Vector3(0, y + h / 2 + 0.003f, 0), new Vector3(length - 0.01f, 0.006f, 0.06f), 0f);    // top grille
            for (int i = 0; i < Mathf.RoundToInt(length / 0.02f); i++) mb.Box(Hole, new Vector3(-length / 2 + 0.01f + i * 0.02f, y + h / 2 + 0.0062f, 0), new Vector3(0.008f, 0.001f, 0.045f), 0f);
            foreach (float s in new[] { -1f, 1f }) mb.RoundedBox(paint, new Vector3(s * (length / 2 + 0.004f), y, 0), new Vector3(0.008f, h, 0.07f), 0.003f, Q0, 1);
            // thermostatic valve with numbered head + supply pipe down to the floor
            var vx = length / 2 + 0.06f;
            mb.Tube(Steel, new[] { new Vector3(length / 2 - 0.02f, y + 0.2f, 0), new Vector3(vx, y + 0.2f, 0) }, 0.009f, 8);
            mb.Lathe(Steel, new Vector3(vx, y + 0.2f, 0), Q0, P(0.014f, -0.03f, 0.014f, 0.02f, 0, 0.02f), 10);
            mb.Lathe(valve, new Vector3(vx, y + 0.22f, 0), Q0, P(0.022f, 0, 0.024f, 0.01f, 0.024f, 0.055f, 0.02f, 0.062f, 0, 0.064f), 16);
            for (int k = 0; k < 8; k++) { float a = k * Mathf.PI / 4f; mb.Box(valve, new Vector3(vx + Mathf.Cos(a) * 0.024f, y + 0.25f, Mathf.Sin(a) * 0.024f), new Vector3(0.004f, 0.04f, 0.004f), 0f); }
            mb.Tube(Steel, new[] { new Vector3(vx, y + 0.17f, 0), new Vector3(vx, 0f, 0) }, 0.008f, 8, false);
            mb.Tube(Steel, new[] { new Vector3(-length / 2 + 0.02f, y - h / 2 + 0.02f, 0), new Vector3(-length / 2 - 0.05f, y - h / 2 + 0.02f, 0), new Vector3(-length / 2 - 0.05f, 0f, 0) }, 0.008f, 8, false);
            foreach (float s in new[] { -0.35f, 0.35f }) mb.Tube(Steel, new[] { new Vector3(s * length, y + h / 2 - 0.05f, 0.03f), new Vector3(s * length, y + h / 2 - 0.05f, 0.06f) }, 0.006f, 6);  // wall brackets
        }

        public static void Chair(MeshBuilder mb, Material m)
        {
            var leg = P(0.016f, 0, 0.018f, 0.01f, 0.014f, 0.2f, 0.016f, 0.42f, 0.017f, 0.44f, 0, 0.44f);
            foreach (var x in new[] { -0.18f, 0.18f }) foreach (var z in new[] { -0.18f, 0.18f })
                mb.Lathe(m, new Vector3(x, 0, z), Q0, leg, 10, true, false);
            mb.RoundedBox(m, new Vector3(0, 0.45f, 0), new Vector3(0.43f, 0.035f, 0.42f), 0.012f, Q0, 2);
            foreach (var x in new[] { -0.18f, 0.18f })
            {
                mb.Tube(m, new[] { new Vector3(x, 0.15f, -0.18f), new Vector3(x, 0.15f, 0.18f) }, 0.008f, 8);
                // back posts, slightly raked
                mb.RoundedBox(m, new Vector3(x, 0.68f, 0.195f), new Vector3(0.032f, 0.46f, 0.028f), 0.01f, Quaternion.Euler(-6, 0, 0), 2);
            }
            mb.Tube(m, new[] { new Vector3(-0.18f, 0.12f, 0), new Vector3(0.18f, 0.12f, 0) }, 0.007f, 8);
            // curved back rail
            for (int i = 0; i < 2; i++)
            {
                var c = new List<Vector3>();
                for (int k = 0; k <= 8; k++) { float t = k / 8f; float x = -0.18f + t * 0.36f; c.Add(new Vector3(x, 0.84f - i * 0.16f, 0.215f + Mathf.Sin(t * Mathf.PI) * 0.025f)); }
                mb.Tube(m, c, i == 0 ? 0.02f : 0.012f, 8);
            }
        }

        public static void Table(MeshBuilder mb, Vector3 size, Material top, Material legs)
        {
            mb.RoundedBox(top, new Vector3(0, size.y - 0.015f, 0), new Vector3(size.x, 0.03f, size.z), 0.006f, Q0, 2);
            foreach (var x in new[] { -1, 1 })
            {
                mb.RoundedBox(legs, new Vector3(x * (size.x / 2 - 0.05f), size.y - 0.06f, 0), new Vector3(0.025f, 0.05f, size.z - 0.12f), 0.004f, Q0, 1);
                foreach (var z in new[] { -1, 1 })
                {
                    var p = new Vector3(x * (size.x / 2 - 0.04f), 0, z * (size.z / 2 - 0.04f));
                    mb.RoundedBox(legs, p + Vector3.up * (size.y / 2), new Vector3(0.04f, size.y - 0.04f, 0.04f), 0.006f, Q0, 2);
                    mb.Lathe(BlackPlastic, p, Q0, P(0.018f, 0, 0.018f, 0.012f, 0, 0.012f), 10);
                }
            }
            foreach (var z in new[] { -1, 1 })
                mb.RoundedBox(legs, new Vector3(0, size.y - 0.06f, z * (size.z / 2 - 0.05f)), new Vector3(size.x - 0.12f, 0.05f, 0.025f), 0.004f, Q0, 1);
        }

        public static void Shoe(MeshBuilder mb, Material upper, Material sole, Vector3 at, float yaw)
        {
            var rot = Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(0, -90, 0);   // outline X → local +Z (toe forward)
            var o = new List<Vector2>
            {
                new Vector2(-0.14f, 0.022f), new Vector2(0.135f, 0.022f), new Vector2(0.142f, 0.035f), new Vector2(0.13f, 0.055f), new Vector2(0.095f, 0.07f),
                new Vector2(0.04f, 0.085f), new Vector2(-0.02f, 0.1f), new Vector2(-0.07f, 0.115f), new Vector2(-0.11f, 0.12f), new Vector2(-0.135f, 0.11f), new Vector2(-0.145f, 0.07f),
            };
            mb.Extrude(upper, o, 0.09f, at, rot);
            var s = new List<Vector2> { new Vector2(-0.147f, 0), new Vector2(0.14f, 0), new Vector2(0.148f, 0.012f), new Vector2(0.142f, 0.024f), new Vector2(-0.146f, 0.024f) };
            mb.Extrude(sole, s, 0.096f, at, rot);
            // laces: a few tubes over the instep
            for (int i = 0; i < 4; i++)
            {
                float x = 0.06f - i * 0.025f, y = 0.077f + i * 0.007f;
                var a = at + rot * new Vector3(x, y, -0.03f); var b = at + rot * new Vector3(x, y + 0.004f, 0.03f);
                mb.Tube(sole, new[] { a, b }, 0.0025f, 5);
            }
        }

        public static void SoftBox(MeshBuilder mb, Material m, Vector3 c, Vector3 size, Quaternion rot)
            => mb.RoundedBox(m, c, size, Mathf.Min(size.x, Mathf.Min(size.y, size.z)) * 0.45f, rot, 3);

        public static void Leaf(MeshBuilder mb, Material m, Vector3 at, Quaternion rot, float len, float w)
        {
            var o = new List<Vector2>();
            for (int i = 0; i <= 8; i++) { float t = i / 8f; o.Add(new Vector2(Mathf.Sin(t * Mathf.PI) * w * 0.5f, t * len)); }
            for (int i = 7; i >= 1; i--) { float t = i / 8f; o.Add(new Vector2(-Mathf.Sin(t * Mathf.PI) * w * 0.5f, t * len)); }
            mb.Extrude(m, o, 0.002f, at, rot);
        }

        // ------------------------------------------------------------------ keys

        /// <summary>Flat key lying in the XZ plane, bow at the origin, blade along +X. Real bitting on the top edge.</summary>
        public static void Key(MeshBuilder mb, Material m, Vector3 at, float yaw, int seed, Material capMat = null)
        {
            var rnd = new System.Random(seed);
            var o = new List<Vector2>();
            // bow (rounded head), 24 mm
            for (int i = 0; i <= 12; i++) { float a = Mathf.PI * 0.35f + i / 12f * Mathf.PI * 1.3f; o.Add(new Vector2(Mathf.Cos(a) * 0.012f - 0.004f, Mathf.Sin(a) * 0.012f)); }
            // shoulder + blade bottom
            o.Add(new Vector2(0.008f, -0.0045f)); o.Add(new Vector2(0.046f, -0.0045f)); o.Add(new Vector2(0.05f, -0.001f));
            // bitting (cuts) going back along the top edge
            float x = 0.048f;
            while (x > 0.012f) { float d = 0.001f + (float)rnd.NextDouble() * 0.0028f; o.Add(new Vector2(x, 0.0045f - d)); x -= 0.0022f; o.Add(new Vector2(x, 0.0045f - d)); x -= 0.0018f; o.Add(new Vector2(x, 0.0045f)); }
            o.Add(new Vector2(0.008f, 0.0045f));
            var rot = Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(90, 0, 0);
            mb.Extrude(m, o, 0.0022f, at, rot);
            // hole through the bow (dark disc on both faces) and an optional plastic cap
            mb.Lathe(Hole, at + Quaternion.Euler(0, yaw, 0) * new Vector3(-0.009f, 0, 0), Q0, P(0.0028f, -0.0013f, 0.0028f, 0.0013f, 0, 0.0013f), 10, true, true);
            if (capMat) mb.RoundedBox(capMat, at + Quaternion.Euler(0, yaw, 0) * new Vector3(-0.002f, 0, 0), new Vector3(0.026f, 0.005f, 0.026f), 0.0024f, Quaternion.Euler(0, yaw, 0), 2);
        }

        /// <summary>Split ring (flat torus) at the origin.</summary>
        public static void Ring(MeshBuilder mb, Material m, Vector3 at, float r = 0.013f)
        {
            var c = new List<Vector3>();
            for (int i = 0; i <= 24; i++) { float a = i / 24f * Mathf.PI * 2f * 1.06f; c.Add(at + new Vector3(Mathf.Cos(a) * r, 0.0012f + (i / 24f) * 0.0012f, Mathf.Sin(a) * r)); }
            mb.Tube(m, c, 0.0011f, 6);
        }

        public static void Keyring(MeshBuilder mb, Material fob)
        {
            Ring(mb, KeySteel, Vector3.zero);
            Key(mb, KeySteel, new Vector3(0.022f, 0.001f, -0.004f), -15f, 11, ModelKit.Plastic("KeyCapBlue", new Color(0.15f, 0.3f, 0.7f), 0.45f));
            Key(mb, KeySteel, new Vector3(0.018f, 0.0035f, 0.012f), 28f, 23, ModelKit.Plastic("KeyCapRed", new Color(0.75f, 0.12f, 0.1f), 0.45f));
            Key(mb, Brass, new Vector3(-0.004f, 0.0024f, 0.02f), 95f, 37);
            Key(mb, KeySteel, new Vector3(-0.02f, 0.0012f, -0.008f), 200f, 41);
            // leather fob with metal loop
            mb.RoundedBox(fob, new Vector3(-0.012f, 0.0025f, -0.03f), new Vector3(0.026f, 0.005f, 0.05f), 0.0024f, Quaternion.Euler(0, 20f, 0), 2);
            mb.Lathe(Steel, new Vector3(-0.004f, 0.005f, -0.01f), Q0, P(0.004f, 0, 0.004f, 0.001f, 0, 0.001f), 10);
        }

        // ------------------------------------------------------------------ desk computer (front = +Z)

        public static void Monitor(MeshBuilder mb, Material shell)
        {
            mb.Lathe(shell, Vector3.zero, Q0, P(0.11f, 0, 0.11f, 0.008f, 0.1f, 0.016f, 0.03f, 0.02f, 0, 0.02f), 24);   // foot
            mb.RoundedBox(shell, new Vector3(0, 0.11f, -0.035f), new Vector3(0.06f, 0.2f, 0.025f), 0.01f, Quaternion.Euler(-8, 0, 0), 2);  // neck
            mb.RoundedBox(shell, new Vector3(0, 0.25f, -0.03f), new Vector3(0.34f, 0.24f, 0.05f), 0.02f, Q0, 2);         // back housing
            mb.RoundedBox(shell, new Vector3(0, 0.25f, 0), new Vector3(0.44f, 0.34f, 0.026f), 0.01f, Q0, 2);           // bezel
            mb.RoundedBox(DarkPlastic, new Vector3(0, 0.25f, 0.0125f), new Vector3(0.405f, 0.3f, 0.004f), 0.003f, Q0, 1); // screen recess
            for (int i = 0; i < 4; i++) mb.RoundedBox(shell, new Vector3(0.1f + i * 0.022f, 0.093f, 0.0135f), new Vector3(0.014f, 0.006f, 0.004f), 0.002f, Q0, 1);
            mb.Lathe(ModelKit.Plastic("LedGreen", new Color(0.2f, 0.9f, 0.3f), 0.6f), new Vector3(0.19f, 0.093f, 0.012f), Quaternion.Euler(90, 0, 0), P(0.003f, 0, 0.003f, 0.002f, 0, 0.002f), 8);
            for (int i = 0; i < 9; i++) mb.Box(Hole, new Vector3(-0.12f + i * 0.03f, 0.35f, -0.056f), new Vector3(0.018f, 0.004f, 0.002f), 0f);  // vents
            mb.Tube(BlackPlastic, MeshBuilder.Curve(new[] { new Vector3(0.02f, 0.2f, -0.055f), new Vector3(0.03f, 0.08f, -0.09f), new Vector3(0.06f, 0.004f, -0.14f), new Vector3(0.2f, 0.004f, -0.2f) }, 6), 0.004f, 6);
        }

        public static void Keyboard(MeshBuilder mb, Material shell, Material keys)
        {
            mb.RoundedBox(shell, new Vector3(0, 0.012f, 0), new Vector3(0.45f, 0.022f, 0.16f), 0.006f, Quaternion.Euler(3, 0, 0), 2);
            int[] perRow = { 13, 13, 12, 12, 8 };
            for (int r = 0; r < 5; r++)
            {
                float z = 0.055f - r * 0.026f, y = 0.026f + r * 0.0012f;
                float x0 = -0.21f + r * 0.004f;
                for (int c = 0; c < perRow[r]; c++)
                {
                    float w = (r == 4 && c == 3) ? 0.115f : (r == 2 && c == 0) ? 0.03f : 0.019f;   // space bar, caps lock
                    mb.RoundedBox(keys, new Vector3(x0 + w / 2, y, -z), new Vector3(w, 0.009f, 0.019f), 0.0025f, Quaternion.Euler(3, 0, 0), 1);
                    x0 += w + 0.0065f;
                }
                for (int c = 0; c < 4; c++) mb.RoundedBox(keys, new Vector3(0.143f + c * 0.0245f, y, -z), new Vector3(0.019f, 0.009f, 0.019f), 0.0025f, Quaternion.Euler(3, 0, 0), 1);  // numpad
            }
            for (int c = 0; c < 12; c++) mb.RoundedBox(keys, new Vector3(-0.2f + c * 0.0255f, 0.025f, -0.072f + 0.0f), new Vector3(0.019f, 0.007f, 0.013f), 0.002f, Quaternion.Euler(3, 0, 0), 1);  // F-row
            mb.Tube(DarkPlastic, MeshBuilder.Curve(new[] { new Vector3(0, 0.012f, -0.08f), new Vector3(0.01f, 0.006f, -0.12f), new Vector3(0.05f, 0.004f, -0.2f), new Vector3(0.04f, 0.004f, -0.3f) }, 6), 0.0035f, 6);
        }

        public static void Mouse(MeshBuilder mb, Material shell)
        {
            mb.RoundedBox(shell, new Vector3(0, 0.014f, 0), new Vector3(0.062f, 0.028f, 0.105f), 0.024f, Q0, 4);
            mb.Box(Hole, new Vector3(0, 0.0275f, 0.03f), new Vector3(0.002f, 0.002f, 0.045f), 0f);
            mb.Lathe(DarkPlastic, new Vector3(-0.003f, 0.027f, 0.032f), Quaternion.Euler(0, 0, -90), P(0.006f, 0, 0.006f, 0.006f, 0, 0.006f), 10);
            mb.Tube(DarkPlastic, MeshBuilder.Curve(new[] { new Vector3(0, 0.01f, 0.052f), new Vector3(0, 0.004f, 0.09f), new Vector3(0.03f, 0.004f, 0.16f), new Vector3(0.02f, 0.004f, 0.25f) }, 6), 0.0028f, 6);
        }

        public static void Tower(MeshBuilder mb, Material shell)
        {
            mb.RoundedBox(shell, new Vector3(0, 0.22f, 0), new Vector3(0.19f, 0.43f, 0.45f), 0.012f, Q0, 2);
            mb.RoundedBox(shell, new Vector3(0, 0.22f, 0.226f), new Vector3(0.185f, 0.42f, 0.012f), 0.006f, Q0, 2);   // front bezel
            for (int i = 0; i < 2; i++)
            {
                mb.RoundedBox(shell, new Vector3(0, 0.39f - i * 0.05f, 0.233f), new Vector3(0.15f, 0.042f, 0.004f), 0.003f, Q0, 1);   // 5.25" bays
                mb.Box(Hole, new Vector3(0, 0.39f - i * 0.05f, 0.2352f), new Vector3(0.12f, 0.004f, 0.001f), 0f);
            }
            mb.RoundedBox(shell, new Vector3(0, 0.28f, 0.233f), new Vector3(0.1f, 0.026f, 0.004f), 0.003f, Q0, 1);      // floppy
            mb.Box(Hole, new Vector3(0, 0.282f, 0.2352f), new Vector3(0.08f, 0.003f, 0.001f), 0f);
            mb.Lathe(shell, new Vector3(0, 0.18f, 0.232f), Quaternion.Euler(90, 0, 0), P(0.016f, 0, 0.016f, 0.005f, 0.013f, 0.008f, 0, 0.008f), 16);  // power button
            mb.Lathe(ModelKit.Plastic("LedGreen", new Color(0.2f, 0.9f, 0.3f), 0.6f), new Vector3(-0.05f, 0.18f, 0.232f), Quaternion.Euler(90, 0, 0), P(0.003f, 0, 0.003f, 0.002f, 0, 0.002f), 8);
            for (int i = 0; i < 10; i++) mb.Box(Hole, new Vector3(0, 0.03f + i * 0.008f, 0.2332f), new Vector3(0.14f, 0.003f, 0.001f), 0f);   // intake slots
            foreach (float y in new[] { 0f, 0f }) { }
            foreach (var x in new[] { -0.07f, 0.07f }) foreach (var z in new[] { -0.19f, 0.19f })
                mb.Lathe(BlackPlastic, new Vector3(x, -0.004f, z), Q0, P(0.012f, 0, 0.012f, 0.008f, 0, 0.008f), 8);
        }

        public static void Speaker(MeshBuilder mb, Material shell)
        {
            mb.RoundedBox(shell, new Vector3(0, 0.09f, 0), new Vector3(0.1f, 0.18f, 0.1f), 0.008f, Q0, 2);
            mb.Lathe(DarkPlastic, new Vector3(0, 0.07f, 0.05f), Quaternion.Euler(90, 0, 0), P(0.036f, 0, 0.036f, 0.003f, 0.03f, 0.004f, 0.014f, 0.003f, 0, 0.003f), 18);
            mb.Lathe(BlackPlastic, new Vector3(0, 0.07f, 0.05f), Quaternion.Euler(90, 0, 0), P(0.012f, 0.003f, 0.01f, 0.007f, 0, 0.0085f), 14, false, false);
            mb.Lathe(DarkPlastic, new Vector3(0, 0.145f, 0.05f), Quaternion.Euler(90, 0, 0), P(0.012f, 0, 0.012f, 0.002f, 0, 0.004f), 12);
        }

        // ------------------------------------------------------------------ kitchen

        public static void Kettle(MeshBuilder mb, Material body)
        {
            mb.Lathe(DarkPlastic, Vector3.zero, Q0, P(0.08f, 0, 0.08f, 0.018f, 0, 0.018f), 20);                    // base
            mb.Lathe(body, new Vector3(0, 0.018f, 0), Q0, P(0.075f, 0, 0.078f, 0.01f, 0.074f, 0.12f, 0.06f, 0.18f, 0.058f, 0.19f, 0, 0.192f), 20);
            mb.Lathe(DarkPlastic, new Vector3(0, 0.208f, 0), Q0, P(0.045f, 0, 0.045f, 0.006f, 0.02f, 0.012f, 0, 0.012f), 16);  // lid
            mb.Tube(body, MeshBuilder.Curve(new[] { new Vector3(-0.06f, 0.18f, 0), new Vector3(-0.115f, 0.17f, 0), new Vector3(-0.12f, 0.09f, 0), new Vector3(-0.075f, 0.05f, 0) }, 6), 0.012f, 8);
            var spout = new List<Vector3> { new Vector3(0.065f, 0.15f, 0), new Vector3(0.09f, 0.175f, 0), new Vector3(0.105f, 0.19f, 0) };
            mb.Tube(body, spout, 0.012f, 8);
            mb.RoundedBox(ModelKit.Plastic("KettleWindow", new Color(0.4f, 0.55f, 0.65f), 0.8f), new Vector3(0, 0.1f, 0.072f), new Vector3(0.025f, 0.09f, 0.008f), 0.004f, Q0, 1);
        }

        public static void Pan(MeshBuilder mb)
        {
            var coat = ModelKit.Plastic("PanCoating", new Color(0.07f, 0.07f, 0.075f), 0.35f, 0.15f);
            mb.Lathe(coat, Vector3.zero, Q0, P(0.1f, 0, 0.11f, 0.004f, 0.13f, 0.045f, 0.133f, 0.048f, 0.127f, 0.047f, 0.106f, 0.01f, 0, 0.009f), 28);
            mb.Lathe(ModelKit.Plastic("OldOil", new Color(0.35f, 0.25f, 0.08f), 0.9f), new Vector3(0, 0.012f, 0), Q0, P(0.1f, 0, 0, 0), 20);
            mb.RoundedBox(BlackPlastic, new Vector3(0, 0.05f, 0.22f), new Vector3(0.03f, 0.022f, 0.18f), 0.009f, Quaternion.Euler(-8, 0, 0), 2);
            mb.RoundedBox(Steel, new Vector3(0, 0.046f, 0.14f), new Vector3(0.026f, 0.012f, 0.03f), 0.004f, Q0, 1);
        }

        public static void DishRack(MeshBuilder mb, Material plate)
        {
            var wire = ModelKit.Plastic("RackWireWhite", new Color(0.88f, 0.88f, 0.86f), 0.4f);
            mb.RoundedBox(ModelKit.Plastic("DripTrayGrey", new Color(0.6f, 0.62f, 0.62f), 0.5f), new Vector3(0, 0.008f, 0), new Vector3(0.32f, 0.016f, 0.42f), 0.006f, Q0, 1);
            for (int i = 0; i < 7; i++) { float z = -0.18f + i * 0.06f; mb.Tube(wire, new[] { new Vector3(-0.15f, 0.03f, z), new Vector3(0.15f, 0.03f, z) }, 0.0035f, 6); }
            foreach (float x in new[] { -0.15f, 0.15f }) mb.Tube(wire, new[] { new Vector3(x, 0.03f, -0.19f), new Vector3(x, 0.03f, 0.19f) }, 0.0035f, 6);
            for (int i = 0; i < 9; i++) { float z = -0.16f + i * 0.04f; mb.Tube(wire, new[] { new Vector3(-0.04f, 0.03f, z), new Vector3(-0.04f, 0.12f, z) }, 0.003f, 5); mb.Tube(wire, new[] { new Vector3(0.04f, 0.03f, z), new Vector3(0.04f, 0.1f, z) }, 0.003f, 5); }
            for (int i = 0; i < 5; i++) Plate(mb, plate, new Vector3(0.0f, 0.13f, -0.12f + i * 0.045f), Quaternion.Euler(80, 0, 0), 0.1f);
        }

        public static void Toaster(MeshBuilder mb, Material shell)
        {
            mb.RoundedBox(shell, new Vector3(0, 0.09f, 0), new Vector3(0.27f, 0.18f, 0.15f), 0.04f, Q0, 3);
            foreach (float z in new[] { -0.028f, 0.028f }) mb.Box(Hole, new Vector3(0, 0.1805f, z), new Vector3(0.2f, 0.002f, 0.025f), 0f);
            mb.RoundedBox(BlackPlastic, new Vector3(0.14f, 0.12f, 0), new Vector3(0.02f, 0.02f, 0.03f), 0.006f, Q0, 1);
        }

        // ------------------------------------------------------------------ lighting

        public static void RiceLamp(MeshBuilder mb, Material shade, float drop)
        {
            mb.Tube(BlackPlastic, new[] { new Vector3(0, 0, 0), new Vector3(0, -drop, 0) }, 0.003f, 6);
            mb.Lathe(DarkPlastic, Vector3.zero, Q0, P(0.04f, -0.012f, 0.04f, 0, 0, 0), 14, true, false);
            var prof = new List<Vector2>();
            for (int i = 0; i <= 14; i++) { float t = i / 14f; float a = t * Mathf.PI; float r = Mathf.Sin(a) * 0.18f; if (i == 0 || i == 14) r = 0.035f; prof.Add(new Vector2(r * (1f + 0.02f * Mathf.Sin(t * 40f)), -drop - 0.36f + t * 0.33f)); }
            mb.Lathe(shade, Vector3.zero, Q0, prof, 24, false, false);
        }

        public static void Bulb(MeshBuilder mb, Material glow)
        {
            mb.Lathe(Steel, Vector3.zero, Q0, P(0.012f, -0.028f, 0.014f, -0.025f, 0.014f, 0f), 12);
            mb.Lathe(glow, Vector3.zero, Q0, P(0, -0.11f, 0.02f, -0.105f, 0.03f, -0.09f, 0.03f, -0.075f, 0.016f, -0.04f, 0.012f, -0.025f), 16, false, false);
        }
    }
}
