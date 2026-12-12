using System.Collections.Generic;
using UnityEngine;

namespace NightShift.EditorTools.Village
{
    /// <summary>
    /// Product label textures (128 px) with fictional brand names printed in a 3x5 pixel font, layout variants per
    /// packaging style, flavour lines, barcodes and print wear. Styles: 0 bag/box, 1 bottle, 2 can, 3 cigarette pack,
    /// 4 carton/jug.
    /// </summary>
    public static partial class VillageBuilder
    {
        private static readonly Dictionary<char, string> Glyph = new Dictionary<char, string>
        {
            {'A',"010101111101101"},{'B',"110101110101110"},{'C',"011100100100011"},{'D',"110101101101110"},{'E',"111100110100111"},
            {'F',"111100110100100"},{'G',"011100101101011"},{'H',"101101111101101"},{'I',"111010010010111"},{'J',"001001001101010"},
            {'K',"101101110101101"},{'L',"100100100100111"},{'M',"101111111101101"},{'N',"110101101101101"},{'O',"010101101101010"},
            {'P',"110101110100100"},{'Q',"010101101111011"},{'R',"110101110101101"},{'S',"011100010001110"},{'T',"111010010010010"},
            {'U',"101101101101111"},{'V',"101101101101010"},{'W',"101101111111101"},{'X',"101101010101101"},{'Y',"101101010010010"},
            {'Z',"111001010100111"},{'0',"111101101101111"},{'1',"010110010010111"},{'2',"110001010100111"},{'3',"110001010001110"},
            {'4',"101101111001001"},{'5',"111100110001110"},{'6',"011100111101111"},{'7',"111001010010010"},{'8',"111101111101111"},
            {'9',"111101111001110"},{'.',"000000000000010"},{'-',"000000111000000"},{'%',"101001010100101"},{' ',"000000000000000"},
        };

        // fictional brands (none of these are real product names we know of)
        private static readonly (string key, string brand, string line)[] Brands =
        {
            ("Water1","QUELLA","STILL"),("Water2","SEEBLAU","PRICKELND"),("ColaZero","KOLA 0","ZERO"),("Cola","KOLA","CLASSIC"),("Lemon","LIMMO","ZITRONE"),
            ("Energy3","FUEGO","MANGO"),("Energy2","BLITZ","ORIGINAL"),("Energy","VOLT","ENERGY"),("BeerCan2","SEE LAGER","5.0%"),("BeerCan","RIGI BRAEU","HELL 4.8%"),
            ("IceTea","EISTEE","PFIRSICH"),("Milk","MILCHLI","DRINK"),("ChipsPaprika","KNUSPI","PAPRIKA"),("ChipsSalt","KNUSPI","NATURE"),("ChipsCheese","CHRUSPI","KAESE"),
            ("Nachos","NACHITO","CHILI"),("Pretzels","BRETZELI","SALZ"),("ChocMilk","BERGLI","MILCH"),("ChocDark","BERGLI","NOIR 70%"),("ChocNut","BERGLI","NUSS"),
            ("ChocWhite","BERGLI","WEISS"),("Bar1","ZACK","KARAMELL"),("Bar2","HONIGLI","NUSS"),("Bar3","MUESLO","APFEL"),("Noodles1","NUDLI","HUHN"),
            ("Noodles2","NUDLI","GEMUESE"),("Soup","SUPPLI","TOMATE"),("Biscuit1","GUETZLI","BUTTER"),("Biscuit2","CHNUSPER","SCHOKO"),("Biscuit3","MAILAENDERLI","ZITRONE"),
            ("MotorOil2","TURBOL","10W-40"),("MotorOil","TURBOL","5W-30"),("Coolant","FROSTEX","-30"),("Batteries","VOLTA","AA X4"),("Lighters","FLAMMO","X5"),
            ("WasherWinter","KLARSICHT","WINTER"),("Washer","KLARSICHT","SOMMER"),("Tissues","SOFTLI","X10"),("KitchenRoll","WISCH","X4"),("Charcoal","GLUET","3 KG"),
            ("Firelighter","ANZUENDI","X32"),("Muesli","ZMORGE","MUESLI"),("Cornflakes","ZMORGE","FLAKES"),("Gum1","CHAEU","MINT"),("Gum2","CHAEU","BEERE"),
            ("Mints","FRISCHLI","MINT"),("CigBlue","RIDGE","BLUE"),("CigRed","RIDGE","RED"),("CigGold","AURUM","GOLD"),("CigWhite","LUCE","SILVER"),("CigBlack","NOIR","BLACK"),
            ("IceVanilla","GLACELI","VANILLE"),("IceStraw","GLACELI","ERDBEER"),("IceChoc","GLACELI","SCHOKO"),
        };

        private static (string brand, string line) BrandFor(string name)
        {
            foreach (var b in Brands) if (name.StartsWith(b.key)) return (b.brand, b.line);
            return (name.ToUpperInvariant(), "");
        }

        /// <summary>Draws text (A-Z 0-9 . - %) with pixel scale sc, centred at (cx, cy). Returns the text width.</summary>
        private static int DrawText(Color[] px, int S, string text, int cx, int cy, int sc, Color c, bool shadow = false)
        {
            text = text.ToUpperInvariant();
            int w = text.Length * 4 * sc - sc;
            int x0 = cx - w / 2, y0 = cy + (5 * sc) / 2;   // y0 = top row (texture y grows upwards)
            for (int pass = shadow ? 0 : 1; pass < 2; pass++)
            {
                int off = pass == 0 ? sc / 2 + 1 : 0;
                var col = pass == 0 ? new Color(0, 0, 0, 1) * 0.25f + c * 0f : c;
                for (int i = 0; i < text.Length; i++)
                {
                    if (!Glyph.TryGetValue(text[i], out var g)) continue;
                    for (int r = 0; r < 5; r++)
                    for (int k = 0; k < 3; k++)
                    {
                        if (g[r * 3 + k] != '1') continue;
                        for (int dy = 0; dy < sc; dy++)
                        for (int dx = 0; dx < sc; dx++)
                        {
                            int x = x0 + i * 4 * sc + k * sc + dx + off, y = y0 - r * sc - dy - off;
                            if (x < 0 || y < 0 || x >= S || y >= S) continue;
                            px[y * S + x] = pass == 0 ? Color.Lerp(px[y * S + x], Color.black, 0.45f) : col;
                        }
                    }
                }
            }
            return w;
        }

        private static int FitScale(string text, int maxW, int maxSc)
        {
            for (int sc = maxSc; sc > 1; sc--) if (text.Length * 4 * sc - sc <= maxW) return sc;
            return 1;
        }

        private static float Lum(Color c) => c.r * 0.3f + c.g * 0.59f + c.b * 0.11f;

        private static Material PackLabel(string name, Color baseC, Color accent, int style)
        {
            const int S = 128;
            var (brand, line) = BrandFor(name);
            var px = new Color[S * S];
            var rnd = new System.Random(name.GetHashCode());
            int variant = rnd.Next(3);
            Color white = new Color(0.94f, 0.93f, 0.9f), ink = new Color(0.07f, 0.07f, 0.08f);
            Color OnText(Color bg) => Lum(bg) > 0.55f ? ink : white;
            void Fill(System.Func<int, int, Color> f) { for (int y = 0; y < S; y++) for (int x = 0; x < S; x++) px[y * S + x] = f(x, y); }
            void Rect(int x0, int y0, int x1, int y1, Color c) { for (int y = Mathf.Max(0, y0); y < Mathf.Min(S, y1); y++) for (int x = Mathf.Max(0, x0); x < Mathf.Min(S, x1); x++) px[y * S + x] = c; }
            void Ellipse(int cx, int cy, int rx, int ry, Color c) { for (int y = cy - ry; y <= cy + ry; y++) for (int x = cx - rx; x <= cx + rx; x++) { if (x < 0 || y < 0 || x >= S || y >= S) continue; float ex = (x - cx) / (float)rx, ey = (y - cy) / (float)ry; if (ex * ex + ey * ey <= 1f) px[y * S + x] = c; } }
            void Barcode(int x0, int y0) { Rect(x0 - 2, y0 - 2, x0 + 24, y0 + 14, white); for (int i = 0; i < 22; i++) if (rnd.Next(3) > 0) Rect(x0 + i, y0, x0 + i + 1, y0 + 12, ink); }

            switch (style)
            {
                case 1: // bottle: liquid/plastic body, label band, cap
                {
                    Fill((x, y) => baseC * (0.75f + 0.35f * Mathf.Abs(Mathf.Sin(x * 0.11f))) );
                    Color band = variant == 1 ? accent : white;
                    Rect(0, 38, S, 84, band);
                    Rect(0, 38, S, 41, accent * 0.8f); Rect(0, 81, S, 84, accent * 0.8f);
                    if (variant == 2) for (int x = 0; x < S; x++) for (int y = 41; y < 81; y++) if ((x + y) % 32 < 6) px[y * S + x] = Color.Lerp(band, accent, 0.5f);
                    int sc = FitScale(brand, 58, 3);
                    DrawText(px, S, brand, 64, 66, sc, band == white ? accent * 0.9f : OnText(band));
                    if (line.Length > 0) DrawText(px, S, line, 64, 50, 1, OnText(band));
                    Rect(0, 112, S, S, accent);                       // cap
                    for (int x = 0; x < S; x += 4) Rect(x, 112, x + 1, S, accent * 0.7f);   // cap ridges
                    break;
                }
                case 2: // can: metal rims, swoosh, vertical brand
                {
                    Fill((x, y) => baseC * (0.85f + 0.2f * Mathf.Sin(x * 0.05f)));
                    for (int y = 0; y < S; y++) for (int x = 0; x < S; x++) if (Mathf.Abs((x - y * 0.7f - variant * 20) % 64) < 14) px[y * S + x] = accent;
                    Rect(0, 0, S, 7, new Color(0.72f, 0.73f, 0.75f)); Rect(0, 119, S, S, new Color(0.78f, 0.79f, 0.8f));
                    int sc = FitScale(brand, 58, 3);
                    DrawText(px, S, brand, 64, 70, sc, OnText(baseC), true);
                    if (line.Length > 0) DrawText(px, S, line, 64, 50, 2 > FitScale(line, 56, 2) ? 1 : 2, OnText(baseC));
                    Barcode(96, 16);
                    break;
                }
                case 3: // cigarette pack: white top with brand, coloured base, black health warning
                {
                    Fill((x, y) => baseC);
                    Rect(0, 64, S, S, white);
                    Rect(6, 70, 122, 74, baseC); Rect(6, 118, 122, 122, baseC);
                    DrawText(px, S, brand, 64, 96, FitScale(brand, 100, 4), ink);
                    if (line.Length > 0) DrawText(px, S, line, 64, 80, 2, baseC * 0.8f);
                    Rect(4, 6, 124, 46, ink);
                    DrawText(px, S, "RAUCHEN", 64, 34, 2, white);
                    DrawText(px, S, "IST TOEDLICH", 64, 18, 2, white);
                    break;
                }
                case 4: // carton / jug: white panel top, accent bands
                {
                    Fill((x, y) => baseC * (0.9f + 0.12f * y / S));
                    Rect(0, 0, S, 20, accent * 0.9f);
                    Ellipse(64, 74, 54, 30, white);
                    int sc = FitScale(brand, 96, 3);
                    DrawText(px, S, brand, 64, 80, sc, accent * 0.85f);
                    if (line.Length > 0) DrawText(px, S, line, 64, 60, 2 > FitScale(line, 90, 2) ? 1 : 2, ink);
                    Rect(0, 112, S, S, accent);
                    Barcode(10, 26);
                    break;
                }
                default: // bag / box: three layouts
                {
                    Fill((x, y) => Color.Lerp(baseC * 0.8f, baseC * 1.1f, y / (float)S));
                    if (variant == 0)
                    {
                        Rect(0, 104, S, S, accent);
                        Ellipse(64, 72, 56, 24, white);
                        DrawText(px, S, brand, 64, 74, FitScale(brand, 100, 3), accent * 0.85f);
                        Ellipse(64, 30, 26, 18, Color.Lerp(accent, baseC, 0.4f) * 1.1f);          // "product photo"
                        for (int k = 0; k < 40; k++) { int x = 40 + rnd.Next(48), y = 16 + rnd.Next(28); Ellipse(x, y, 2, 2, Color.Lerp(accent, white, (float)rnd.NextDouble() * 0.5f)); }
                    }
                    else if (variant == 1)
                    {
                        for (int y = 0; y < S; y++) for (int x = 0; x < S; x++) if (Mathf.Abs(y - 64 - (x - 64) * 0.35f) < 18) px[y * S + x] = accent;
                        DrawText(px, S, brand, 64, 66, FitScale(brand, 104, 3), OnText(accent), true);
                        Ellipse(100, 108, 16, 12, white);
                        DrawText(px, S, "NEU", 100, 108, 2, new Color(0.8f, 0.1f, 0.1f));
                    }
                    else
                    {
                        Ellipse(64, 76, 38, 38, accent);
                        Ellipse(64, 76, 32, 32, white);
                        DrawText(px, S, brand, 64, 78, FitScale(brand, 60, 3), accent * 0.85f);
                        Rect(0, 0, S, 14, accent);
                    }
                    if (line.Length > 0) DrawText(px, S, line, 64, variant == 0 ? 96 : 26, 2 > FitScale(line, 100, 2) ? 1 : 2, OnText(variant == 0 ? baseC : baseC));
                    break;
                }
            }
            // print wear + fine noise
            for (int i = 0; i < px.Length; i++)
            {
                float n = ((float)rnd.NextDouble() - 0.5f) * 0.05f;
                var c = px[i]; px[i] = new Color(Mathf.Clamp01(c.r + n), Mathf.Clamp01(c.g + n), Mathf.Clamp01(c.b + n), 1f);
            }
            var tex = new Texture2D(S, S, TextureFormat.RGB24, true);
            tex.SetPixels(px); tex.Apply();
            var saved = SaveTex("Pack_" + name, tex);
            return TexMat("Pack_" + name, saved, style == 1 || style == 2 ? 0.6f : 0.35f, Vector2.one);
        }
    }
}
