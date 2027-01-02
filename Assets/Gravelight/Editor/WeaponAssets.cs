using System;
using System.Collections.Generic;
using Gravelight.Config;
using Gravelight.Core;
using UnityEditor;
using UnityEngine;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// The 16 weapons of design/combat-movesets.md: a WeaponConfig each, the melee movesets and ranged
    /// tuning behind them, each class's weapon list, and their shop offers and bag sizes. Movesets are
    /// written when an asset is made (and once over the old cone-swing assets); tuned values are kept
    /// afterwards.
    /// </summary>
    internal static class WeaponAssets
    {
        private const string Dir = "Assets/Gravelight/Config/Weapons";

        private static readonly Color Steel = new Color(0.72f, 0.74f, 0.78f);
        private static readonly Color DarkSteel = new Color(0.42f, 0.43f, 0.46f);
        private static readonly Color Wood = new Color(0.42f, 0.28f, 0.15f);
        private static readonly Color Bone = new Color(0.82f, 0.78f, 0.66f);

        /// <summary>Makes or loads every weapon and lists them on their classes.</summary>
        public static void Fill(ClassConfig fighter, ClassConfig ranger, ClassConfig rogue, ClassConfig wizard,
            LongswordConfig longsword, LongswordConfig daggers, LongswordConfig staff, BowConfig longbow)
        {
            if (!AssetDatabase.IsValidFolder(Dir)) AssetDatabase.CreateFolder("Assets/Gravelight/Config", "Weapons");

            // The three weapons that swung cones before get their design paths (once: a tuned
            // asset whose attack names and paths already match keeps its numbers).
            var longswordMoves = ScriptableObject.CreateInstance<LongswordConfig>();
            Moveset(longsword, "Longsword", longswordMoves.Steps, 0.5f, 0.05f, 1f);
            UnityEngine.Object.DestroyImmediate(longswordMoves);
            Moveset(daggers, "Daggers", new[]
            {
                Step("Slash", SwingPath.SlashRightToLeft, 12f, 0.18f, 0.12f, 0.2f, 2.0f),
                Step("Slash back", SwingPath.SlashLeftToRight, 12f, 0.16f, 0.12f, 0.2f, 2.0f),
                Step("Thrust", SwingPath.Thrust, 20f, 0.22f, 0.12f, 0.4f, 2.15f),
            }, 0.35f, 0.04f, 1.4f);
            // The bigger knife reaches further: the first reaches (1.8 and 1.9 m) move out with it; tuned values stay.
            Longer(daggers, 1.8f, 2.0f);
            Longer(daggers, 1.9f, 2.15f);
            Moveset(staff, "Staff", new[]
            {
                Step("Slash", SwingPath.SlashRightToLeft, 18f, 0.4f, 0.2f, 0.45f, 2.8f),
                Step("Overhead", SwingPath.Overhead, 26f, 0.45f, 0.2f, 0.55f, 2.9f),
            }, 0.4f, 0.04f, 1f);

            // ---------- melee movesets ----------
            LongswordConfig greatsword = Melee("GreatswordConfig", m =>
            {
                m.DisplayName = "Greatsword";
                m.Steps = new[]
                {
                    Step("Wide slash", SwingPath.SlashRightToLeft, 34f, 0.6f, 0.25f, 0.6f, 2.8f),
                    Step("Wide slash back", SwingPath.SlashLeftToRight, 34f, 0.55f, 0.25f, 0.6f, 2.8f),
                    Step("Overhead", SwingPath.Overhead, 52f, 0.85f, 0.25f, 0.75f, 2.9f),
                };
                m.Grip = 0.6f;
                m.BladeRadius = 0.06f;
                m.Cleave = 2;
                m.BlockChip = 1.6f;
                m.ComboWindow = 0.6f;
            });
            LongswordConfig mace = Melee("MaceConfig", m =>
            {
                m.DisplayName = "Mace";
                m.Steps = new[]
                {
                    Step("Overhead", SwingPath.Overhead, 28f, 0.45f, 0.18f, 0.45f, 1.9f),
                    Step("Diagonal", SwingPath.DiagonalRightToLeft, 26f, 0.4f, 0.18f, 0.4f, 1.9f),
                    Step("Crushing overhead", SwingPath.Overhead, 40f, 0.6f, 0.2f, 0.55f, 1.95f),
                };
                m.Grip = 0.45f;
                m.BladeRadius = 0.07f;
                m.ArmorCounts = 0.5f;
                m.StaggerBonus = 0.3f;
            });
            LongswordConfig axeShield = Melee("AxeShieldConfig", m =>
            {
                m.DisplayName = "Axe and shield";
                m.Steps = new[]
                {
                    Step("Diagonal chop", SwingPath.DiagonalRightToLeft, 26f, 0.45f, 0.2f, 0.45f, 2.0f),
                    Step("Overhead chop", SwingPath.Overhead, 34f, 0.55f, 0.2f, 0.5f, 2.0f),
                };
                m.Grip = 0.45f;
                m.BladeRadius = 0.06f;
                m.Shield = true;
                m.BlockChip = 0.3f;
                m.BlockMoveSpeed = 0.55f;
            });
            LongswordConfig huntingKnives = Melee("HuntingKnivesConfig", m =>
            {
                m.DisplayName = "Twin hunting knives";
                m.Steps = new[]
                {
                    Step("Slash left", SwingPath.SlashLeftToRight, 9f, 0.2f, 0.12f, 0.2f, 1.6f),
                    Step("Slash right", SwingPath.SlashRightToLeft, 9f, 0.18f, 0.12f, 0.2f, 1.6f),
                    Step("Slash left", SwingPath.SlashLeftToRight, 10f, 0.18f, 0.12f, 0.2f, 1.6f),
                    Step("Double thrust", SwingPath.Thrust, 8f, 0.25f, 0.18f, 0.3f, 1.65f, 2),
                };
                m.Grip = 0.35f;
                m.BladeRadius = 0.04f;
                m.BlockChip = 1.5f;
                m.ComboWindow = 0.45f;
            });
            LongswordConfig spear = Melee("SpearConfig", m =>
            {
                m.DisplayName = "Spear";
                m.Steps = new[]
                {
                    Step("Thrust", SwingPath.Thrust, 20f, 0.35f, 0.18f, 0.4f, 3.0f),
                    Step("Thrust", SwingPath.Thrust, 20f, 0.3f, 0.18f, 0.4f, 3.0f),
                    Step("Low sweep", SwingPath.SweepLow, 16f, 0.5f, 0.25f, 0.5f, 2.8f),
                };
                m.Grip = 0.6f;
                m.BladeRadius = 0.045f;
            });
            LongswordConfig shortSword = Melee("ShortSwordConfig", m =>
            {
                m.DisplayName = "Short sword";
                m.Steps = new[]
                {
                    Step("Diagonal", SwingPath.DiagonalRightToLeft, 16f, 0.28f, 0.15f, 0.3f, 2.1f),
                    Step("Diagonal back", SwingPath.DiagonalLeftToRight, 16f, 0.26f, 0.15f, 0.3f, 2.1f),
                    Step("Thrust", SwingPath.Thrust, 24f, 0.32f, 0.14f, 0.4f, 2.2f),
                };
                m.Grip = 0.45f;
            });
            LongswordConfig ritualDagger = Melee("RitualDaggerConfig", m =>
            {
                m.DisplayName = "Ritual dagger";
                m.Steps = new[]
                {
                    Step("Thrust", SwingPath.Thrust, 12f, 0.2f, 0.12f, 0.25f, 1.7f),
                    Step("Slash", SwingPath.SlashRightToLeft, 12f, 0.22f, 0.12f, 0.25f, 1.7f),
                };
                m.Grip = 0.35f;
                m.BladeRadius = 0.04f;
                m.ManaPerHit = 6f;
                m.BlockChip = 1.5f;
            });

            // ---------- where on the blade, and how heavy ----------
            // sweet spot from (share of the blade from the hilt), damage at the hilt, move speed held, move speed swinging.
            Feel(longsword, 0.3f, 0.8f, 0.95f, 0.85f);
            Feel(greatsword, 0.35f, 0.65f, 0.85f, 0.6f);
            Feel(mace, 0.75f, 0.45f, 0.93f, 0.8f);       // the head does the work; the haft barely hurts
            Feel(axeShield, 0.7f, 0.5f, 0.92f, 0.8f);
            Feel(spear, 0.85f, 0.4f, 0.9f, 0.7f);        // all shaft but the tip: too close and it is a stick
            Feel(shortSword, 0.25f, 0.85f, 1f, 0.95f);
            Feel(daggers, 0f, 1f, 1.05f, 1.05f);          // full damage along the whole knife
            Feel(huntingKnives, 0f, 1f, 1.05f, 1.05f);
            Feel(ritualDagger, 0f, 1f, 1.05f, 1.05f);
            Feel(staff, 0.5f, 0.7f, 0.95f, 0.85f);

            // ---------- ranged ----------
            BowConfig crossbow = Ranged("CrossbowConfig", b =>
            {
                b.Mode = RangedMode.Instant;
                b.MinDamage = b.MaxDamage = 55f;
                b.MinSpeed = b.MaxSpeed = 60f;
                b.Gravity = 3f;
                b.ReloadTime = 2.2f;
                b.ReloadMoveMultiplier = 0.45f;
                b.FireInterval = 0.2f;
                b.Recovery = 0.2f;
                b.ArrowItemId = "bolts";
                b.ProjectileSize = 0.035f;
                b.ProjectileLength = 0.4f;
                b.AimFieldOfView = 46f;
                b.ArrowColor = new Color(0.3f, 0.26f, 0.2f);
            });
            BowConfig handCrossbow = Ranged("HandCrossbowConfig", b =>
            {
                b.Mode = RangedMode.Instant;
                b.MinDamage = b.MaxDamage = 26f;
                b.MinSpeed = b.MaxSpeed = 45f;
                b.Gravity = 4f;
                b.ReloadTime = 1.4f;
                b.ReloadMoveMultiplier = 1f;
                b.FireInterval = 0.2f;
                b.Recovery = 0.2f;
                b.ArrowItemId = "bolts";
                b.ProjectileSize = 0.03f;
                b.ProjectileLength = 0.3f;
                b.ArrowColor = new Color(0.3f, 0.26f, 0.2f);
            });
            BowConfig throwingKnives = Ranged("ThrowingKnivesConfig", b =>
            {
                b.Mode = RangedMode.Thrown;
                b.MinDamage = b.MaxDamage = 14f;
                b.MinSpeed = b.MaxSpeed = 30f;
                b.Gravity = 5f;
                b.Carried = 6;
                b.FireInterval = 0.25f;
                b.Recovery = 0.25f;
                b.ArrowItemId = "";
                b.ProjectileSize = 0.025f;
                b.ProjectileLength = 0.25f;
                b.StuckLifetime = 600f;
                b.ArrowColor = Steel;
            });
            BowConfig wand = Ranged("WandConfig", b =>
            {
                b.Mode = RangedMode.Magic;
                b.MinDamage = b.MaxDamage = 10f;
                b.MinSpeed = b.MaxSpeed = 40f;
                b.Gravity = 0f;
                b.ManaCost = 4f;
                b.FireInterval = 0.45f;
                b.Recovery = 0.45f;
                b.ArrowItemId = "";
                b.RoundProjectile = true;
                b.ProjectileSize = 0.12f;
                b.Lifetime = 2f;
                b.StuckLifetime = 0f;
                b.ArrowColor = new Color(0.55f, 0.75f, 1f);
            });
            BowConfig spellOrb = Ranged("SpellOrbConfig", b =>
            {
                b.Mode = RangedMode.Magic;
                b.MinDamage = b.MaxDamage = 22f;
                b.MinSpeed = b.MaxSpeed = 14f;
                b.Gravity = 0f;
                b.ManaCost = 10f;
                b.BurstRadius = 1.5f;
                b.FireInterval = 1.1f;
                b.Recovery = 1.1f;
                b.ArrowItemId = "";
                b.RoundProjectile = true;
                b.ProjectileSize = 0.3f;
                b.Lifetime = 3f;
                b.StuckLifetime = 0f;
                b.ArrowColor = new Color(0.75f, 0.4f, 1f);
            });

            // What each lets fly (a model of someone's own is kept).
            foreach ((BowConfig shoots, GameObject flies) in new[]
                     {
                         (longbow, FlightModels.Arrow()), (crossbow, FlightModels.Bolt()), (handCrossbow, FlightModels.Bolt()), (throwingKnives, FlightModels.Knife()),
                     })
            {
                if (shoots == null || shoots.ProjectileModel != null) continue;
                shoots.ProjectileModel = flies;
                EditorUtility.SetDirty(shoots);
            }

            // ---------- the weapons ----------
            WeaponConfig wLongsword = Weapon("longsword", "Longsword", "All-round: two diagonal cuts and an overhead. RMB blocks.", longsword, null, fighter.Visual, null);
            WeaponConfig wGreatsword = Weapon("greatsword", "Greatsword", "Slow wide slashes that cut two enemies; bounces off corridor walls. Blocks badly.", greatsword, null,
                Blade(1.35f, 0.075f, 0.014f, 0.3f, true, Steel), null);
            WeaponConfig wMace = Weapon("mace", "Mace", "Overheads that ignore half of armour and stagger.", mace, null,
                Headed(0.55f, 0.035f, 0.18f, Wood, WeaponHead.Mace, new Vector3(0.13f, 0.13f, 0.13f), DarkSteel), null);
            WeaponConfig wAxeShield = Weapon("axe_shield", "Axe and shield", "RMB raises the shield; LMB with it up bashes and staggers.", axeShield, null,
                Shielded(Headed(0.55f, 0.035f, 0.16f, Wood, WeaponHead.Axe, new Vector3(0.16f, 0.14f, 0.02f), Steel)), null);

            WeaponConfig wLongbow = Weapon("longbow", "Longbow", "Hold LMB to draw, release to loose. RMB aims.", longsword, longbow, ranger.Visual, ranger.ExtraLoadout);
            WeaponConfig wCrossbow = Weapon("crossbow", "Crossbow", "55 a bolt at once, then a 2.2 s reload at a walk.", longsword, crossbow,
                Headed(0.55f, 0.06f, 0.12f, Wood, WeaponHead.Crossbow, new Vector3(0.7f, 0.04f, 0.04f), DarkSteel), new[] { new ItemCount("bolts", 15) });
            WeaponConfig wKnives = Weapon("hunting_knives", "Twin hunting knives", "The fastest blades; the double thrust hits twice.", huntingKnives, null,
                Twin(Blade(0.28f, 0.035f, 0.01f, 0.11f, false, Steel)), null);
            WeaponConfig wSpear = Weapon("spear", "Spear", "The longest reach. Thrusts never bounce; the low sweep takes legs.", spear, null,
                Headed(1.9f, 0.035f, 0.2f, Wood, WeaponHead.SpearTip, new Vector3(0.06f, 0.2f, 0.015f), Steel), null);

            WeaponConfig wDaggers = Weapon("daggers", "Daggers", "Quick slashes and a thrust; backstabs.", daggers, null, rogue.Visual, null);
            WeaponConfig wShortSword = Weapon("short_sword", "Short sword", "Between daggers and longsword: two cuts and a thrust.", shortSword, null,
                Blade(0.68f, 0.05f, 0.012f, 0.15f, true, Steel), null);
            WeaponConfig wThrowing = Weapon("throwing_knives", "Throwing knives", "Six on the belt, 14 each; walk over them to pick them up.", daggers, throwingKnives,
                Blade(0.2f, 0.03f, 0.008f, 0.09f, false, Steel), null);
            WeaponConfig wHandCrossbow = Weapon("hand_crossbow", "Hand crossbow", "26 a bolt, 1.4 s reload; run while reloading.", daggers, handCrossbow,
                Headed(0.3f, 0.045f, 0.1f, Wood, WeaponHead.Crossbow, new Vector3(0.4f, 0.03f, 0.03f), DarkSteel), new[] { new ItemCount("bolts", 15) });

            WeaponConfig wStaff = Weapon("staff", "Staff", "A slash and an overhead; spells on Q and E.", staff, null, wizard.Visual, null);
            WeaponConfig wWand = Weapon("wand", "Wand", "A fast magic bolt, 10 damage for 4 mana.", staff, wand,
                Headed(0.3f, 0.02f, 0.1f, Bone, WeaponHead.Orb, new Vector3(0.04f, 0.04f, 0.04f), new Color(0.55f, 0.75f, 1f)), null);
            WeaponConfig wRitual = Weapon("ritual_dagger", "Ritual dagger", "Each hit gives back 6 mana.", ritualDagger, null,
                Blade(0.26f, 0.04f, 0.01f, 0.11f, true, new Color(0.6f, 0.5f, 0.55f)), null);
            WeaponConfig wOrb = Weapon("spell_orb", "Spell orb", "A slow orb, 22 and a 1.5 m burst, for 10 mana.", staff, spellOrb,
                Headed(0.05f, 0.03f, 0.1f, Wood, WeaponHead.Orb, new Vector3(0.16f, 0.16f, 0.16f), new Color(0.75f, 0.4f, 1f)), null);

            // The classes' own weapons keep their models.
            // The longsword is stood in the hand as the others are: as the prop that hung there it struck with its flat.
            if (Held(wLongsword, "Longsword/Longsword.glb", 1.251f, 0f))
            {
                wLongsword.HeldFlip = true;   // its file stands on its point
                CopyToClass(wLongsword, fighter);
            }
            CopyHeld(ranger, wLongbow);
            CopyHeld(rogue, wDaggers);
            CopyHeld(wizard, wStaff);

            // Step 35: the other weapons' own models (CREDITS.md).
            Held(wGreatsword, "Decor/zweihander.glb", 1.6f, 0.12f);
            Held(wMace, "DecorPH/ornate_medieval_mace/ornate_medieval_mace_2k.gltf", 0.7f, 0.08f);
            Held(wSpear, "Decor/spear.glb", 2.0f, 0.3f);
            Held(wShortSword, "Decor/short_sword.glb", 0.78f, 0.1f);
            if (FlightModels.Knife() != null) Held(wThrowing, "Decor/Made/flight_knife.prefab", 0.26f, 0.1f);
            Held(wWand, "Decor/wand.glb", 0.4f, 0.1f);
            Held(wRitual, "Decor/ritual_dagger.glb", 0.38f, 0.1f);
            // How each file lies, set every build (it follows the file, not taste): the greatsword's hilt is at
            // its far end, so it was held by the point; the short sword and the spear were saved lying at an
            // angle and were held askew. Squared and turned, each still reaches exactly as far.
            wGreatsword.HeldFlip = true;
            wShortSword.Held.Square = true;
            wSpear.Held.Square = true;
            // Short weapons showed only a tip above the bottom of the screen: they rest higher.
            Raise(wDaggers, 0.1f);
            Raise(wShortSword, 0.12f);
            Raise(wRitual, 0.12f);
            Raise(wWand, 0.14f);
            Raise(wThrowing, 0.15f);

            // Step 36: models for the last five stand-ins (all already in the project; CREDITS.md). Each
            // melee one is sized so its top is where the stand-in's was: the drawn weapon is the hitbox.
            if (Held(wAxeShield, "Decor/bearded_axe.glb", 0.8f, 0.095f))
            {
                // One piece, centred on its handle: the head hangs to one side and would pull it off the fist.
                wAxeShield.HeldGripPart = "handle";
                wAxeShield.HeldTipPart = "";
                wAxeShield.Held.Square = true;
                wAxeShield.Held.OffHand = WeaponModels.Shield();
                wAxeShield.Held.OffHandTurn = new Vector3(0f, 180f, 0f);   // one sees the back of one's own shield, and one's hand on its handle
                wAxeShield.Held.OffHandSize = 0.5f;
            }
            if (Held(wKnives, "Decor/seax.glb", 0.44f, 0f)) wKnives.Held.Square = true;   // a pair: Visual.Twin puts the second in the other fist
            if (WeaponModels.Crossbow() != null && Held(wCrossbow, "Decor/Made/held_crossbow.prefab", 0.72f, 0.3f)) Aim(wCrossbow, 0.1f, Vector3.zero);
            if (WeaponModels.HandCrossbow() != null && Held(wHandCrossbow, "Decor/Made/held_hand_crossbow.prefab", 0.36f, 0.3f)) Aim(wHandCrossbow, 0.12f, new Vector3(0f, 180f, 0f));   // the file points backwards
            if (Held(wOrb, "Decor/crystal_ball.glb", 0.2f, 0f))
            {
                // The ball alone, without its stand and the mist shell (it draws black), over the open palm; the glass is lit from inside.
                wOrb.HeldParts = "Ball";
                wOrb.HeldLength = 0.13f;
                wOrb.HeldGripAt = 0.5f;
                wOrb.HeldOffset = Vector3.zero;
                wOrb.Held.GlowPart = "Ball";
                Raise(wOrb, 0.2f);
            }

            // The player's own arms and hands.
            WeaponHands.Fill(wLongsword, wGreatsword, wMace, wAxeShield, wLongbow, wCrossbow, wKnives, wSpear, wDaggers, wShortSword, wThrowing, wHandCrossbow, wStaff, wWand, wRitual, wOrb);
            foreach ((ClassConfig who, WeaponConfig own) in new[] { (fighter, wLongsword), (ranger, wLongbow), (rogue, wDaggers), (wizard, wStaff) }) who.Held.Hands = own.Held.Hands;
            var hands = LoadOrCreate<HandsConfig>("HandsConfig", _ => { });
            foreach (ClassConfig who in new[] { fighter, ranger, rogue, wizard })
            {
                who.Hands = hands;
                who.Arms = ArmsModel.InBracers();   // bare fingers; gloves and gauntlets come with the armour
            }

            fighter.Weapons = new[] { wLongsword, wGreatsword, wMace, wAxeShield };
            ranger.Weapons = new[] { wLongbow, wCrossbow, wKnives, wSpear };
            rogue.Weapons = new[] { wDaggers, wShortSword, wThrowing, wHandCrossbow };
            wizard.Weapons = new[] { wStaff, wWand, wRitual, wOrb };
            foreach (ClassConfig c in new[] { fighter, ranger, rogue, wizard }) EditorUtility.SetDirty(c);

            OfferInShop();
            SizeInBag();
            AssetDatabase.SaveAssets();
        }

        // Writes a moveset unless the asset already has the same attacks (by name and path) in order.
        private static void Moveset(LongswordConfig c, string displayName, SwingStep[] steps, float grip, float bladeRadius, float blockChip)
        {
            if (c == null) return;
            bool same = c.Steps != null && c.Steps.Length == steps.Length;
            for (int i = 0; same && i < steps.Length; i++)
                same = c.Steps[i].Name == steps[i].Name && c.Steps[i].Path == steps[i].Path && c.Steps[i].Reach >= 0.5f;
            EditorUtility.SetDirty(c);   // written out even when unchanged, so the file holds every field
            if (same && c.DisplayName == displayName) return;
            c.DisplayName = displayName;
            c.Steps = steps;
            c.Grip = grip;
            c.BladeRadius = bladeRadius;
            c.BlockChip = blockChip;
            EditorUtility.SetDirty(c);
            Debug.Log($"[Gravelight] {displayName}: moveset written ({steps.Length} attacks).");
        }

        // Moves every attack still at an old reach out to the new one.
        private static void Longer(LongswordConfig c, float oldReach, float newReach)
        {
            if (c == null || c.Steps == null) return;
            for (int i = 0; i < c.Steps.Length; i++)
                if (Mathf.Approximately(c.Steps[i].Reach, oldReach)) c.Steps[i].Reach = newReach;
            EditorUtility.SetDirty(c);
        }

        // Writes the sweet spot and weight once; after that the asset's own (tuned) values stand.
        private static void Feel(LongswordConfig c, float sweetFrom, float hiltDamage, float held, float swinging)
        {
            if (c == null || c.FeelSet) return;
            c.SweetSpotStart = sweetFrom;
            c.HiltDamage = hiltDamage;
            c.HeldMoveSpeed = held;
            c.SwingMoveSpeed = swinging;
            c.FeelSet = true;
            EditorUtility.SetDirty(c);
        }

        private static SwingStep Step(string name, SwingPath path, float damage, float windup, float active, float recovery, float reach, int hits = 1) =>
            new SwingStep { Name = name, Path = path, Damage = damage, Windup = windup, Active = active, Recovery = recovery, Reach = reach, Hits = hits };

        private static WeaponVisual Blade(float length, float width, float thickness, float grip, bool guard, Color tint) => new WeaponVisual
        {
            BladeLength = length, BladeWidth = width, BladeThickness = thickness, GripLength = grip, Crossguard = guard, Tint = tint, StandIn = true,
        };

        private static WeaponVisual Headed(float shaft, float width, float grip, Color shaftTint, WeaponHead head, Vector3 headSize, Color headTint)
        {
            WeaponVisual v = Blade(shaft, width, width, grip, false, shaftTint);
            v.Head = head;
            v.HeadSize = headSize;
            v.HeadTint = headTint;
            return v;
        }

        private static WeaponVisual Shielded(WeaponVisual v)
        {
            v.Shield = true;
            return v;
        }

        private static WeaponVisual Twin(WeaponVisual v)
        {
            v.Twin = true;
            return v;
        }

        // Gives a weapon its own held model. Size and grip are written once; values tuned afterwards are kept.
        // True when the weapon holds the model (so what follows from the file itself can be set).
        private static bool Held(WeaponConfig w, string modelPath, float length, float gripAt)
        {
            if (w == null) return false;
            var model = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Gravelight/Models/" + modelPath);
            if (model == null) return false;
            if (w.HeldModel != model)
            {
                w.HeldModel = model;
                w.HeldParts = "";
                w.HeldLength = length;
                w.HeldGripAt = gripAt;
            }
            EditorUtility.SetDirty(w);
            return true;
        }

        // Rests a short weapon higher on screen. Written while unset; a value tuned afterwards is kept.
        private static void Raise(WeaponConfig w, float metres)
        {
            if (w == null || w.Held.Raise > 0f) return;
            w.Held.Raise = metres;
            EditorUtility.SetDirty(w);
        }

        // A weapon that is aimed, not swung: level, pointing ahead, its grip point on the fist itself.
        private static void Aim(WeaponConfig w, float raise, Vector3 turn)
        {
            w.Held.Aimed = true;
            w.Held.Turn = turn;
            w.HeldOffset = Vector3.zero;
            Raise(w, raise);
        }

        private static void CopyToClass(WeaponConfig from, ClassConfig to)
        {
            from.HeldOffset = new Vector3(0f, -0.164f, 0f);
            to.HeldModel = from.HeldModel;
            to.HeldParts = from.HeldParts;
            to.HeldGripPart = from.HeldGripPart;
            to.HeldTipPart = from.HeldTipPart;
            to.HeldLength = from.HeldLength;
            to.HeldGripAt = from.HeldGripAt;
            to.HeldFlip = from.HeldFlip;
            to.HeldYaw = from.HeldYaw;
            to.HeldOffset = from.HeldOffset;
        }

        private static void CopyHeld(ClassConfig from, WeaponConfig to)
        {
            to.HeldModel = from.HeldModel;
            to.HeldParts = from.HeldParts;
            to.HeldGripPart = from.HeldGripPart;
            to.HeldTipPart = from.HeldTipPart;
            to.HeldLength = from.HeldLength;
            to.HeldGripAt = from.HeldGripAt;
            to.HeldFlip = from.HeldFlip;
            to.HeldYaw = from.HeldYaw;
            to.HeldOffset = from.HeldOffset;
            to.Held = from.Held;
            EditorUtility.SetDirty(to);
        }

        private static LongswordConfig Melee(string name, Action<LongswordConfig> init) => LoadOrCreate(name, init);

        private static BowConfig Ranged(string name, Action<BowConfig> init) => LoadOrCreate(name, init);

        // A weapon's identity and links are set every build; its look only when it is made.
        private static WeaponConfig Weapon(string itemId, string displayName, string summary, LongswordConfig melee, BowConfig ranged,
            WeaponVisual visual, ItemCount[] ammo)
        {
            WeaponConfig w = LoadOrCreate<WeaponConfig>(ToAssetName(itemId), x =>
            {
                x.Visual = visual;
                x.ExtraLoadout = ammo ?? new ItemCount[0];
                x.Summary = summary;
            });
            w.ItemId = itemId;
            w.DisplayName = displayName;
            w.Melee = melee;
            w.Ranged = ranged;
            EditorUtility.SetDirty(w);
            return w;
        }

        private static string ToAssetName(string itemId)
        {
            var parts = itemId.Split('_');
            for (int i = 0; i < parts.Length; i++) parts[i] = char.ToUpperInvariant(parts[i][0]) + parts[i].Substring(1);
            return string.Concat(parts) + "Weapon";
        }

        private static readonly (string id, int price, int count)[] Offers =
        {
            ("greatsword", 120, 1), ("mace", 100, 1), ("axe_shield", 110, 1),
            ("crossbow", 130, 1), ("hunting_knives", 90, 1), ("spear", 100, 1),
            ("short_sword", 90, 1), ("throwing_knives", 80, 1), ("hand_crossbow", 110, 1),
            ("wand", 100, 1), ("ritual_dagger", 80, 1), ("spell_orb", 140, 1),
            ("bolts", 25, 15),
        };

        // The quartermaster sells every weapon and the bolts (added when missing).
        private static void OfferInShop()
        {
            var shop = AssetDatabase.LoadAssetAtPath<ShopConfig>("Assets/Gravelight/Config/ShopConfig.asset");
            if (shop == null) return;
            var items = new List<ItemOffer>(shop.Items ?? new ItemOffer[0]);
            foreach ((string id, int price, int count) in Offers)
                if (!items.Exists(o => o.ItemId == id)) items.Add(new ItemOffer(id, price, count));
            shop.Items = items.ToArray();
            if (shop.Merchants != null)
                for (int m = 0; m < shop.Merchants.Length; m++)
                {
                    if (shop.Merchants[m].Kind != MerchantKind.Wares || shop.Merchants[m].ItemIds == null || Array.IndexOf(shop.Merchants[m].ItemIds, "longsword") < 0) continue;
                    var ids = new List<string>(shop.Merchants[m].ItemIds);
                    int at = Mathf.Max(0, ids.IndexOf("arrows"));
                    foreach (var (id, _, _) in Offers)
                        if (!ids.Contains(id)) ids.Insert(at++, id);
                    shop.Merchants[m].ItemIds = ids.ToArray();
                    break;
                }
            EditorUtility.SetDirty(shop);
        }

        private static readonly (string id, int w, int h)[] Sizes =
        {
            ("greatsword", 5, 1), ("mace", 3, 1), ("axe_shield", 3, 2), ("crossbow", 3, 2), ("hunting_knives", 2, 1), ("spear", 5, 1),
            ("short_sword", 3, 1), ("throwing_knives", 2, 1), ("hand_crossbow", 2, 1), ("wand", 2, 1), ("ritual_dagger", 2, 1),
            ("spell_orb", 1, 1), ("bolts", 2, 1),
        };

        private static void SizeInBag()
        {
            var raid = AssetDatabase.LoadAssetAtPath<RaidConfig>("Assets/Gravelight/Config/RaidConfig.asset");
            if (raid == null) return;
            var sizes = new List<ItemSize>(raid.ItemSizes ?? new ItemSize[0]);
            foreach ((string id, int w, int h) in Sizes)
                if (!sizes.Exists(s => s.ItemId == id)) sizes.Add(new ItemSize(id, w, h));
            raid.ItemSizes = sizes.ToArray();
            EditorUtility.SetDirty(raid);
        }

        private static T LoadOrCreate<T>(string name, Action<T> init) where T : ScriptableObject
        {
            string path = $"{Dir}/{name}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null) return existing;
            var created = ScriptableObject.CreateInstance<T>();
            init?.Invoke(created);
            AssetDatabase.CreateAsset(created, path);
            return created;
        }
    }
}
