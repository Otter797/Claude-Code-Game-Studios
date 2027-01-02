using System.Collections.Generic;
using Gravelight.Core;
using UnityEngine;

namespace Gravelight.UI
{
    /// <summary>
    /// Paints a small picture of each piece of gear at runtime (no art assets): weapons, tools,
    /// vials, candles, armour and relics, lit from the top left on a clear background. Each is painted
    /// once and kept. Treasures use photographs of their models instead (<c>TreasureItem.Icon</c>).
    /// Main thread only.
    /// <example><code>
    /// Sprite picture = ItemArt.Icon("lockpick");   // null for an item with no picture
    /// </code></example>
    /// </summary>
    public static class ItemArt
    {
        private const int Size = 128;
        private static readonly Vector3 Light = new Vector3(-0.45f, 0.6f, 0.66f).normalized;
        private static readonly Vector3 Half = (new Vector3(-0.45f, 0.6f, 0.66f).normalized + Vector3.forward).normalized;

        private static readonly Color Steel = new Color(0.62f, 0.65f, 0.7f);
        private static readonly Color DarkSteel = new Color(0.3f, 0.31f, 0.34f);
        private static readonly Color Iron = new Color(0.2f, 0.2f, 0.22f);
        private static readonly Color Brass = new Color(0.8f, 0.6f, 0.25f);
        private static readonly Color GoldMetal = new Color(0.95f, 0.74f, 0.25f);
        private static readonly Color Leather = new Color(0.36f, 0.22f, 0.12f);
        private static readonly Color DarkLeather = new Color(0.2f, 0.12f, 0.07f);
        private static readonly Color Wood = new Color(0.5f, 0.33f, 0.17f);
        private static readonly Color Wax = new Color(0.88f, 0.82f, 0.66f);
        private static readonly Color Cork = new Color(0.6f, 0.44f, 0.27f);
        private static readonly Color Flame = new Color(1f, 0.72f, 0.2f);

        private static readonly Dictionary<string, Sprite> Made = new Dictionary<string, Sprite>();

        /// <summary>Every item this class can paint.</summary>
        public static readonly string[] Known =
        {
            "longsword", "daggers", "staff", "longbow", "arrows", "lockpick", "pry_bar", "disarm_kit",
            "holy_water", "reagents", "ritual_candles", "legendary_relic", "cursed_relic",
            "greatsword", "mace", "axe_shield", "crossbow", "hunting_knives", "spear", "short_sword", "throwing_knives",
            "hand_crossbow", "wand", "ritual_dagger", "spell_orb", "bolts",
            "leather_cap", "leather_jerkin", "leather_gloves", "leather_boots", "mail_coif", "mail_hauberk", "mail_gauntlets", "mail_chausses",
            "great_helm", "steel_cuirass", "steel_gauntlets", "steel_greaves",
        };

        /// <summary>The picture of <paramref name="itemId"/>, or null when there is none.</summary>
        public static Sprite Icon(string itemId)
        {
            if (string.IsNullOrEmpty(itemId)) return null;
            if (Made.TryGetValue(itemId, out Sprite made) && made != null) return made;
            var c = new Canvas();
            switch (itemId)
            {
                case "longsword": Sword(c, new Vector2(22f, 22f), new Vector2(110f, 110f), 22f, 6f, 15f); break;
                case "daggers":
                    Sword(c, new Vector2(98f, 22f), new Vector2(34f, 104f), 26f, 5.5f, 10f);
                    Sword(c, new Vector2(30f, 22f), new Vector2(94f, 104f), 26f, 5.5f, 10f);
                    break;
                case "staff": Staff(c); break;
                case "longbow": Bow(c); break;
                case "arrows":
                    Arrow(c, new Vector2(30f, 18f), new Vector2(64f, 112f));
                    Arrow(c, new Vector2(98f, 18f), new Vector2(64f, 112f));
                    Arrow(c, new Vector2(64f, 14f), new Vector2(64f, 116f));
                    break;
                case "lockpick": Lockpick(c); break;
                case "pry_bar": PryBar(c); break;
                case "disarm_kit": ToolRoll(c); break;
                case "holy_water": HolyWater(c); break;
                case "reagents": Reagents(c); break;
                case "ritual_candles":
                    Candle(c, 38f, 20f, 62f, 8f);
                    Candle(c, 88f, 20f, 52f, 8f);
                    Candle(c, 63f, 16f, 82f, 9f);
                    break;
                case "greatsword": Sword(c, new Vector2(14f, 14f), new Vector2(116f, 116f), 30f, 8f, 20f); break;
                case "short_sword": Sword(c, new Vector2(30f, 30f), new Vector2(100f, 100f), 20f, 6f, 13f); break;
                case "ritual_dagger":
                    Sword(c, new Vector2(40f, 40f), new Vector2(94f, 94f), 18f, 6f, 9f);
                    c.Disc(new Vector2(42f, 42f), 6f, new Color(0.7f, 0.1f, 0.15f), 0.9f);
                    break;
                case "hunting_knives":
                    Sword(c, new Vector2(96f, 26f), new Vector2(40f, 96f), 22f, 6f, 4f);
                    Sword(c, new Vector2(32f, 26f), new Vector2(88f, 96f), 22f, 6f, 4f);
                    break;
                case "throwing_knives":
                    Sword(c, new Vector2(30f, 24f), new Vector2(46f, 104f), 14f, 5f, 0f);
                    Sword(c, new Vector2(60f, 22f), new Vector2(64f, 106f), 14f, 5f, 0f);
                    Sword(c, new Vector2(98f, 24f), new Vector2(82f, 104f), 14f, 5f, 0f);
                    break;
                case "mace": Mace(c); break;
                case "axe_shield": AxeShield(c); break;
                case "spear": Spear(c); break;
                case "crossbow": Crossbow(c, 1f); break;
                case "hand_crossbow": Crossbow(c, 0.7f); break;
                case "wand": Wand(c); break;
                case "spell_orb":
                    c.Glow(new Vector2(64f, 64f), 54f, new Color(0.75f, 0.4f, 1f), 0.6f);
                    c.Disc(new Vector2(64f, 64f), 30f, new Color(0.6f, 0.3f, 0.95f), 1f);
                    c.Disc(new Vector2(54f, 74f), 9f, new Color(0.9f, 0.8f, 1f), 1f);
                    break;
                case "bolts":
                    Arrow(c, new Vector2(40f, 26f), new Vector2(56f, 102f));
                    Arrow(c, new Vector2(64f, 24f), new Vector2(64f, 104f));
                    Arrow(c, new Vector2(88f, 26f), new Vector2(72f, 102f));
                    break;
                case "leather_cap": Headgear(c, ArmourWeight.Leather); break;
                case "leather_jerkin": Coat(c, ArmourWeight.Leather); break;
                case "leather_gloves": Gloves(c, ArmourWeight.Leather); break;
                case "leather_boots": Boots(c, ArmourWeight.Leather); break;
                case "mail_coif": Headgear(c, ArmourWeight.Mail); break;
                case "mail_hauberk": Coat(c, ArmourWeight.Mail); break;
                case "mail_gauntlets": Gloves(c, ArmourWeight.Mail); break;
                case "mail_chausses": Boots(c, ArmourWeight.Mail); break;
                case "great_helm": Headgear(c, ArmourWeight.Plate); break;
                case "steel_cuirass": Coat(c, ArmourWeight.Plate); break;
                case "steel_gauntlets": Gloves(c, ArmourWeight.Plate); break;
                case "steel_greaves": Boots(c, ArmourWeight.Plate); break;
                case "legendary_relic": Relic(c, GoldMetal, new Color(0.85f, 0.1f, 0.12f), new Color(1f, 0.85f, 0.4f), 12, 6f); break;
                case "cursed_relic": Relic(c, new Color(0.2f, 0.18f, 0.24f), new Color(0.6f, 0.2f, 0.9f), new Color(0.55f, 0.2f, 0.85f), 8, 9f); break;
                default: return null;
            }
            return Made[itemId] = c.ToSprite();
        }

        // ---------- the items ----------

        // A sword from the pommel to the point; the grip takes `grip` of the length.
        private static void Sword(Canvas c, Vector2 pommel, Vector2 point, float grip, float width, float guard)
        {
            Vector2 along = (point - pommel).normalized, across = new Vector2(-along.y, along.x);
            Vector2 hilt = pommel + along * grip;
            c.Stroke(hilt, point, width, 1f, Steel, 0.6f, true);
            c.Stroke(pommel + along * 4f, hilt, width * 0.62f, width * 0.62f, Leather, 0.1f);
            c.Stroke(hilt - across * guard, hilt + across * guard, width * 0.6f, width * 0.6f, Brass, 0.5f);
            c.Disc(pommel + along * 2f, width * 0.95f, Brass, 0.7f);
        }

        private static void Mace(Canvas c)
        {
            var foot = new Vector2(30f, 18f);
            var head = new Vector2(86f, 96f);
            c.Stroke(foot, head, 4.5f, 4.5f, Wood, 0.15f);
            c.Stroke(foot, foot + (head - foot).normalized * 18f, 5.5f, 5.5f, Leather, 0.1f);
            c.Disc(head, 17f, DarkSteel, 0.7f);
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI / 3f;
                c.Stroke(head, head + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 24f, 5f, 2f, Steel, 0.6f);
            }
        }

        private static void AxeShield(Canvas c)
        {
            c.Disc(new Vector2(48f, 60f), 40f, Iron, 0.5f);
            c.Disc(new Vector2(48f, 60f), 35f, Wood, 0.3f);
            c.Disc(new Vector2(48f, 60f), 11f, Steel, 0.8f);
            var foot = new Vector2(70f, 14f);
            var top = new Vector2(112f, 108f);
            c.Stroke(foot, top, 3.5f, 3.5f, Wood, 0.15f);
            c.Box(top + new Vector2(-10f, -8f), new Vector2(14f, 11f), -24f, Steel);
        }

        private static void Spear(Canvas c)
        {
            var foot = new Vector2(14f, 14f);
            var tip = new Vector2(112f, 112f);
            Vector2 along = (tip - foot).normalized;
            c.Stroke(foot, tip - along * 24f, 3.2f, 3.2f, Wood, 0.15f);
            c.Stroke(tip - along * 26f, tip, 7f, 0.8f, Steel, 0.6f, true);
            c.Stroke(tip - along * 30f, tip - along * 24f, 4.5f, 4.5f, Iron, 0.3f);
        }

        private static void Crossbow(Canvas c, float size)
        {
            var mid = new Vector2(64f, 64f);
            float s = size;
            c.Stroke(mid + new Vector2(0f, -46f) * s, mid + new Vector2(0f, 34f) * s, 6f * s, 7f * s, Wood, 0.2f);
            c.Stroke(mid + new Vector2(-44f, 22f) * s, mid + new Vector2(0f, 34f) * s, 3.5f * s, 4.5f * s, DarkSteel, 0.6f);
            c.Stroke(mid + new Vector2(44f, 22f) * s, mid + new Vector2(0f, 34f) * s, 3.5f * s, 4.5f * s, DarkSteel, 0.6f);
            c.Stroke(mid + new Vector2(-44f, 22f) * s, mid + new Vector2(0f, 6f) * s, 0.9f, 0.9f, new Color(0.85f, 0.82f, 0.72f), 0f);
            c.Stroke(mid + new Vector2(44f, 22f) * s, mid + new Vector2(0f, 6f) * s, 0.9f, 0.9f, new Color(0.85f, 0.82f, 0.72f), 0f);
        }

        private static void Wand(Canvas c)
        {
            var foot = new Vector2(34f, 24f);
            var tip = new Vector2(94f, 98f);
            c.Glow(tip, 22f, new Color(0.55f, 0.75f, 1f), 0.6f);
            c.Stroke(foot, tip, 4f, 2.5f, new Color(0.82f, 0.78f, 0.66f), 0.3f);
            c.Disc(tip, 6f, new Color(0.6f, 0.8f, 1f), 1f);
        }

        private static void Staff(Canvas c)
        {
            var foot = new Vector2(34f, 12f);
            var head = new Vector2(84f, 96f);
            Vector2 along = (head - foot).normalized;
            c.Glow(head + along * 10f, 30f, new Color(0.4f, 0.7f, 1f), 0.55f);
            c.Stroke(foot, head, 4.5f, 4f, Wood, 0.15f);
            c.Stroke(foot, foot + along * 8f, 5f, 5f, Iron, 0.3f);
            c.Stroke(head - along * 6f, head, 6f, 6f, Brass, 0.6f);
            // A claw each side holding the crystal.
            Vector2 across = new Vector2(-along.y, along.x);
            c.Stroke(head + across * 5f, head + along * 12f + across * 10f, 2.2f, 1.5f, Brass, 0.5f);
            c.Stroke(head - across * 5f, head + along * 12f - across * 10f, 2.2f, 1.5f, Brass, 0.5f);
            c.Disc(head + along * 10f, 9.5f, new Color(0.35f, 0.65f, 1f), 1f);
        }

        private static void Bow(Canvas c)
        {
            // The limb curves from tip to tip; the string runs straight between them.
            const int parts = 20;
            var top = new Vector2(40f, 116f);
            var bottom = new Vector2(40f, 12f);
            c.Stroke(top, bottom, 0.9f, 0.9f, new Color(0.85f, 0.82f, 0.72f), 0f);
            Vector2 last = bottom;
            for (int i = 1; i <= parts; i++)
            {
                float t = i / (float)parts;
                var p = new Vector2(40f + 46f * Mathf.Sin(Mathf.PI * t), Mathf.Lerp(bottom.y, top.y, t));
                float thick = 2f + 3f * Mathf.Sin(Mathf.PI * t);
                c.Stroke(last, p, thick, thick, Wood, 0.2f);
                last = p;
            }
            c.Stroke(new Vector2(85.5f, 54f), new Vector2(85.5f, 74f), 5.8f, 5.8f, DarkLeather, 0.1f);
        }

        private static void Arrow(Canvas c, Vector2 tail, Vector2 point)
        {
            Vector2 along = (point - tail).normalized, across = new Vector2(-along.y, along.x);
            // Fletching first, so the shaft lies over it.
            var feather = new Color(0.7f, 0.16f, 0.14f);
            for (int side = -1; side <= 1; side += 2)
                c.Stroke(tail + along * 4f + across * side * 5f, tail + along * 22f + across * side * 1f, 2.6f, 1f, feather, 0.05f);
            c.Stroke(tail, point - along * 12f, 1.7f, 1.7f, Wood, 0.2f);
            c.Stroke(point - along * 14f, point, 5f, 0.6f, Steel, 0.6f, true);
        }

        private static void Lockpick(Canvas c)
        {
            // A hook pick, and a bent tension wrench under it.
            c.Stroke(new Vector2(16f, 78f), new Vector2(56f, 84f), 5f, 4f, DarkSteel, 0.4f);
            c.Stroke(new Vector2(56f, 84f), new Vector2(108f, 92f), 1.8f, 1.5f, Steel, 0.7f);
            c.Stroke(new Vector2(108f, 92f), new Vector2(112f, 102f), 1.6f, 1.2f, Steel, 0.7f);
            c.Stroke(new Vector2(20f, 36f), new Vector2(98f, 48f), 2.6f, 2.4f, Steel, 0.6f);
            c.Stroke(new Vector2(98f, 48f), new Vector2(102f, 28f), 2.4f, 2.2f, Steel, 0.6f);
        }

        private static void PryBar(Canvas c)
        {
            var iron = new Color(0.42f, 0.12f, 0.1f);   // painted red, as wrecking bars are
            c.Stroke(new Vector2(24f, 18f), new Vector2(86f, 92f), 5f, 5f, iron, 0.4f);
            c.Stroke(new Vector2(86f, 92f), new Vector2(98f, 104f), 5f, 4.5f, iron, 0.4f);
            c.Stroke(new Vector2(98f, 104f), new Vector2(110f, 100f), 4.5f, 4f, iron, 0.4f);
            c.Stroke(new Vector2(110f, 100f), new Vector2(113f, 88f), 4f, 1.4f, DarkSteel, 0.6f, true);
            c.Stroke(new Vector2(24f, 18f), new Vector2(15f, 12f), 5f, 1.4f, DarkSteel, 0.6f, true);
        }

        private static void ToolRoll(Canvas c)
        {
            // An open leather roll with tools in its pockets.
            c.Box(new Vector2(64f, 60f), new Vector2(50f, 34f), 0f, Leather);
            c.Box(new Vector2(64f, 40f), new Vector2(50f, 14f), 0f, DarkLeather);   // the pocket strip
            float[] xs = { 28f, 46f, 64f, 82f, 100f };
            float[] tops = { 86f, 80f, 90f, 78f, 84f };
            for (int i = 0; i < xs.Length; i++)
            {
                bool wooden = i % 2 == 1;
                c.Stroke(new Vector2(xs[i], 50f), new Vector2(xs[i], tops[i]), wooden ? 3.4f : 2f, wooden ? 3.4f : 1.2f, wooden ? Wood : Steel, 0.6f);
                if (wooden) c.Stroke(new Vector2(xs[i], tops[i]), new Vector2(xs[i], tops[i] + 8f), 1.4f, 1f, Steel, 0.7f);
            }
            c.Box(new Vector2(64f, 40f), new Vector2(50f, 14f), 0f, new Color(DarkLeather.r, DarkLeather.g, DarkLeather.b, 0.82f));
            for (float x = 18f; x <= 110f; x += 8f) c.Disc(new Vector2(x, 28f), 0.9f, Cork, 0f);   // stitching
            c.Stroke(new Vector2(14f, 100f), new Vector2(114f, 100f), 2.2f, 2.2f, DarkLeather, 0.1f);   // the tie
        }

        private static void HolyWater(Canvas c)
        {
            var glass = new Color(0.55f, 0.8f, 0.95f);
            c.Glow(new Vector2(64f, 50f), 44f, new Color(0.6f, 0.85f, 1f), 0.35f);
            c.Stroke(new Vector2(64f, 36f), new Vector2(64f, 62f), 24f, 20f, glass, 1f);
            c.Stroke(new Vector2(64f, 74f), new Vector2(64f, 98f), 8f, 8f, glass, 0.8f);
            c.Stroke(new Vector2(64f, 98f), new Vector2(64f, 110f), 9.5f, 8.5f, Cork, 0.05f);
            c.Stroke(new Vector2(56f, 98f), new Vector2(72f, 98f), 2f, 2f, Brass, 0.5f);
            // The mark on the glass.
            c.Stroke(new Vector2(64f, 32f), new Vector2(64f, 62f), 2.4f, 2.4f, GoldMetal, 0.6f);
            c.Stroke(new Vector2(54f, 52f), new Vector2(74f, 52f), 2.4f, 2.4f, GoldMetal, 0.6f);
        }

        private static void Reagents(Canvas c)
        {
            Flask(c, new Vector2(46f, 44f), 24f, new Color(0.25f, 0.7f, 0.3f));
            Flask(c, new Vector2(92f, 36f), 16f, new Color(0.8f, 0.25f, 0.2f));
        }

        private static void Flask(Canvas c, Vector2 centre, float radius, Color liquid)
        {
            c.Disc(centre, radius, liquid, 1f);
            Vector2 neck = centre + Vector2.up * (radius - 2f);
            c.Stroke(neck, neck + Vector2.up * radius * 0.8f, radius * 0.3f, radius * 0.3f, new Color(0.75f, 0.85f, 0.85f), 0.8f);
            c.Stroke(neck + Vector2.up * radius * 0.8f, neck + Vector2.up * radius * 1.15f, radius * 0.36f, radius * 0.32f, Cork, 0.05f);
        }

        private static void Candle(Canvas c, float x, float foot, float height, float radius)
        {
            var top = new Vector2(x, foot + height);
            c.Glow(top + Vector2.up * 12f, 26f, Flame, 0.6f);
            c.Stroke(new Vector2(x, foot), top, radius, radius, Wax, 0.15f);
            c.Stroke(top + new Vector2(-radius * 0.5f, -2f), top + new Vector2(-radius * 0.5f, -14f), 2f, 1f, Wax, 0.1f);   // a run of wax
            c.Stroke(top, top + Vector2.up * 5f, 0.9f, 0.9f, new Color(0.1f, 0.08f, 0.06f), 0f);
            c.Stroke(top + Vector2.up * 6f, top + Vector2.up * 20f, 5f, 0.8f, Flame, 0f);
            c.Disc(top + Vector2.up * 8f, 2.6f, new Color(1f, 0.97f, 0.8f), 0f);
        }

        // What a piece of armour is made of, and how it shines.
        private static (Color colour, float gloss) MadeOf(ArmourWeight weight) => weight == ArmourWeight.Leather ? (Leather, 0.15f) : weight == ArmourWeight.Mail ? (DarkSteel, 0.35f) : (Steel, 0.8f);

        // A cap with straps, a hood of mail with an opening for the face, or a helm with a slit to see through.
        private static void Headgear(Canvas c, ArmourWeight weight)
        {
            (Color colour, float gloss) = MadeOf(weight);
            if (weight == ArmourWeight.Leather)
            {
                c.Stroke(new Vector2(36f, 52f), new Vector2(40f, 20f), 5f, 3f, DarkLeather, 0.1f);
                c.Stroke(new Vector2(92f, 52f), new Vector2(88f, 20f), 5f, 3f, DarkLeather, 0.1f);
                c.Stroke(new Vector2(64f, 62f), new Vector2(64f, 74f), 34f, 32f, colour, gloss);
                c.Box(new Vector2(64f, 46f), new Vector2(36f, 8f), 0f, DarkLeather);
                return;
            }
            c.Stroke(new Vector2(64f, 46f), new Vector2(64f, 76f), 34f, 32f, colour, gloss);
            if (weight == ArmourWeight.Mail)
            {
                c.Stroke(new Vector2(40f, 26f), new Vector2(88f, 26f), 14f, 14f, colour, gloss);
                c.Rings();
                c.Stroke(new Vector2(64f, 48f), new Vector2(64f, 72f), 17f, 16f, new Color(0.05f, 0.045f, 0.04f), 0f);
                return;
            }
            c.Box(new Vector2(64f, 70f), new Vector2(26f, 3f), 0f, new Color(0.04f, 0.04f, 0.04f));
            c.Stroke(new Vector2(64f, 18f), new Vector2(64f, 104f), 3f, 3f, Brass, 0.6f);
            for (int i = 0; i < 6; i++) c.Disc(new Vector2(46f + 36f * (i / 3), 30f + 10f * (i % 3)), 1.8f, new Color(0.04f, 0.04f, 0.04f), 0f);   // it breathes through these
        }

        // A coat with its sleeves, and a belt round it.
        private static void Coat(Canvas c, ArmourWeight weight)
        {
            (Color colour, float gloss) = MadeOf(weight);
            for (int side = -1; side <= 1; side += 2) c.Stroke(new Vector2(64f + side * 28f, 92f), new Vector2(64f + side * 42f, 62f), 13f, 9f, colour, gloss);
            c.Stroke(new Vector2(64f, 32f), new Vector2(64f, 82f), 24f, 28f, colour, gloss);
            if (weight == ArmourWeight.Mail) c.Rings();
            if (weight == ArmourWeight.Plate) c.Stroke(new Vector2(64f, 50f), new Vector2(64f, 100f), 2f, 2f, DarkSteel, 0.4f);
            c.Box(new Vector2(64f, 44f), new Vector2(26f, 4f), 0f, DarkLeather);
            c.Disc(new Vector2(64f, 44f), 4.5f, Brass, 0.6f);
            c.Disc(new Vector2(64f, 113f), 13f, colour, 0f, true);      // the neck
        }

        // A pair of gloves, their fingers up.
        private static void Gloves(Canvas c, ArmourWeight weight)
        {
            (Color colour, float gloss) = MadeOf(weight);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = 64f + side * 28f;
                for (int finger = 0; finger < 4; finger++) c.Stroke(new Vector2(x - 11f + finger * 7.3f, 66f), new Vector2(x - 13f + finger * 8.6f, finger == 0 || finger == 3 ? 92f : 100f), 4.4f, 3.6f, colour, gloss);
                c.Stroke(new Vector2(x - side * 10f, 56f), new Vector2(x - side * 23f, 76f), 5f, 4f, colour, gloss);   // the thumb
                c.Stroke(new Vector2(x, 52f), new Vector2(x, 64f), 14f, 14f, colour, gloss);
                c.Stroke(new Vector2(x, 20f), new Vector2(x, 42f), 17f, 12f, colour, gloss);                            // the cuff
            }
            if (weight == ArmourWeight.Mail) c.Rings();
            for (int side = -1; side <= 1; side += 2) c.Box(new Vector2(64f + side * 28f, 42f), new Vector2(13f, 2.6f), 0f, weight == ArmourWeight.Plate ? Brass : DarkLeather);
        }

        // A pair of boots, or what is worn on the legs down to the toes.
        private static void Boots(Canvas c, ArmourWeight weight)
        {
            (Color colour, float gloss) = MadeOf(weight);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = 64f + side * 24f;
                c.Stroke(new Vector2(x, 26f), new Vector2(x + side * 18f, 22f), 11f, 8f, weight == ArmourWeight.Mail ? Leather : colour, gloss);
                c.Stroke(new Vector2(x, 32f), new Vector2(x, 104f), 12f, 16f, colour, gloss);
            }
            if (weight == ArmourWeight.Mail) c.Rings();
            for (int side = -1; side <= 1; side += 2) c.Box(new Vector2(64f + side * 24f, 90f), new Vector2(16f, 3f), 0f, weight == ArmourWeight.Plate ? Brass : DarkLeather);
        }

        // A round amulet with rays and a stone, on a loop.
        private static void Relic(Canvas c, Color metal, Color stone, Color glow, int rays, float rayWidth)
        {
            var centre = new Vector2(64f, 58f);
            c.Glow(centre, 58f, glow, 0.5f);
            for (int i = 0; i < rays; i++)
            {
                float angle = i * Mathf.PI * 2f / rays;
                var dir = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle));
                c.Stroke(centre + dir * 20f, centre + dir * (i % 2 == 0 ? 46f : 38f), rayWidth, 0.8f, metal, 0.6f, true);
            }
            c.Stroke(centre + Vector2.up * 30f, centre + Vector2.up * 30f, 8f, 8f, metal, 0.6f);
            c.Disc(centre + Vector2.up * 30f, 4f, new Color(0f, 0f, 0f, 0f), 0f, true);
            c.Disc(centre, 26f, metal, 0.7f);
            c.Disc(centre, 17f, new Color(metal.r * 0.55f, metal.g * 0.55f, metal.b * 0.55f), 0.3f);
            c.Disc(centre, 12f, stone, 1f);
        }

        // ---------- the painter ----------

        private sealed class Canvas
        {
            private readonly Color[] _px = new Color[Size * Size];

            /// <summary>
            /// A round-ended bar from a to b, r0 thick at a and r1 at b, shaded as a rod; or, with
            /// <paramref name="blade"/>, as two flat faces meeting along its middle.
            /// </summary>
            public void Stroke(Vector2 a, Vector2 b, float r0, float r1, Color color, float gloss, bool blade = false)
            {
                float reach = Mathf.Max(r0, r1) + 1f;
                int x0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.x, b.x) - reach)), x1 = Mathf.Min(Size - 1, Mathf.CeilToInt(Mathf.Max(a.x, b.x) + reach));
                int y0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.y, b.y) - reach)), y1 = Mathf.Min(Size - 1, Mathf.CeilToInt(Mathf.Max(a.y, b.y) + reach));
                Vector2 ab = b - a;
                float length2 = ab.sqrMagnitude;
                for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    var p = new Vector2(x + 0.5f, y + 0.5f);
                    float t = length2 > 0.0001f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / length2) : 0f;
                    Vector2 off = p - (a + ab * t);
                    float r = Mathf.Lerp(r0, r1, t), d = off.magnitude;
                    float cover = Mathf.Clamp01(r - d + 0.5f);
                    if (cover <= 0f) continue;
                    Vector2 n = off / Mathf.Max(r, 0.5f);
                    float v, spec = 0f;
                    if (blade)
                    {
                        float side = Vector2.Dot(n, new Vector2(Light.x, Light.y));
                        v = side > 0f ? 1.12f : 0.58f;
                        if (Mathf.Abs(side) < 0.12f) v = 0.85f;   // the ridge
                        spec = gloss * 0.25f * Mathf.Clamp01(side * 2f);
                    }
                    else
                    {
                        var n3 = new Vector3(n.x, n.y, Mathf.Sqrt(Mathf.Max(0f, 1f - n.sqrMagnitude)));
                        v = 0.32f + 0.8f * Mathf.Max(0f, Vector3.Dot(n3, Light));
                        spec = gloss * Mathf.Pow(Mathf.Max(0f, Vector3.Dot(n3, Half)), 26f);
                    }
                    Blend(x, y, new Color(color.r * v + spec, color.g * v + spec, color.b * v + spec, 1f), cover * (color.a <= 0f ? 1f : color.a));
                }
            }

            /// <summary>A ball. With <paramref name="hole"/> it cuts a round hole instead.</summary>
            public void Disc(Vector2 centre, float radius, Color color, float gloss, bool hole = false)
            {
                if (!hole) { Stroke(centre, centre, radius, radius, color, gloss); return; }
                for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    float cover = Mathf.Clamp01(radius - Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), centre) + 0.5f);
                    if (cover > 0f) _px[y * Size + x].a *= 1f - cover;
                }
            }

            /// <summary>A soft light round a point, laid under what is painted after it.</summary>
            public void Glow(Vector2 centre, float radius, Color color, float strength)
            {
                for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), centre) / radius;
                    if (d >= 1f) continue;
                    float fall = (1f - d) * (1f - d);
                    Blend(x, y, color, strength * fall);
                }
            }

            /// <summary>A flat slab, a little lighter toward its top, dark along its edges.</summary>
            public void Box(Vector2 centre, Vector2 half, float degrees, Color color)
            {
                float rad = degrees * Mathf.Deg2Rad, cos = Mathf.Cos(rad), sin = Mathf.Sin(rad);
                for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f) - centre;
                    var local = new Vector2(p.x * cos + p.y * sin, -p.x * sin + p.y * cos);
                    float inside = Mathf.Min(half.x - Mathf.Abs(local.x), half.y - Mathf.Abs(local.y));
                    float cover = Mathf.Clamp01(inside + 0.5f);
                    if (cover <= 0f) continue;
                    float v = 0.85f + 0.25f * (local.y / half.y);
                    if (inside < 2f) v *= 0.6f;
                    Blend(x, y, new Color(color.r * v, color.g * v, color.b * v, 1f), cover * color.a);
                }
            }

            /// <summary>Makes mail of all that is painted so far: rows of small rings, each row half a ring beside the one under it.</summary>
            public void Rings()
            {
                const int wide = 4;
                for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    int i = y * Size + x;
                    if (_px[i].a <= 0f) continue;
                    var at = new Vector2((x + (y / wide % 2) * (wide / 2)) % wide + 0.5f, y % wide + 0.5f) - Vector2.one * (wide * 0.5f);
                    float v = at.magnitude > 1.2f ? 1.35f : 0.45f;
                    _px[i] = new Color(_px[i].r * v, _px[i].g * v, _px[i].b * v, _px[i].a);
                }
            }

            private void Blend(int x, int y, Color over, float alpha)
            {
                if (alpha <= 0f) return;
                Color under = _px[y * Size + x];
                float a = alpha + under.a * (1f - alpha);
                if (a <= 0.0001f) return;
                float k = under.a * (1f - alpha);
                _px[y * Size + x] = new Color((over.r * alpha + under.r * k) / a, (over.g * alpha + under.g * k) / a, (over.b * alpha + under.b * k) / a, a);
            }

            public Sprite ToSprite()
            {
                var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
                tex.SetPixels(_px);
                tex.Apply();
                return Sprite.Create(tex, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), 100f);
            }
        }
    }
}
