using System.Collections.Generic;

namespace NightShift.Shift
{
    public struct ShopItem
    {
        public string name;
        public float price;
        public ShopItem(string n, float p) { name = n; price = p; }
        public override string ToString() => $"{name}  {price:0.00}";
    }

    /// <summary>What the Rigiblick sells (fictional brands, Swiss prices in CHF).</summary>
    public static class ShopCatalog
    {
        public static readonly Dictionary<string, ShopItem> Items = new Dictionary<string, ShopItem>
        {
            { "energy",    new ShopItem("Volt Energy 0.5 l", 2.95f) },
            { "cola",      new ShopItem("Rigi Cola 0.5 l", 2.80f) },
            { "water",     new ShopItem("Bergquell Mineral 1.5 l", 1.95f) },
            { "icetea",    new ShopItem("Alpen Iced Tea Peach 0.5 l", 2.40f) },
            { "beer",      new ShopItem("Seeländer Lager 0.5 l", 2.40f) },
            { "chips",     new ShopItem("Paprika Crisps 175 g", 3.90f) },
            { "choc",      new ShopItem("Milk Chocolate 100 g", 2.20f) },
            { "bar",       new ShopItem("Hazelnut Bar", 1.20f) },
            { "gum",       new ShopItem("Peppermint Gum", 2.10f) },
            { "sandwich",  new ShopItem("Ham & Cheese Sandwich", 5.90f) },
            { "cervelat",  new ShopItem("Cervelat (2 pcs)", 4.50f) },
            { "gipfeli",   new ShopItem("Butter Croissant", 1.60f) },
            { "coffee",    new ShopItem("Café Crème, large", 4.20f) },
            { "hotdog",    new ShopItem("Hotdog", 4.90f) },
            { "cigs",      new ShopItem("Cigarettes Blue (20)", 9.20f) },
            { "lighter",   new ShopItem("Lighter", 2.50f) },
            { "paper",     new ShopItem("Rigi Anzeiger", 3.50f) },
            { "washer",    new ShopItem("Screen Wash 5 l", 8.90f) },
            { "lottery",   new ShopItem("Scratch Card", 5.00f) },
            { "mailaender", new ShopItem("Mailänderli biscuits 250 g", 4.80f) },
        };

        public static ShopItem Fuel(int pump, float litres, float pricePerLitre = 1.87f)
            => new ShopItem($"Pump {pump}  Unleaded 95  {litres:0.00} l", litres * pricePerLitre);
    }
}
