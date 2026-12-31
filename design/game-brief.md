# Game Brief: Gravelight

## In your words

> i want a medieval game where you play as 1 of 4 classes with their own unique choosable skills and perks fighter, ranger, rogue, wizard. you use your skills and various class-specific weapons to fight enemies that would fit in a medieval fantasy world to get treasure. enemies are fought 1-3 at a time preferably, any more than that and you get overwhelmed. use your own discretion to decide the class skills but i want rogue to be able to go invis and stay invis permanently as one choice for skill and i want mage to have a blink teleport as one choice. littered throughout the maps are locked safes, paintings with hidden things behind them, ritual skulls and tons or more things that require you having a specific item like a lockpick and/or beating a minigame to get the loot behind it.
>
> build the game in unity and i want the graphics to be highly realistic so if you need models just give me a list and i will find them

Answers to the questions (2026-11-30):
- Camera: first-person. Structure: raid and escape runs. Combat: weighty real-time action. Players: solo only.
- Death: lose loot and equipped gear. Maps: handmade, randomized contents. Hardware: high-end PC, HDRP.
- Minigames: lockpicking, safe dial cracking, ritual skull puzzles, hidden-mechanism search, "any more you can think of suggest to me for approval". Approved extras: trap disarming, warded rune vault, alchemist's seal, puzzle box, pickpocketing, cursed relic, winch and portcullis. (Mirror and light puzzle was not picked.)
- Loadout: 2 skills + 2 perks per raid. Enemies: dark fantasy mix. First build: 1 map, all 4 classes.
- Invisibility: "revealed with a cooldown on the invis skill".
- Class locks: "lockpicking requires a lockpick and can be done by anybody / safecracking and pickpocketing is rogue only / trap disarming and hidden mechanisms are ranger only / alchemist seal and ritual skulls are wizard only / puzzle box and Winch & portcullis are fighter only / warded rune vault is open to anybody with a legendary object to open it / Cursed relic can be done by anybody"
- Skills: "skills look good" (the kits in Reference A). Title: Gravelight.

**Pitch:** Pick a fighter, ranger, rogue or wizard, slip into a cursed manor, cut through its horrors a few at a time, crack its safes, paintings and ritual altars, and get out alive with the gold, or lose everything you carried in.

**Genre:** first-person dark-fantasy extraction looter with melee/ranged/spell combat.

**Controls:** *(guessed)* WASD move, mouse look, Shift sprint, Space dodge, Ctrl crouch, LMB attack / cast, RMB block or aim, Q and E the two skills, F interact, Tab inventory.

**Question:** Is a 15–25 minute raid of careful 1–3 enemy fights plus class-locked loot minigames tense and rewarding enough to want "one more raid"?

**Hooks:** each class opens different loot in the same manor (the rogue cracks the safe the fighter walks past); 1–3 enemies is a duel, 4+ is a death sentence; everything you bring in is at risk.

## Look and references
- Look: photoreal dark fantasy (HDRP): candlelit stone halls, volumetric fog, moonlight through leaded windows, wet stone and rotting wood, gold that glints in torchlight. Palette: cold blue-grey shadow, warm amber flame, gold for loot, sickly green for curses and the undead. Signature detail: loot and class-lockable objects catch a faint glint only the right class notices. *(guessed)*
- References: *(guessed)* Dark and Darker (first-person extraction, class kits), Escape from Tarkov (gear at risk), Elden Ring (weighty stamina combat), Thief (stealth looting, paintings and safes), Skyrim (lockpicking feel).
- View: 3D · Camera: first-person with visible arms and weapon, full body for shadows.

## First minute
*(guessed)* You stand in the stash room: pick a class, slot 2 skills and 2 perks, take a weapon and three lockpicks, and step through the gate. Fog, a dead garden, the manor's lit windows. A lone bandit by a well turns and charges; block, dodge, strike, and he falls, dropping a coin purse. Inside, the first room has a locked chest: the lockpick minigame opens it and gold spills out. Then a painting you can't open shows a rogue would have, and the hook lands.

## Challenge
*(guessed)* Real fights start inside the manor, from about minute 2: pairs and trios of enemies on patrols and in rooms. A fourth enemy joining makes you Overwhelmed (stamina stops regenerating and guard breaks faster), so you must pull, retreat, use doors and skills to split groups. Death costs the raid's loot and all equipped gear. Over the raid the manor gets harder: at 15 minutes the bells toll and roaming hunters spawn, pushing you toward an exit.

## Core loop
- Gear up in the stash: class, 2 skills, 2 perks, weapon, armor, tools (lockpicks, kits, reagents, legendary objects).
- Raid: fight in 1–3 enemy encounters, find and open locked loot with items and minigames.
- Extract at an open exit to bank the treasure, or die and lose all you carried.
- Spend gold at the shop on gear, tools and new skill and perk unlocks, then raid again with more at stake.

## Goal & fail state
- Goal: extract with as much treasure value as possible; a raid feels complete when you reach an exit carrying something worth the risk.
- Fail: health reaches 0, so the raid's loot and everything equipped is lost; the stash is safe.

## Features
- [ ] First-person controller with visible arms, stamina, sprint, crouch, dodge, block
- [ ] Combat: melee, bow/crossbow, spells; 1–3 enemies fair, 4+ triggers Overwhelmed
- [ ] 4 classes with weapon sets and 5 skills + 5 perks each; take 2 + 2 per raid (Reference A)
- [ ] 11 loot interactions with item requirements and class locks (Reference B)
- [ ] 5 enemy types + 1 elite with melee, ranged, caster and tracking AI (Reference C)
- [ ] One handmade map, Ashford Manor, with randomized enemy, loot and exit placement
- [ ] Extraction, death with gear loss, stash, gold, shop between raids

## Your systems
- Classes (fighter, ranger, rogue, wizard) · in the slice
- Choosable skills and perks · in the slice
- Class-specific weapons · in the slice
- Combat with 1–3 enemies, overwhelmed at 4+ · in the slice
- Loot minigames and item locks · in the slice
- Raid and escape with gear loss · in the slice
- Shop and stash between raids · thin stand-in *(guessed)*
- More maps · later

## Keep
-

## Avoid
- Mirror and light puzzle (offered, not picked).
- Large mobs: encounters stay at 1–3 enemies by design.

## Out of scope
- Multiplayer and co-op (solo only).
- More than one map in the first build.
- Story campaign, quests, dialogue.
- Crafting.
- Consoles and low-end PCs (HDRP on a high-end PC only).

## Build order
1. Fighter in a greybox room: first-person controller, stamina, block, dodge, melee vs. 1–3 bandits and the Overwhelmed rule. Lose by dying. Prove the fighting is fun first.
2. Raid loop: a greybox manor, lockpicking on chests, an exit, death with gear loss, a stash.
3. The other three classes, with all skills and perks (Vanish and Blink early).
4. The remaining 10 loot interactions with class locks and required items.
5. All enemy types and AI, including invisibility detection (hounds smell, cultists sense).
6. Ashford Manor art pass with the realistic models (design/model-list.md), HDRP lighting, audio.
7. Shop and unlocks, randomization, tuning.

---
**Kill condition:** if fights against two or three enemies still feel floaty or unfair after two tuning rounds of step 1.

**Who it's for / what they feel:** solo players who like tense, careful fights and the greed of one more safe before the exit.

**Games you love / don't:** *(guessed, unconfirmed)* Dark and Darker, Escape from Tarkov, Thief, Skyrim.

---

## Reference A: class kits (approved)

| Class | Weapons | Resource |
|---|---|---|
| Fighter | longsword, greatsword, mace, axe and shield | stamina |
| Ranger | longbow, crossbow, twin hunting knives, spear | stamina, arrows |
| Rogue | daggers, short sword, throwing knives, hand crossbow | stamina |
| Wizard | staff, wand, ritual dagger, spell orb | mana |

**Fighter.** Skills: Shield Bash (stagger), Whirlwind Cleave (hits all around), Charge (rush and knock down), Iron Stance (block everything for 3 s, reflect some damage), Battle Cry (nearby weak enemies flee briefly). Perks: Second Wind, Heavy Hitter, Thick Hide, Relentless, Bulwark.

**Ranger.** Skills: Volley (arrow rain on an area), Hunter's Mark (extra damage, seen through walls), Snare Trap (root), Wolf Companion, Disengage (leap back and fire). Perks: Eagle Eye, Scavenger, Tracker, Light Step, Steady Aim.

**Rogue.** Skills: **Vanish**, Shadowstep (teleport behind a target), Smoke Bomb (blind an area), Poisoned Blades (damage over time), Caltrops (slow pursuers). Perks: Backstab, Ambusher, Light Fingers, Fleet Foot, Escape Artist.
- Vanish rule: invisible with no time limit. Attacking or looting reveals the rogue and starts Vanish's cooldown; when it ends, Vanish can be cast again. Dire hounds track by scent and cultists sense invisible players nearby. *(the detection counters are guessed)*

**Wizard.** Skills: **Blink** (short-range teleport), Fireball, Frost Nova (freezes everything adjacent), Chain Lightning (up to 3 enemies), Arcane Ward (absorbs damage). Perks: Mana Font, Elemental Attunement, Arcane Sight, Spell Echo, Blood Magic.

## Reference B: loot interactions

| Interaction | Who | Required item | Minigame |
|---|---|---|---|
| Lockpicking (chests, doors) | anyone | lockpick (can break) | find the sweet spot by feel |
| Safe cracking | rogue only | none *(guessed)* | turn the dial, feel for clicks |
| Pickpocketing | rogue only | none | played on the sleeper themself: sneak up behind a sleeping or distracted enemy, whose purse swings on their belt over the thief's open hand; closed as it swings over it, the hand has it, and the dagger cuts it loose; closed at any other moment, it wakes them. One try |
| Trap disarming | ranger only | disarm kit *(guessed)* | played on the chest itself: lean in, feel its cords with the shears, and cut the slack one before the slow match burns down to the powder; failure fires the trap |
| Hidden mechanisms (paintings, levers, bookshelves) | ranger only | pry bar for nailed frames *(guessed)* | played on the thing itself: lean in with a candle, feel along it with a bare hand and press where its catch may be; it gives more the nearer that is, and the flame leans to it. It cannot fail |
| Alchemist's seal | wizard only | reagents *(guessed)* | played on the table itself: five painted jars stand before a glowing seal; the hand takes one and pours from it into the dish in the middle, and the sign of that lights up in the seal. After three it shows: the right three in the right order, which a note in the room tells, burn the seal out and leave gold in the dish; any others boil over and sting. Each mixture uses up one of the reagents |
| Ritual skulls | wizard only | ritual candles *(guessed)* | played on their table: four skulls whisper one after another where the true flame is, and some of them lie (a note in the room says how many); the wizard sets a lit candle on the one they believe in. In the right one the flame leaps up and burns on; on any other it turns cold, eats up the candle and bites, and they whisper anew |
| Puzzle box | fighter only | none | played on its lid: three enamelled rings, each with six signs; a fingertip pushes the ring it is on round by a sign, and another one goes along; when the suns of all three are at the mark the lid springs open. The rings stay as they were left |
| Winch & portcullis | fighter only | none | played on the winch itself: a hand on a spoke at each end of its wheel, which the weight of the gate rocks; whoever hauls while a spoke lifts the iron catch turns it on by one, and the gate goes up before their eyes; at any other moment the spokes tear away and it drops. The noise draws enemies |
| Warded rune vault | anyone | a legendary object (rare, used up) | repeat a rune sequence from memory, played on the doors themselves: six runes of a ward that is burnt into the wood light up one after another, each with its own note, and are touched in that order with the relic in the hand. After each of three rounds a ring of the ward breaks, then the doors swing open; a wrong rune throws the player back, hurt, and the ward is whole again |
| Cursed relic | anyone | holy water makes it safer *(guessed)* | played on the relic itself: holy water, if they have any, is poured over the skull and hisses; then both hands take it. It drains health all the while and twists to one side and the other; held upright it rises off its altar, and after five seconds of that the curse lets go of it. Let go before, it falls back to its place |

## Reference C: enemies, first build *(guessed, from "dark fantasy mix")*
- Bandit cutthroat: fast melee, works in pairs.
- Cultist: ranged caster; senses invisible players nearby.
- Skeleton warrior: shield and sword, blocks often.
- Ghoul: lunging grabber, weak to fire.
- Dire hound: fast, tracks invisible players by scent.
- Elite, Grave Knight: slow, heavily armored 1-on-1 duel guarding the treasury.

## Reference D: Ashford Manor *(guessed)*
Dead gardens and gatehouse → great hall → portrait gallery (paintings) → library (hidden levers) → servants' wing (pickpocketing, safes) → chapel (cursed relic) → cellars and crypt (ritual skulls, alchemist's seals) → treasury behind a portcullis (winch, warded rune vault, Grave Knight). Two of four exits open each raid, chosen at random.
