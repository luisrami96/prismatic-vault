using System.Drawing;

namespace PrismaticVault;

public static class GameData
{
    public static IReadOnlyList<ClassProfile> Classes { get; } = BuildClasses();
    public static IReadOnlyList<Biome> Biomes { get; } = BuildBiomes();

    public static ClassProfile GetClass(CharacterClass cls) => Classes.First(c => c.Class == cls);

    public static Biome GetBiome(string id) => Biomes.FirstOrDefault(b => b.Id == id) ?? Biomes[0];

    public static Biome? NextBiome(string currentId)
    {
        var index = Biomes.ToList().FindIndex(b => b.Id == currentId);
        return index >= 0 && index + 1 < Biomes.Count ? Biomes[index + 1] : null;
    }

    public static IReadOnlyList<string> Npcs { get; } = new[]
    {
        "Ysmer the Map-Mender",
        "Captain Orl of the Vermilion Gate",
        "Nessa Brightbasin, kettle-saint of the lower market",
        "Scholar Paelum Quill",
        "Healer Oryn of the Nine Candles",
        "The Velvet Moth",
        "Tavern-knight Boro Thricepaid",
        "Sister Caldrin of the Dust Choir",
        "Marn Vell, keeper of cracked bells",
        "A smiling traveler with a glass eye"
    };

    public static IReadOnlyList<string> SideQuestNames { get; } = new[]
    {
        "Candles for the Lost Gate",
        "The Cartographer's Missing Ink",
        "Three Bells Beneath the Mire",
        "A Scholar's Tooth of Brass",
        "Moonwater for an Unquiet Saint",
        "The Velvet Moth's Impossible Favor",
        "Runes Stolen by Rain",
        "The Healer's Unlit Lantern"
    };

    private static IReadOnlyList<ClassProfile> BuildClasses()
    {
        return new List<ClassProfile>
        {
            new()
            {
                Class = CharacterClass.Warrior,
                Title = "Warrior of the Ember Banner",
                Lore = "A front-line oathkeeper trained in shield circles and monster-slaying marches.",
                Strengths = "High health, armor, reliable weapon damage, strong against bosses.",
                Weaknesses = "Low mana, weaker lore checks, fewer answers to curses.",
                StartingStats = new Stats { Might = 5, Mind = 1, Agility = 2, Spirit = 2, Vitality = 5 },
                HpBase = 38,
                ManaBase = 8,
                StartingItems = new List<Item>
                {
                    Weapon("Dawnforged Longblade", "Common", 2, "d8", "A plain steel sword with a red sunrise stamped into the guard.", ("Might", 1)),
                    Armor("Tower Buckler and Ringmail", "Common", 2, "Heavy mail and a shield scarred by old tournament paint.", ("Vitality", 1)),
                    Consumable("Iron Ration", "Common", "Heal", 16, "Salted bread, smoked roots, and a bitter vigor cordial."),
                    Consumable("Fire Flask", "Uncommon", "Bomb", 14, "A clay flask of ember oil that bursts in a bright splash.")
                },
                Abilities = new List<Ability>
                {
                    Ability("war_strike", "Banner Strike", "A clean weapon attack with a d20 to hit and weapon damage.", "Might", "d8", 1, 0, "Your blade draws a red arc through the torchlight."),
                    Ability("war_guard", "Iron Bulwark", "Raise guard, reducing incoming damage and gaining advantage on the next Might check.", "Vitality", "d4", 1, 0, "You plant your feet like a gate made stubborn."),
                    Ability("war_cleave", "Cinder Cleave", "A sweeping strike that can hit every enemy.", "Might", "d8", 1, 3, "Sparks scatter as your weapon carves a half-circle.", targetsAll: true, level: 2),
                    Ability("war_break", "Oathbreaker Bash", "Heavy d10 blow with a chance to stun.", "Might", "d10", 1, 5, "Shield and steel land with judgment.", status: "Stunned", chance: 30, level: 4),
                    Ability("war_saga", "Red Banner Finale", "A boss-killing d12 attack empowered by your missing health.", "Might", "d12", 2, 8, "You strike as if the whole campaign has led to this beat.", level: 7)
                },
                Passives = new List<PassiveSkill>
                {
                    Passive("war_poise", "Shield Discipline", "Gain +1 Vitality and +8 maximum health.", level: 2, hp: 8, vitality: 1),
                    Passive("war_edge", "Relentless Edge", "Gain +1 Might for stronger weapon hits.", level: 3, might: 1),
                    Passive("war_banner", "Banner Heart", "Gain +1 Spirit and +6 health against curses.", level: 5, hp: 6, spirit: 1)
                }
            },
            new()
            {
                Class = CharacterClass.Mage,
                Title = "Mage of the Choirglass Thesis",
                Lore = "A scholar of color, heat, frost, and illegal equations written in starlight.",
                Strengths = "High mana, wide elemental damage, strong lore and arcane checks.",
                Weaknesses = "Fragile health, weaker armor, risky critical failures.",
                StartingStats = new Stats { Might = 1, Mind = 6, Agility = 2, Spirit = 3, Vitality = 2 },
                HpBase = 24,
                ManaBase = 34,
                StartingItems = new List<Item>
                {
                    Weapon("Starwood Staff", "Common", 1, "d6", "A dark staff that hums when pointed at locked doors.", ("Mind", 1)),
                    Armor("Ink-Sewn Robe", "Common", 1, "A robe lined with defensive margin notes.", ("Mind", 1)),
                    Consumable("Blue Mana Phial", "Common", "Mana", 18, "A cordial of cold blue sparks."),
                    Consumable("Blue Mana Phial", "Common", "Mana", 18, "A cordial of cold blue sparks.")
                },
                Abilities = new List<Ability>
                {
                    Ability("mag_bolt", "Emberlance", "A precise fire spell that rolls d20 plus Mind to hit.", "Mind", "d8", 1, 2, "A red-gold spear of heat answers your gesture."),
                    Ability("mag_ward", "Prism Ward", "Conjure a guard of refracted color and restore a little mana.", "Mind", "d4", 1, 0, "Light folds into a small, faithful wall.", guard: true),
                    Ability("mag_frost", "Frost Glyph", "d10 cold damage with a chance to Weaken.", "Mind", "d10", 1, 4, "A white rune opens like a winter eye.", status: "Weakened", chance: 35, level: 2),
                    Ability("mag_chain", "Violet Chain", "Arc lightning hits every enemy.", "Mind", "d8", 1, 6, "Purple links leap from foe to foe.", targetsAll: true, level: 4),
                    Ability("mag_nova", "Prism Nova", "A spectacular two-dice spell that burns through boss armor.", "Mind", "d12", 2, 10, "All colors arrive at once and refuse to be quiet.", level: 7)
                },
                Passives = new List<PassiveSkill>
                {
                    Passive("mag_focus", "Glass-Mind Focus", "Gain +1 Mind and +5 maximum mana.", level: 2, mana: 5, mind: 1),
                    Passive("mag_breath", "Quiet Casting", "Gain +1 Agility for better defense while casting.", level: 3, agility: 1),
                    Passive("mag_archive", "Living Archive", "Gain +1 Spirit and +8 maximum mana.", level: 5, mana: 8, spirit: 1)
                }
            },
            new()
            {
                Class = CharacterClass.Rogue,
                Title = "Rogue of the Velvet Step",
                Lore = "A lock-singer, knife-dancer, and professional finder of doors that deny existing.",
                Strengths = "High evasion, critical hits, traps, stealth events, loot quality.",
                Weaknesses = "Moderate health, relies on momentum, weaker against armored spirits.",
                StartingStats = new Stats { Might = 2, Mind = 3, Agility = 6, Spirit = 1, Vitality = 3 },
                HpBase = 30,
                ManaBase = 16,
                StartingItems = new List<Item>
                {
                    Weapon("Twin Lark Knives", "Common", 2, "d6", "Fast little blades balanced for unfair questions.", ("Agility", 1)),
                    Armor("Stitched Shadow-Leather", "Common", 1, "Supple armor with pockets where pockets should not fit.", ("Agility", 1)),
                    Trinket("Copper Lock-Song Picks", "Common", 1, "Tools that hum near hidden hinges.", ("Mind", 1)),
                    Consumable("Smoke Pellet", "Common", "Cure", 10, "A small pellet that breaks hostile focus and clears poison.")
                },
                Abilities = new List<Ability>
                {
                    Ability("rog_stab", "Backstep Cut", "A quick d6 attack that crits hard on a natural 20.", "Agility", "d6", 2, 0, "You are gone from one shadow and present in another."),
                    Ability("rog_smoke", "Smoke Step", "Guard and cleanse one bad status if the dice favor you.", "Agility", "d4", 1, 2, "Grey smoke takes your outline for a walk.", guard: true),
                    Ability("rog_trick", "Trap Trick", "Weaponize a pocket snare, damaging all enemies.", "Mind", "d8", 1, 4, "A wire, a snap, a lesson.", targetsAll: true, status: "Bleeding", chance: 30, level: 2),
                    Ability("rog_venom", "Moon-Venom Needle", "Piercing d10 hit with poison chance.", "Agility", "d10", 1, 5, "A silver point finds the story's soft punctuation.", status: "Poisoned", chance: 45, level: 4),
                    Ability("rog_midnight", "Midnight Flourish", "Three d8 dice if the target is wounded.", "Agility", "d8", 3, 8, "Every candle briefly agrees that you were never there.", level: 7)
                },
                Passives = new List<PassiveSkill>
                {
                    Passive("rog_evasion", "Unkind Geometry", "Gain +1 Agility and +4 health.", level: 2, hp: 4, agility: 1),
                    Passive("rog_appraise", "Bright Appraisal", "Gain +1 Mind for traps, shops, and rare loot.", level: 3, mind: 1),
                    Passive("rog_grit", "Last Laugh", "Gain +1 Vitality and +6 health.", level: 5, hp: 6, vitality: 1)
                }
            },
            new()
            {
                Class = CharacterClass.Cleric,
                Title = "Cleric of the Nine Candles",
                Lore = "A healer, exorcist, and patient negotiator with gods that answer in weather.",
                Strengths = "Healing, spirit checks, curse resistance, party-of-one survivability.",
                Weaknesses = "Slower damage, mana management, vulnerable to silence and ambush.",
                StartingStats = new Stats { Might = 3, Mind = 2, Agility = 1, Spirit = 6, Vitality = 4 },
                HpBase = 34,
                ManaBase = 26,
                StartingItems = new List<Item>
                {
                    Weapon("Bell-Hammer of Oryn", "Common", 2, "d6", "A blunt weapon whose head rings softly near ghosts.", ("Spirit", 1)),
                    Armor("Linen Hauberk", "Common", 1, "Layered cloth blessed with candle ash.", ("Vitality", 1)),
                    Trinket("Nine-Candle Rosary", "Common", 1, "A warm loop of river pearls and prayer knots.", ("Spirit", 1)),
                    Consumable("Sunwater Draught", "Common", "Heal", 20, "A clear tonic that tastes like morning.")
                },
                Abilities = new List<Ability>
                {
                    Ability("clr_judgment", "Candle Judgment", "A radiant weapon spell that harms cursed foes cleanly.", "Spirit", "d8", 1, 1, "Pale gold fire gathers around your hand."),
                    Heal("clr_mend", "Mend Wounds", "Restore health with a d8 plus Spirit roll.", "Spirit", "d8", 2, "Your prayer stitches pain into quiet."),
                    Ability("clr_sanctify", "Sanctify Ground", "Guard, cleanse, and damage all spirits a little.", "Spirit", "d6", 1, 4, "The floor remembers it was once holy.", targetsAll: true, guard: true, level: 3),
                    Ability("clr_banish", "Ashbell Banishment", "d10 radiant damage with a chance to Weaken.", "Spirit", "d10", 1, 5, "A bell-note knocks darkness out of shape.", status: "Weakened", chance: 45, level: 4),
                    Heal("clr_dawn", "Dawn Litany", "Large healing and radiant retaliation.", "Spirit", "d12", 8, "You borrow sunrise from tomorrow.", level: 7)
                },
                Passives = new List<PassiveSkill>
                {
                    Passive("clr_candle", "Steady Flame", "Gain +1 Spirit and +5 maximum mana.", level: 2, mana: 5, spirit: 1),
                    Passive("clr_body", "Pilgrim's Endurance", "Gain +1 Vitality and +8 health.", level: 3, hp: 8, vitality: 1),
                    Passive("clr_study", "Sainted Scholarship", "Gain +1 Mind for relic lore.", level: 5, mind: 1)
                }
            }
        };
    }

    private static IReadOnlyList<Biome> BuildBiomes()
    {
        return new List<Biome>
        {
            Biome("city", "Glimmerdeep City", "Dense City", 1,
                "A vertical trade city built around a bottomless prism well. Rooftop bridges, red lanterns, and blue market awnings crowd every view.",
                "Ink-bright urban fantasy with painted rooftops, banners, brass lamps, and festival shadows.",
                "busy lutes, kettle drums, and market bells",
                Color.FromArgb(41, 78, 132), Color.FromArgb(202, 69, 82), Color.FromArgb(245, 190, 74),
                new[] { "a parade of masked guilds blocks the street", "a scholar drops a scroll that whispers your name", "rain steams off the lantern bridges" },
                new[] { "coin", "lantern", "guild", "silk" },
                new[]
                {
                    Enemy("Coinmask Cutpurse", "A nimble thief with mirrored coins stitched over one eye.", 14, 11, "d6", Color.Gold, agility: 4),
                    Enemy("Rooftop Imp", "A violet little saboteur that smells of chimney soot and stolen jam.", 12, 10, "d4", Color.MediumPurple, agility: 5, status: "Weakened"),
                    Enemy("Ink-Oath Duelist", "A contract killer whose blade writes promises in the air.", 18, 12, "d6", Color.Crimson, might: 4, agility: 3)
                },
                Enemy("The Scarlet Tollkeeper", "A mini-boss tax knight wearing a bell-shaped helm and too many receipts.", 42, 13, "d8", Color.OrangeRed, might: 5, vitality: 4)),

            Biome("dungeon", "The Murkspine Below", "Dark Dungeon", 2,
                "Old prison halls under the city where wet stone ribs hold chains, fungus lamps, and doors that breathe.",
                "Deep blues and sick green fire with thick shadows and carved bone arches.",
                "low drums, dripping water, and bowed metal",
                Color.FromArgb(18, 28, 47), Color.FromArgb(48, 96, 89), Color.FromArgb(136, 220, 166),
                new[] { "a door exhales dust and old names", "chain links drag somewhere beyond sight", "mushroom lamps flicker in warning" },
                new[] { "bone", "chain", "moss", "iron" },
                new[]
                {
                    Enemy("Mawlock Grub", "A pale cave creature with a jaw like a bear trap.", 20, 11, "d6", Color.PaleGreen, might: 4, vitality: 3),
                    Enemy("Rune-Gnawed Ratking", "A crown of old runes guides a swarm body.", 18, 12, "d6", Color.SeaGreen, agility: 4, status: "Poisoned"),
                    Enemy("Hollow Jailer", "A rusted guardian armor moved by a keyhole-shaped shadow.", 24, 13, "d8", Color.SlateGray, might: 4, vitality: 4)
                },
                Enemy("Murkspine Gate-Eater", "A toothy jail beast that has swallowed many doors and several warnings.", 58, 14, "d10", Color.LimeGreen, might: 6, vitality: 5, status: "Bleeding")),

            Biome("forest", "Elderbloom Wilds", "Ancient Forest", 3,
                "A forest old enough to have opinions. Flowers glow in impossible colors and paths rearrange themselves politely.",
                "Lush storybook greens, rose-gold pollen, mossy ruins, and luminous animal eyes.",
                "flutes, leaf-rattle, and distant antler horns",
                Color.FromArgb(31, 111, 76), Color.FromArgb(140, 196, 82), Color.FromArgb(255, 129, 165),
                new[] { "a ring of flowers turns to watch you pass", "a white stag leaves hoofprints full of stars", "a tree offers fruit with a written apology" },
                new[] { "bloom", "antler", "moss", "honey" },
                new[]
                {
                    Enemy("Briarthorn Lynx", "A forest beast with thorn whiskers and emerald eyes.", 26, 13, "d8", Color.ForestGreen, agility: 5, status: "Bleeding"),
                    Enemy("Pollen Witchlight", "A floating cluster of smiling gold motes.", 22, 12, "d6", Color.Khaki, mind: 4, spirit: 3, status: "Weakened"),
                    Enemy("Mossback Oathbear", "A heavy guardian beast with shrine stones in its fur.", 34, 12, "d8", Color.DarkOliveGreen, might: 5, vitality: 5)
                },
                Enemy("Antler-Queen Verovain", "A crown-wild mini-boss who speaks for the oldest roots.", 72, 15, "d10", Color.HotPink, spirit: 6, agility: 4, status: "Stunned")),

            Biome("mountain", "Glasswind Pass", "Mountain Pass", 4,
                "Knife-thin trails and turquoise ice bridges climb toward peaks that ring like crystal cups in storm wind.",
                "Bright snow, cobalt sky, prayer flags, angular cliffs, and wind-carved glass.",
                "high horns, frame drums, and glass chimes",
                Color.FromArgb(64, 124, 169), Color.FromArgb(233, 244, 255), Color.FromArgb(255, 99, 71),
                new[] { "a bridge of blue ice sings underfoot", "red flags snap out a warning rhythm", "a stone pilgrim points toward a hidden ledge" },
                new[] { "glass", "wind", "flag", "snow" },
                new[]
                {
                    Enemy("Skyhook Harrier", "A cliff raider with hooked boots and storm goggles.", 34, 14, "d8", Color.CornflowerBlue, agility: 5),
                    Enemy("Rune Soldier Outrider", "An old imperial construct with marching orders still burning.", 38, 15, "d8", Color.LightSteelBlue, might: 5, vitality: 4),
                    Enemy("Avalanche Howler", "A white-furred mountain beast that starts rockslides by singing.", 42, 13, "d10", Color.WhiteSmoke, might: 6, status: "Stunned")
                },
                Enemy("Captain Korr of the Rune Soldiers", "A disciplined mini-boss whose shield carries five dead banners.", 88, 16, "d10", Color.RoyalBlue, might: 6, vitality: 6, status: "Weakened")),

            Biome("swamp", "Mire of Whispered Lanterns", "Swamp", 5,
                "Black water, singing insects, and green lanterns that are either guides or teeth depending on the hour.",
                "Saturated teals, toxic yellows, reed silhouettes, mirror-water, and candlelit fog.",
                "soft drums, croaking bass, and wet glass harmonics",
                Color.FromArgb(20, 87, 75), Color.FromArgb(147, 180, 56), Color.FromArgb(255, 220, 93),
                new[] { "a lantern bobs closer though no hand holds it", "mud bubbles in the shape of old faces", "a reed boat passes with nobody aboard" },
                new[] { "mire", "lantern", "reed", "amber" },
                new[]
                {
                    Enemy("Lanternjaw Leech", "A slick cave creature with a glowing mouth and patient hunger.", 42, 13, "d8", Color.YellowGreen, vitality: 5, status: "Poisoned"),
                    Enemy("Bog-Mask Hexer", "A masked swamp mystic with a staff of wet candles.", 36, 14, "d8", Color.DarkSeaGreen, mind: 5, spirit: 4, status: "Weakened"),
                    Enemy("Reedbone Stalker", "A long-limbed hunter wearing the swamp as camouflage.", 40, 15, "d8", Color.OliveDrab, agility: 6, status: "Bleeding")
                },
                Enemy("Old Narl, Lantern Oracle", "A many-eyed swamp prophet wrapped in reeds, riddles, and poisonous light.", 98, 16, "d12", Color.GreenYellow, spirit: 7, mind: 5, status: "Poisoned")),

            Biome("desert", "Sunken Brass Expanse", "Desert Ruins", 6,
                "A desert of half-buried brass towers, scarab roads, and noon shadows that point the wrong way.",
                "Gold, lapis, coral banners, broken observatories, and sun-baked mechanical relics.",
                "oud strings, hand drums, and distant brass drones",
                Color.FromArgb(215, 157, 64), Color.FromArgb(71, 139, 171), Color.FromArgb(231, 76, 60),
                new[] { "a brass tower tolls under the sand", "scarabs arrange themselves into an arrow", "a mirage offers a cup of blue fire" },
                new[] { "brass", "scarab", "sun", "lapis" },
                new[]
                {
                    Enemy("Brass Scarab Swarm", "A clicking cloud of jeweled machines hungry for heat.", 48, 15, "d8", Color.Goldenrod, agility: 5, status: "Bleeding"),
                    Enemy("Sunken Rune Soldier", "A sand-choked construct with a bronze halberd.", 56, 16, "d10", Color.SandyBrown, might: 6, vitality: 5),
                    Enemy("Mirage Jackal", "A bright desert beast that attacks from three false angles.", 46, 15, "d8", Color.Orange, agility: 7, status: "Weakened")
                },
                Enemy("The Brass Scarab Regent", "A royal clockwork horror that wears a tiny ruined palace as a shell.", 118, 17, "d12", Color.DarkGoldenrod, might: 7, vitality: 7, status: "Stunned")),

            Biome("crystal", "Choirglass Caverns", "Crystal Cave", 7,
                "Vast caverns of singing crystal where every spell echoes as color and every lie cracks a wall.",
                "Neon mineral rainbows, translucent bridges, glowing water, and prismatic reflections.",
                "glass choir, celesta, and slow sub-bass pulses",
                Color.FromArgb(52, 55, 153), Color.FromArgb(46, 204, 184), Color.FromArgb(255, 112, 244),
                new[] { "a crystal records your last sentence and improves it", "rainbow dust falls upward", "a bridge appears when you hum the right note" },
                new[] { "crystal", "choir", "echo", "prism" },
                new[]
                {
                    Enemy("Shardling Skitterer", "A fast crystal guardian with six mirror legs.", 54, 16, "d8", Color.Aqua, agility: 6),
                    Enemy("Choirglass Sentinel", "A tall guardian whose voice becomes a blade.", 64, 17, "d10", Color.DeepSkyBlue, mind: 6, spirit: 5, status: "Stunned"),
                    Enemy("Prism Eel", "A cave creature swimming through air and reflected light.", 50, 16, "d8", Color.Fuchsia, agility: 7, status: "Weakened")
                },
                Enemy("Soprana, Crystal Guardian Prime", "A resonant mini-boss whose every wound becomes a different song.", 132, 18, "d12", Color.MediumTurquoise, mind: 7, spirit: 7, status: "Weakened")),

            Biome("graveyard", "Ashbell Necropolis", "Haunted Graveyard", 8,
                "A hillside city of tomb-bells, pale grass, and patient ghosts under a sky the color of old pewter.",
                "Lavender fog, bone-white monuments, teal soul-fire, and black cypress silhouettes.",
                "funeral bells, breathy choir, and quiet frame drum",
                Color.FromArgb(68, 57, 92), Color.FromArgb(169, 160, 188), Color.FromArgb(91, 232, 202),
                new[] { "a tomb bell rings for someone not dead yet", "a child's ghost asks for directions home", "ash falls like snow from a clear sky" },
                new[] { "ash", "bell", "ghost", "cypress" },
                new[]
                {
                    Enemy("Cursed Bell-Wraith", "A cursed spirit whose ribs ring like cracked bronze.", 62, 17, "d10", Color.MediumPurple, spirit: 6, status: "Weakened"),
                    Enemy("Gravewax Hound", "A candle-bodied beast tracking the warmth of blood.", 68, 16, "d10", Color.Plum, might: 6, agility: 5, status: "Bleeding"),
                    Enemy("Mourning Scholar", "A dead academic weaponizing footnotes and regret.", 58, 17, "d8", Color.Thistle, mind: 7, status: "Stunned")
                },
                Enemy("Saint Veyra of the Empty Bell", "A sorrowful mini-boss whose halo is a ring of silent tomb bells.", 148, 19, "d12", Color.MediumOrchid, spirit: 8, mind: 6, status: "Weakened")),

            Biome("temple", "The Underhymn Temple", "Underground Temple", 9,
                "A buried temple whose statues kneel upside-down, guarding the staircase into the Prism Vault's final wound.",
                "Deep red stone, ivory statues, molten glyphs, black water, and ceremonial gold.",
                "massive drums, low chant, and subterranean organ",
                Color.FromArgb(91, 24, 42), Color.FromArgb(206, 176, 102), Color.FromArgb(255, 93, 72),
                new[] { "an upside-down saint opens one stone eye", "black water reflects a future room", "molten glyphs crawl into a battle map" },
                new[] { "hymn", "ivory", "glyph", "relic" },
                new[]
                {
                    Enemy("Ivory Rune Soldier", "A temple construct carved from white stone and old obedience.", 72, 18, "d10", Color.AntiqueWhite, might: 7, vitality: 6),
                    Enemy("Underhymn Cantor", "A robed enemy singing commands into the architecture.", 68, 18, "d10", Color.IndianRed, mind: 7, spirit: 6, status: "Stunned"),
                    Enemy("Relic Maw", "A chest of holy relics grown teeth and a bad theology.", 76, 17, "d12", Color.DarkSalmon, might: 8, status: "Bleeding")
                },
                Enemy("The Sepulchral Sentinel", "A colossal temple warden with a furnace-heart full of broken vows.", 172, 20, "d12", Color.Firebrick, might: 8, vitality: 8, status: "Stunned")),

            Biome("final", "Chromavoid Throne", "Final Boss Realm", 10,
                "The last realm: a palace-shaped absence where stolen colors orbit a throne that wants the world quiet.",
                "Black velvet space, impossible color shards, white-hot outlines, and broken tabletop constellations.",
                "silent choir, heart drums, and distorted glass thunder",
                Color.FromArgb(12, 10, 24), Color.FromArgb(235, 235, 240), Color.FromArgb(255, 49, 133),
                new[] { "a lost color returns as a blade", "the floor becomes a star map of battles you survived", "a throne-sized shadow asks for your character sheet" },
                new[] { "void", "crown", "color", "finale" },
                new[]
                {
                    Enemy("Colorless Knight", "A rune soldier erased down to shape and malice.", 82, 19, "d12", Color.WhiteSmoke, might: 8, vitality: 7),
                    Enemy("Null Choir Seer", "A scholar-spirit speaking in missing hues.", 76, 19, "d10", Color.LightGray, mind: 8, spirit: 7, status: "Weakened"),
                    Enemy("Prism-Eaten Horror", "A cave creature grown too close to the final wound.", 90, 18, "d12", Color.DeepPink, might: 8, agility: 6, status: "Bleeding")
                },
                Enemy("Veyrath, the Colorless Sovereign", "The final boss: a crown of absence wearing a monarch made from stolen endings.", 260, 22, "d12", Color.HotPink, might: 9, mind: 9, spirit: 9, vitality: 9, status: "Stunned"))
        };
    }

    private static Biome Biome(string id, string name, string kind, int minLevel, string description, string visual, string mood, Color primary, Color secondary, Color accent, string[] events, string[] lootThemes, EnemyTemplate[] enemies, EnemyTemplate boss)
    {
        return new Biome
        {
            Id = id,
            Name = name,
            Kind = kind,
            MinLevel = minLevel,
            Description = description,
            VisualStyle = visual,
            MusicMood = mood,
            Primary = primary,
            Secondary = secondary,
            Accent = accent,
            Events = events,
            LootThemes = lootThemes,
            Enemies = enemies.ToList(),
            MiniBoss = boss
        };
    }

    private static EnemyTemplate Enemy(string name, string description, int hp, int ac, string die, Color accent, int might = 2, int mind = 2, int agility = 2, int spirit = 2, int vitality = 2, string status = "")
    {
        return new EnemyTemplate
        {
            Name = name,
            Description = description,
            BaseHp = hp,
            ArmorClass = ac,
            DamageDie = die,
            Accent = accent,
            Status = status,
            Stats = new Stats { Might = might, Mind = mind, Agility = agility, Spirit = spirit, Vitality = vitality }
        };
    }

    private static Ability Ability(string id, string name, string desc, string stat, string die, int dice, int mana, string flavor, bool targetsAll = false, bool guard = false, string status = "", int chance = 0, int level = 1)
    {
        return new Ability
        {
            Id = id,
            Name = name,
            Description = desc,
            Stat = stat,
            DamageDie = die,
            DamageDice = dice,
            ManaCost = mana,
            Flavor = flavor,
            TargetsAll = targetsAll,
            IsGuard = guard,
            Status = status,
            StatusChance = chance,
            LevelRequired = level
        };
    }

    private static Ability Heal(string id, string name, string desc, string stat, string die, int mana, string flavor, int level = 1)
    {
        return new Ability
        {
            Id = id,
            Name = name,
            Description = desc,
            Stat = stat,
            HealDie = die,
            IsHeal = true,
            ManaCost = mana,
            Flavor = flavor,
            LevelRequired = level
        };
    }

    private static PassiveSkill Passive(string id, string name, string desc, int level, int might = 0, int mind = 0, int agility = 0, int spirit = 0, int vitality = 0, int hp = 0, int mana = 0)
    {
        return new PassiveSkill
        {
            Id = id,
            Name = name,
            Description = desc,
            LevelRequired = level,
            HpBonus = hp,
            ManaBonus = mana,
            StatBonus = new Stats { Might = might, Mind = mind, Agility = agility, Spirit = spirit, Vitality = vitality }
        };
    }

    private static Item Weapon(string name, string rarity, int power, string die, string desc, params (string stat, int value)[] bonuses)
    {
        return Item(name, ItemType.Weapon, "Weapon", rarity, power, die, "", desc, 20 + power * 18, bonuses);
    }

    private static Item Armor(string name, string rarity, int power, string desc, params (string stat, int value)[] bonuses)
    {
        return Item(name, ItemType.Armor, "Armor", rarity, power, "", "", desc, 18 + power * 16, bonuses);
    }

    private static Item Trinket(string name, string rarity, int power, string desc, params (string stat, int value)[] bonuses)
    {
        return Item(name, ItemType.Trinket, "Trinket", rarity, power, "", "", desc, 24 + power * 20, bonuses);
    }

    private static Item Consumable(string name, string rarity, string effect, int power, string desc)
    {
        return Item(name, ItemType.Consumable, "", rarity, power, "", effect, desc, Math.Max(8, power), Array.Empty<(string, int)>());
    }

    private static Item Item(string name, ItemType type, string slot, string rarity, int power, string die, string effect, string desc, int value, params (string stat, int value)[] bonuses)
    {
        var item = new Item
        {
            Name = name,
            Type = type,
            Slot = slot,
            Rarity = rarity,
            Power = power,
            Dice = die,
            Effect = effect,
            Description = desc,
            Value = value
        };

        foreach (var (stat, bonus) in bonuses)
        {
            item.StatBonuses[stat] = bonus;
        }

        return item;
    }
}
