using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace PrismaticVault;

public static class GameRules
{
    public static Stats TotalStats(Player player)
    {
        var stats = player.BaseStats.Clone();

        foreach (var item in player.Equipment.All)
        {
            ApplyItemStats(stats, item);
        }

        var profile = GameData.GetClass(player.Class);
        foreach (var passiveId in player.LearnedPassiveIds)
        {
            var passive = profile.Passives.FirstOrDefault(p => p.Id == passiveId);
            if (passive is not null)
            {
                stats.Add(passive.StatBonus);
            }
        }

        return stats;
    }

    public static int MaxHp(Player player)
    {
        var profile = GameData.GetClass(player.Class);
        var stats = TotalStats(player);
        var passiveHp = profile.Passives.Where(p => player.LearnedPassiveIds.Contains(p.Id)).Sum(p => p.HpBonus);
        return profile.HpBase + stats.Vitality * 5 + player.Level * 7 + passiveHp;
    }

    public static int MaxMana(Player player)
    {
        var profile = GameData.GetClass(player.Class);
        var stats = TotalStats(player);
        var passiveMana = profile.Passives.Where(p => player.LearnedPassiveIds.Contains(p.Id)).Sum(p => p.ManaBonus);
        return profile.ManaBase + stats.Mind * 3 + stats.Spirit * 3 + player.Level * 3 + passiveMana;
    }

    public static int ArmorClass(Player player)
    {
        var stats = TotalStats(player);
        var armor = player.Equipment.Armor?.Power ?? 0;
        var trinket = player.Equipment.Trinket?.Tags.Contains("ward") == true ? 1 : 0;
        var guarded = player.StatusEffects.Any(s => s.Name == "Guarded") ? 2 : 0;
        return 8 + stats.Agility + armor + trinket + guarded;
    }

    public static string WeaponDie(Player player) => string.IsNullOrWhiteSpace(player.Equipment.Weapon?.Dice) ? "d6" : player.Equipment.Weapon!.Dice;

    public static int WeaponPower(Player player) => player.Equipment.Weapon?.Power ?? 1;

    public static int XpForNextLevel(Player player) => 70 + player.Level * 55;

    public static int DifficultyOffset(Difficulty difficulty) => difficulty switch
    {
        Difficulty.Story => -2,
        Difficulty.Standard => 0,
        Difficulty.Iron => 2,
        Difficulty.Mythic => 4,
        _ => 0
    };

    public static double EnemyHealthMultiplier(Difficulty difficulty) => difficulty switch
    {
        Difficulty.Story => 0.75,
        Difficulty.Standard => 1.0,
        Difficulty.Iron => 1.18,
        Difficulty.Mythic => 1.38,
        _ => 1.0
    };

    public static int DieSides(string die)
    {
        if (string.IsNullOrWhiteSpace(die))
        {
            return 6;
        }

        var trimmed = die.Trim().TrimStart('d', 'D');
        return int.TryParse(trimmed, out var sides) ? Math.Max(2, sides) : 6;
    }

    private static void ApplyItemStats(Stats stats, Item item)
    {
        foreach (var bonus in item.StatBonuses)
        {
            switch (bonus.Key)
            {
                case "Might": stats.Might += bonus.Value; break;
                case "Mind": stats.Mind += bonus.Value; break;
                case "Agility": stats.Agility += bonus.Value; break;
                case "Spirit": stats.Spirit += bonus.Value; break;
                case "Vitality": stats.Vitality += bonus.Value; break;
            }
        }
    }
}

public static class GameEngine
{
    private static readonly string[] TreasurePrefixes =
    {
        "Singing", "Candlelit", "Vermilion", "Moon-Forged", "Wildglass", "Brassbound", "Ash-Kissed", "Lantern", "Stormwritten", "Prismatic"
    };

    private static readonly string[] WeaponNouns = { "Blade", "Scepter", "Knife", "Hammer", "Spear", "Bow", "Staff", "Axe" };
    private static readonly string[] ArmorNouns = { "Wardcoat", "Mail", "Mantle", "Plate", "Leathers", "Hauberk", "Veil" };
    private static readonly string[] TrinketNouns = { "Ring", "Compass", "Rosary", "Charm", "Lens", "Bell", "Key" };

    public static GameState NewGame(CharacterClass characterClass)
    {
        var profile = GameData.GetClass(characterClass);
        var seed = unchecked((ulong)DateTime.UtcNow.Ticks ^ ((ulong)Environment.TickCount64 << 17) ^ (ulong)characterClass * 7919UL);
        var player = new Player
        {
            Name = profile.Title.Split(' ')[0],
            Class = characterClass,
            Gold = 45,
            BaseStats = profile.StartingStats.Clone()
        };

        foreach (var item in profile.StartingItems.Select(i => i.CloneFresh()))
        {
            if (item.Type is ItemType.Weapon or ItemType.Armor or ItemType.Trinket && player.Equipment.GetSlot(item.Slot) is null)
            {
                player.Equipment.SetSlot(item.Slot, item);
            }
            else
            {
                player.Inventory.Add(item);
            }
        }

        player.KnownAbilityIds = profile.Abilities.Where(a => a.LevelRequired <= 1).Select(a => a.Id).ToList();
        player.Hp = GameRules.MaxHp(player);
        player.Mana = GameRules.MaxMana(player);

        var state = new GameState
        {
            RandomSeed = seed,
            RngState = seed,
            Player = player,
            CurrentBiomeId = "city",
            StoryAct = 1,
            CampaignDay = 1,
            UnlockedBiomeIds = new HashSet<string> { "city", "dungeon" },
            Quests = new List<Quest>
            {
                new()
                {
                    Id = "main_prism_vault",
                    Name = "The Ten Stolen Colors",
                    Description = "The Prism Vault beneath Glimmerdeep is losing the colors that keep the realm alive.",
                    Goal = "Defeat each realm guardian and recover the color-shards before Veyrath unpaints the world.",
                    Progress = 1,
                    Target = 10,
                    IsMainQuest = true
                },
                new()
                {
                    Id = "first_descent",
                    Name = "A Door Beneath the Market",
                    Description = "Ysmer the Map-Mender believes the first color-shard is below the city's old prison halls.",
                    Goal = "Travel to The Murkspine Below and survive your first dungeon victory.",
                    Progress = 0,
                    Target = 1
                }
            }
        };

        AddNarration(state, "The Dungeon Master opens a lacquered screen painted with ten impossible landscapes.");
        AddNarration(state, $"You are the {profile.Title}. In Glimmerdeep City, the prism well has gone dull, and every candle burns with a thin grey edge.");
        AddNarration(state, "A d20 waits at the corner of the map. The campaign begins.");
        return state;
    }

    public static DiceRoll RollDice(GameState state, int count, int sides, int modifier, string reason, string actor = "DM")
    {
        count = Math.Clamp(count, 1, 20);
        sides = Math.Clamp(sides, 2, 100);
        var rng = new CampaignRng(state.RngState);
        var roll = new DiceRoll
        {
            Actor = actor,
            Reason = reason,
            Count = count,
            Sides = sides,
            Modifier = modifier
        };

        for (var i = 0; i < count; i++)
        {
            roll.Rolls.Add(rng.NextIntInclusive(1, sides));
        }

        state.RngState = rng.State;
        roll.Total = roll.Rolls.Sum() + modifier;
        if (sides == 20 && count == 1)
        {
            if (roll.Rolls[0] == 20) roll.Critical = "Critical Success";
            if (roll.Rolls[0] == 1) roll.Critical = "Critical Failure";
        }

        state.DiceLog.Add(roll);
        Trim(state.DiceLog, 120);
        return roll;
    }

    public static bool SkillCheck(GameState state, string stat, int dc, string reason)
    {
        var stats = GameRules.TotalStats(state.Player);
        var modifier = stats.Get(stat) + Math.Max(0, state.Player.Level / 2);
        var roll = RollDice(state, 1, 20, modifier, $"{reason} vs DC {dc}", state.Player.Name);

        if (roll.Critical == "Critical Success")
        {
            AddNarration(state, $"Critical success: the {stat} check sings. {reason} turns in your favor.");
            return true;
        }

        if (roll.Critical == "Critical Failure")
        {
            AddNarration(state, $"Critical failure: the d20 lands cruelly. {reason} becomes complicated.");
            return false;
        }

        var success = roll.Total >= dc;
        AddNarration(state, success
            ? $"Success: {reason} clears DC {dc} with a {roll.Total}."
            : $"Failure: {reason} misses DC {dc} with a {roll.Total}.");
        return success;
    }

    public static void Explore(GameState state)
    {
        if (state.ActiveEncounter is not null)
        {
            AddNarration(state, "The DM taps the battle map. Finish the current encounter before exploring.");
            return;
        }

        var biome = GameData.GetBiome(state.CurrentBiomeId);
        state.ShopOpen = false;
        var omen = RollDice(state, 1, 100, state.Player.Level, $"Random event in {biome.Name}");
        var eventLine = Pick(state, biome.Events);
        AddNarration(state, $"Exploration: {eventLine}.");

        if (state.CurrentBiomeId == "final" && state.StoryAct >= 10)
        {
            StartEncounter(state, boss: true);
            return;
        }

        if (omen.Total <= 14)
        {
            TriggerTrap(state, biome);
        }
        else if (omen.Total <= 31)
        {
            SearchForLoot(state, quality: 0);
        }
        else if (omen.Total <= 49)
        {
            TalkToNpc(state);
        }
        else if (omen.Total <= 76)
        {
            StartEncounter(state);
        }
        else if (omen.Total <= 92)
        {
            DiscoverClue(state);
        }
        else
        {
            AddNarration(state, "The DM grins and places a larger miniature on the table.");
            StartEncounter(state, boss: true);
        }
    }

    public static void DelveDeeper(GameState state)
    {
        if (state.ActiveEncounter is not null)
        {
            AddNarration(state, "Steel and spelllight already fill the room. Delve after the fight.");
            return;
        }

        state.ShopOpen = false;
        state.DungeonDepth++;
        var biome = GameData.GetBiome(state.CurrentBiomeId);
        var room = RollDice(state, 1, 12, state.DungeonDepth, $"Dungeon room table in {biome.Name}");
        AddNarration(state, $"Room {state.DungeonDepth}: the DM sketches a chamber in {biome.VisualStyle.ToLowerInvariant()}");

        if (state.DungeonDepth % 6 == 0 || room.Total >= 15)
        {
            StartEncounter(state, boss: state.DungeonDepth % 6 == 0);
            return;
        }

        if (room.Total <= 4)
        {
            TriggerTrap(state, biome);
        }
        else if (room.Total <= 8)
        {
            SearchForLoot(state, quality: 1);
        }
        else if (room.Total <= 11)
        {
            TalkToNpc(state);
        }
        else
        {
            DiscoverClue(state);
        }
    }

    public static void SearchForLoot(GameState state, int quality = 0)
    {
        if (state.ActiveEncounter is not null)
        {
            AddNarration(state, "Loot can wait until the blades stop moving.");
            return;
        }

        var stat = state.Player.Class switch
        {
            CharacterClass.Rogue => "Agility",
            CharacterClass.Mage => "Mind",
            CharacterClass.Cleric => "Spirit",
            _ => "Might"
        };
        var dc = 9 + GameData.GetBiome(state.CurrentBiomeId).MinLevel;
        if (SkillCheck(state, stat, dc, "Search hidden caches, loose stones, and suspicious glimmers"))
        {
            var item = GenerateLoot(state, quality + 1);
            state.Player.Inventory.Add(item);
            var gold = RollDice(state, 2, 10, GameData.GetBiome(state.CurrentBiomeId).MinLevel, "Loose gold").Total;
            state.Player.Gold += gold;
            AddNarration(state, $"Treasure found: {item.Name} ({item.Rarity}) and {gold} gold.");
        }
        else
        {
            TriggerTrap(state, GameData.GetBiome(state.CurrentBiomeId), light: true);
        }
    }

    public static void TalkToNpc(GameState state)
    {
        if (state.ActiveEncounter is not null)
        {
            AddNarration(state, "The enemy miniatures are not interested in polite conversation.");
            return;
        }

        var npc = Pick(state, GameData.Npcs);
        var stat = state.Player.Class switch
        {
            CharacterClass.Rogue => "Agility",
            CharacterClass.Mage => "Mind",
            CharacterClass.Cleric => "Spirit",
            _ => "Might"
        };

        AddNarration(state, $"{npc} steps into the scene with a secret and a price.");
        var success = SkillCheck(state, stat, 10 + state.StoryAct, $"Dialogue choice with {npc}");
        if (success)
        {
            var reward = RollDice(state, 1, 12, state.Player.Level, "NPC favor reward").Total;
            state.Player.Gold += reward;
            AddNarration(state, $"{npc} likes your answer and shares {reward} gold, a rumor, and a safer route.");
            MaybeAddSideQuest(state, npc);
            AdvanceQuest(state, "main_prism_vault", 0);
        }
        else
        {
            AddNarration(state, $"{npc} folds the secret away. The DM marks a tiny clock in the margin.");
            if (RollDice(state, 1, 6, 0, "Awkward consequence").Total <= 2)
            {
                StartEncounter(state);
            }
        }
    }

    public static void Rest(GameState state)
    {
        if (state.ActiveEncounter is not null)
        {
            AddNarration(state, "The DM shakes their head. No long rest inside initiative.");
            return;
        }

        var camp = RollDice(state, 1, 20, GameRules.TotalStats(state.Player).Spirit, "Camp safety", state.Player.Name);
        var hpGain = RollDice(state, 2, 8, state.Player.Level + GameRules.TotalStats(state.Player).Vitality, "Rest healing", state.Player.Name).Total;
        var manaGain = RollDice(state, 1, 10, GameRules.TotalStats(state.Player).Mind + GameRules.TotalStats(state.Player).Spirit, "Rest focus", state.Player.Name).Total;
        state.Player.Hp = Math.Min(GameRules.MaxHp(state.Player), state.Player.Hp + hpGain);
        state.Player.Mana = Math.Min(GameRules.MaxMana(state.Player), state.Player.Mana + manaGain);
        state.CampaignDay++;
        TickPlayerStatuses(state, resting: true);
        AddNarration(state, $"Rest: regain {hpGain} HP and {manaGain} mana. Day {state.CampaignDay} begins.");

        if (camp.Critical == "Critical Failure" || camp.Total < 8)
        {
            AddNarration(state, "A bad camp roll brings trouble to the firelight.");
            StartEncounter(state);
        }
    }

    public static void TravelTo(GameState state, string biomeId)
    {
        if (state.ActiveEncounter is not null)
        {
            AddNarration(state, "The battle map blocks the road. Finish the encounter first.");
            return;
        }

        var target = GameData.GetBiome(biomeId);
        if (!state.UnlockedBiomeIds.Contains(biomeId))
        {
            AddNarration(state, $"{target.Name} is still locked by story progress.");
            return;
        }

        if (state.Player.Level + 1 < target.MinLevel)
        {
            AddNarration(state, $"The DM warns that {target.Name} expects level {target.MinLevel}. You can still prepare elsewhere.");
            return;
        }

        state.CurrentBiomeId = biomeId;
        state.ShopOpen = false;
        state.CampaignDay++;
        var check = RollDice(state, 1, 20, GameRules.TotalStats(state.Player).Agility, $"Travel to {target.Name}", state.Player.Name);
        AddNarration(state, $"Travel: you arrive at {target.Name}. {target.Description}");
        if (check.Critical == "Critical Failure" || check.Total < 8)
        {
            AddNarration(state, "A travel complication tumbles onto the table.");
            TriggerTrap(state, target, light: true);
        }
    }

    public static void OpenShop(GameState state)
    {
        if (state.ActiveEncounter is not null)
        {
            AddNarration(state, "No merchant is brave enough to set up shop in the middle of this fight.");
            return;
        }

        state.ShopOpen = true;
        state.ShopStock.Clear();
        for (var i = 0; i < 6; i++)
        {
            state.ShopStock.Add(GenerateLoot(state, quality: i / 2, forShop: true));
        }

        state.ShopStock.Add(new Item
        {
            Name = "Sunwater Draught",
            Type = ItemType.Consumable,
            Rarity = "Common",
            Effect = "Heal",
            Power = 24,
            Value = 24,
            Description = "A clear tonic that restores health during desperate turns."
        });
        state.ShopStock.Add(new Item
        {
            Name = "Blue Mana Phial",
            Type = ItemType.Consumable,
            Rarity = "Common",
            Effect = "Mana",
            Power = 22,
            Value = 22,
            Description = "Cold blue sparks in a corked glass vial."
        });

        AddNarration(state, "A pop-up market appears: blankets, relic cases, hot tea, and weapons with suspicious histories.");
    }

    public static void BuyItem(GameState state, string itemId)
    {
        var item = state.ShopStock.FirstOrDefault(i => i.Id == itemId);
        if (item is null)
        {
            return;
        }

        if (state.Player.Gold < item.Value)
        {
            AddNarration(state, $"The merchant covers {item.Name}. You need {item.Value} gold.");
            return;
        }

        state.Player.Gold -= item.Value;
        state.Player.Inventory.Add(item);
        state.ShopStock.Remove(item);
        AddNarration(state, $"Purchased {item.Name} for {item.Value} gold.");
    }

    public static void EquipItem(GameState state, string itemId)
    {
        var item = state.Player.Inventory.FirstOrDefault(i => i.Id == itemId);
        if (item is null || item.Type is not (ItemType.Weapon or ItemType.Armor or ItemType.Trinket))
        {
            AddNarration(state, "That item cannot be equipped.");
            return;
        }

        var old = state.Player.Equipment.GetSlot(item.Slot);
        state.Player.Inventory.Remove(item);
        if (old is not null)
        {
            state.Player.Inventory.Add(old);
        }

        state.Player.Equipment.SetSlot(item.Slot, item);
        ClampPlayer(state);
        AddNarration(state, $"Equipped {item.Name}. The character sheet changes with a satisfying scratch of pencil.");
    }

    public static void UseItem(GameState state, string itemId)
    {
        var item = state.Player.Inventory.FirstOrDefault(i => i.Id == itemId);
        if (item is null)
        {
            return;
        }

        if (item.Type != ItemType.Consumable)
        {
            AddNarration(state, "Inspect or equip that item instead of using it.");
            return;
        }

        if (item.Effect == "Heal")
        {
            var healed = RollDice(state, 1, 8, item.Power, $"Use {item.Name}", state.Player.Name).Total;
            state.Player.Hp = Math.Min(GameRules.MaxHp(state.Player), state.Player.Hp + healed);
            AddNarration(state, $"{item.Name} restores {healed} HP.");
        }
        else if (item.Effect == "Mana")
        {
            var restored = RollDice(state, 1, 8, item.Power, $"Use {item.Name}", state.Player.Name).Total;
            state.Player.Mana = Math.Min(GameRules.MaxMana(state.Player), state.Player.Mana + restored);
            AddNarration(state, $"{item.Name} restores {restored} mana.");
        }
        else if (item.Effect == "Cure")
        {
            var removed = state.Player.StatusEffects.Count;
            state.Player.StatusEffects.Clear();
            state.Player.StatusEffects.Add(new StatusEffect { Name = "Guarded", Turns = 1, Power = 2 });
            AddNarration(state, $"{item.Name} clears {removed} status effect(s) and leaves you guarded.");
        }
        else if (item.Effect == "Bomb" && state.ActiveEncounter is not null)
        {
            var damage = RollDice(state, 2, 6, item.Power, $"Throw {item.Name}", state.Player.Name).Total;
            foreach (var enemy in state.ActiveEncounter.Enemies.Where(e => e.Hp > 0))
            {
                enemy.Hp = Math.Max(0, enemy.Hp - damage);
            }
            AddNarration(state, $"{item.Name} bursts for {damage} damage to every enemy.");
            if (state.ActiveEncounter.Enemies.All(e => e.Hp <= 0))
            {
                ResolveVictory(state);
            }
            else
            {
                EnemyPhase(state);
            }
        }
        else
        {
            AddNarration(state, $"{item.Name} fizzles. It needs a valid combat target.");
            return;
        }

        state.Player.Inventory.Remove(item);
    }

    public static void DropItem(GameState state, string itemId)
    {
        var item = state.Player.Inventory.FirstOrDefault(i => i.Id == itemId);
        if (item is null)
        {
            return;
        }

        state.Player.Inventory.Remove(item);
        AddNarration(state, $"Dropped {item.Name}. The DM gives it one last respectful nod.");
    }

    public static void InspectItem(GameState state, string itemId)
    {
        var item = state.Player.Inventory.Concat(state.Player.Equipment.All).FirstOrDefault(i => i.Id == itemId);
        if (item is null)
        {
            return;
        }

        var bonuses = item.StatBonuses.Count == 0 ? "no stat bonuses" : string.Join(", ", item.StatBonuses.Select(kv => $"+{kv.Value} {kv.Key}"));
        AddNarration(state, $"Inspect: {item.Name} [{item.Rarity}] power {item.Power}, value {item.Value}, {bonuses}. {item.Description}");
    }

    public static void TrainAbility(GameState state, string abilityId)
    {
        var profile = GameData.GetClass(state.Player.Class);
        var ability = profile.Abilities.FirstOrDefault(a => a.Id == abilityId);
        if (ability is null || state.Player.KnownAbilityIds.Contains(abilityId))
        {
            return;
        }

        if (state.Player.Level < ability.LevelRequired)
        {
            AddNarration(state, $"{ability.Name} requires level {ability.LevelRequired}.");
            return;
        }

        if (state.Player.SkillPoints <= 0)
        {
            AddNarration(state, "You need a skill point to train that ability.");
            return;
        }

        state.Player.SkillPoints--;
        state.Player.KnownAbilityIds.Add(abilityId);
        AddNarration(state, $"Trained ability: {ability.Name}. {ability.Flavor}");
    }

    public static void TrainPassive(GameState state, string passiveId)
    {
        var profile = GameData.GetClass(state.Player.Class);
        var passive = profile.Passives.FirstOrDefault(p => p.Id == passiveId);
        if (passive is null || state.Player.LearnedPassiveIds.Contains(passiveId))
        {
            return;
        }

        if (state.Player.Level < passive.LevelRequired)
        {
            AddNarration(state, $"{passive.Name} requires level {passive.LevelRequired}.");
            return;
        }

        if (state.Player.SkillPoints <= 0)
        {
            AddNarration(state, "You need a skill point to learn that passive.");
            return;
        }

        state.Player.SkillPoints--;
        state.Player.LearnedPassiveIds.Add(passiveId);
        state.Player.Hp = Math.Min(GameRules.MaxHp(state.Player), state.Player.Hp + passive.HpBonus);
        state.Player.Mana = Math.Min(GameRules.MaxMana(state.Player), state.Player.Mana + passive.ManaBonus);
        ClampPlayer(state);
        AddNarration(state, $"Learned passive: {passive.Name}. {passive.Description}");
    }

    public static void StartEncounter(GameState state, bool boss = false)
    {
        if (state.ActiveEncounter is not null)
        {
            return;
        }

        var biome = GameData.GetBiome(state.CurrentBiomeId);
        var rng = new CampaignRng(state.RngState);
        var enemies = new List<Enemy>();
        if (boss)
        {
            enemies.Add(CreateEnemy(state, biome.MiniBoss, boss: true));
        }
        else
        {
            var count = rng.NextIntInclusive(1, Math.Min(3, 1 + state.Player.Level / 2));
            state.RngState = rng.State;
            for (var i = 0; i < count; i++)
            {
                rng = new CampaignRng(state.RngState);
                var template = biome.Enemies[rng.NextInt(0, biome.Enemies.Count)];
                state.RngState = rng.State;
                enemies.Add(CreateEnemy(state, template, boss: false));
            }
        }

        state.ActiveEncounter = new Encounter
        {
            Enemies = enemies,
            IsBoss = boss,
            Description = boss ? $"Boss encounter in {biome.Name}" : $"Random encounter in {biome.Name}"
        };
        AddNarration(state, boss
            ? $"{biome.MiniBoss.Name} enters the battle map. The DM uses the large miniature."
            : $"Encounter: {string.Join(", ", enemies.Select(e => e.Name))}.");
    }

    public static void PlayerUseAbility(GameState state, string abilityId, int targetIndex)
    {
        var encounter = state.ActiveEncounter;
        if (encounter is null)
        {
            AddNarration(state, "No encounter is active.");
            return;
        }

        var ability = GameData.GetClass(state.Player.Class).Abilities.FirstOrDefault(a => a.Id == abilityId);
        if (ability is null || !state.Player.KnownAbilityIds.Contains(abilityId))
        {
            AddNarration(state, "That ability is not trained.");
            return;
        }

        if (state.Player.Mana < ability.ManaCost)
        {
            AddNarration(state, $"Not enough mana for {ability.Name}.");
            return;
        }

        state.Player.Mana -= ability.ManaCost;
        AddNarration(state, $"{state.Player.Name} uses {ability.Name}. {ability.Flavor}");

        if (ability.IsGuard)
        {
            state.Player.StatusEffects.RemoveAll(s => s.Name == "Guarded");
            state.Player.StatusEffects.Add(new StatusEffect { Name = "Guarded", Turns = 2, Power = 2 + state.Player.Level / 3 });
            if (ability.Id.Contains("smoke"))
            {
                state.Player.StatusEffects.RemoveAll(s => s.Name is "Poisoned" or "Bleeding" or "Weakened");
            }
        }

        if (ability.IsHeal)
        {
            var heal = RollDice(state, ability.Id == "clr_dawn" ? 2 : 1, GameRules.DieSides(ability.HealDie), GameRules.TotalStats(state.Player).Get(ability.Stat) + state.Player.Level, ability.Name, state.Player.Name).Total;
            state.Player.Hp = Math.Min(GameRules.MaxHp(state.Player), state.Player.Hp + heal);
            AddNarration(state, $"{ability.Name} restores {heal} HP.");
            if (ability.Id == "clr_dawn")
            {
                foreach (var enemy in encounter.Enemies.Where(e => e.Hp > 0))
                {
                    enemy.Hp = Math.Max(0, enemy.Hp - heal / 2);
                }
            }
        }
        else if (!ability.IsGuard || ability.TargetsAll || ability.DamageDice > 0)
        {
            var targets = ability.TargetsAll
                ? encounter.Enemies.Where(e => e.Hp > 0).ToList()
                : encounter.Enemies.Where(e => e.Hp > 0).Skip(Math.Clamp(targetIndex, 0, Math.Max(0, encounter.Enemies.Count - 1))).Take(1).ToList();

            if (targets.Count == 0)
            {
                targets = encounter.Enemies.Where(e => e.Hp > 0).Take(1).ToList();
            }

            foreach (var enemy in targets)
            {
                ResolveAttack(state, ability, enemy);
            }
        }

        if (encounter.Enemies.All(e => e.Hp <= 0))
        {
            ResolveVictory(state);
            return;
        }

        EnemyPhase(state);
    }

    public static void BasicAttack(GameState state, int targetIndex)
    {
        var profile = GameData.GetClass(state.Player.Class);
        var baseAbility = profile.Abilities.First(a => state.Player.KnownAbilityIds.Contains(a.Id));
        PlayerUseAbility(state, baseAbility.Id, targetIndex);
    }

    public static void AddNarration(GameState state, string line)
    {
        if (string.IsNullOrWhiteSpace(line))
        {
            return;
        }

        state.NarrationLog.Add(line.Trim());
        Trim(state.NarrationLog, 80);
    }

    public static Item GenerateLoot(GameState state, int quality = 0, bool forShop = false)
    {
        var biome = GameData.GetBiome(state.CurrentBiomeId);
        var rarityRoll = RollDice(state, 1, 100, quality * 8 + state.Player.Level, forShop ? "Shop stock rarity" : "Loot table rarity");
        var rarity = rarityRoll.Total switch
        {
            >= 104 => "Mythic",
            >= 88 => "Rare",
            >= 63 => "Uncommon",
            _ => "Common"
        };

        var rng = new CampaignRng(state.RngState);
        var typeRoll = rng.NextInt(0, 100);
        var theme = biome.LootThemes.Length > 0 ? biome.LootThemes[rng.NextInt(0, biome.LootThemes.Length)] : "vault";
        var prefix = TreasurePrefixes[rng.NextInt(0, TreasurePrefixes.Length)];
        state.RngState = rng.State;

        var rarityPower = rarity switch
        {
            "Mythic" => 5,
            "Rare" => 4,
            "Uncommon" => 3,
            _ => 2
        };
        var power = Math.Max(1, rarityPower + state.Player.Level / 3 + quality);

        if (typeRoll < 33)
        {
            rng = new CampaignRng(state.RngState);
            var noun = WeaponNouns[rng.NextInt(0, WeaponNouns.Length)];
            state.RngState = rng.State;
            var die = power >= 6 ? "d12" : power >= 4 ? "d10" : power >= 3 ? "d8" : "d6";
            return NewItem($"{prefix} {Title(theme)} {noun}", ItemType.Weapon, "Weapon", rarity, power, die, "", $"An original {theme}-touched weapon from {biome.Name}.", 35 + power * 22, BestAttackStat(state.Player.Class), Math.Max(1, power / 3));
        }

        if (typeRoll < 62)
        {
            rng = new CampaignRng(state.RngState);
            var noun = ArmorNouns[rng.NextInt(0, ArmorNouns.Length)];
            state.RngState = rng.State;
            return NewItem($"{prefix} {Title(theme)} {noun}", ItemType.Armor, "Armor", rarity, power, "", "", $"Colorful protection shaped by the dangers of {biome.Name}.", 30 + power * 20, "Vitality", Math.Max(1, power / 3));
        }

        if (typeRoll < 82)
        {
            rng = new CampaignRng(state.RngState);
            var noun = TrinketNouns[rng.NextInt(0, TrinketNouns.Length)];
            var stat = new[] { "Might", "Mind", "Agility", "Spirit", "Vitality" }[rng.NextInt(0, 5)];
            state.RngState = rng.State;
            var item = NewItem($"{prefix} {Title(theme)} {noun}", ItemType.Trinket, "Trinket", rarity, power, "", "", $"A small relic carrying a compact rule exception.", 40 + power * 24, stat, Math.Max(1, power / 3));
            if (rarity is "Rare" or "Mythic") item.Tags.Add("ward");
            return item;
        }

        var effect = typeRoll < 90 ? "Heal" : typeRoll < 97 ? "Mana" : "Bomb";
        var consumableName = effect switch
        {
            "Heal" => $"{Title(theme)} Sunwater",
            "Mana" => $"{Title(theme)} Mana Phial",
            _ => $"{Title(theme)} Fire Flask"
        };
        return NewItem(consumableName, ItemType.Consumable, "", rarity, 12 + power * 4, "", effect, $"A consumable brewed from {biome.Name}'s {theme} lore.", 18 + power * 9);
    }

    private static void ResolveAttack(GameState state, Ability ability, Enemy enemy)
    {
        var stats = GameRules.TotalStats(state.Player);
        var hitMod = stats.Get(ability.Stat) + state.Player.Level + GameRules.WeaponPower(state.Player);
        var hit = RollDice(state, 1, 20, hitMod, $"{ability.Name} to hit {enemy.Name}", state.Player.Name);
        var ac = enemy.ArmorClass;

        if (hit.Critical == "Critical Failure")
        {
            AddNarration(state, $"{ability.Name} goes wrong. The DM slides a complication token forward.");
            if (state.Player.Mana > 0) state.Player.Mana--;
            return;
        }

        if (hit.Total < ac && hit.Critical != "Critical Success")
        {
            AddNarration(state, $"{ability.Name} misses {enemy.Name} (AC {ac}).");
            return;
        }

        var sides = GameRules.DieSides(string.IsNullOrWhiteSpace(ability.DamageDie) ? GameRules.WeaponDie(state.Player) : ability.DamageDie);
        var damageMod = stats.Get(ability.Stat) + GameRules.WeaponPower(state.Player) + state.Player.Level;
        if (ability.Id == "war_saga")
        {
            damageMod += Math.Max(0, GameRules.MaxHp(state.Player) - state.Player.Hp) / 6;
        }

        if (ability.Id == "rog_midnight" && enemy.Hp < enemy.MaxHp / 2)
        {
            damageMod += state.Player.Level * 2;
        }

        var damage = RollDice(state, ability.DamageDice, sides, damageMod, $"{ability.Name} damage", state.Player.Name).Total;
        if (hit.Critical == "Critical Success")
        {
            damage += RollDice(state, ability.DamageDice, sides, 0, "Critical bonus damage", state.Player.Name).Total;
        }

        enemy.Hp = Math.Max(0, enemy.Hp - damage);
        AddNarration(state, $"{ability.Name} hits {enemy.Name} for {damage} damage.");

        if (!string.IsNullOrWhiteSpace(ability.Status) && enemy.Hp > 0)
        {
            var statusRoll = RollDice(state, 1, 100, stats.Get(ability.Stat), $"{ability.Name} status chance", state.Player.Name);
            if (statusRoll.Total <= ability.StatusChance + stats.Get(ability.Stat) * 2)
            {
                enemy.StatusEffects.RemoveAll(s => s.Name == ability.Status);
                enemy.StatusEffects.Add(new StatusEffect { Name = ability.Status, Turns = 2, Power = Math.Max(2, state.Player.Level + stats.Get(ability.Stat) / 2) });
                AddNarration(state, $"{enemy.Name} is {ability.Status.ToLowerInvariant()}.");
            }
        }
    }

    private static void EnemyPhase(GameState state)
    {
        var encounter = state.ActiveEncounter;
        if (encounter is null)
        {
            return;
        }

        encounter.Round++;
        TickPlayerStatuses(state, resting: false);
        foreach (var enemy in encounter.Enemies.Where(e => e.Hp > 0).ToList())
        {
            if (TickEnemyStatuses(state, enemy))
            {
                continue;
            }

            var attackStat = enemy.Stats.Might >= enemy.Stats.Mind ? enemy.Stats.Might : enemy.Stats.Mind;
            if (enemy.StatusEffects.Any(s => s.Name == "Weakened"))
            {
                attackStat = Math.Max(0, attackStat - 2);
            }

            var hit = RollDice(state, 1, 20, attackStat + enemy.Level + GameRules.DifficultyOffset(state.Settings.Difficulty), $"{enemy.Name} attack", enemy.Name);
            if (hit.Critical == "Critical Failure")
            {
                AddNarration(state, $"{enemy.Name} overextends and loses the beat.");
                continue;
            }

            if (hit.Total < GameRules.ArmorClass(state.Player) && hit.Critical != "Critical Success")
            {
                AddNarration(state, $"{enemy.Name} misses your AC {GameRules.ArmorClass(state.Player)}.");
                continue;
            }

            var damage = RollDice(state, 1, GameRules.DieSides(enemy.DamageDie), enemy.Level + attackStat / 2, $"{enemy.Name} damage", enemy.Name).Total;
            if (hit.Critical == "Critical Success")
            {
                damage += RollDice(state, 1, GameRules.DieSides(enemy.DamageDie), 0, "Enemy critical bonus", enemy.Name).Total;
            }

            var guard = state.Player.StatusEffects.FirstOrDefault(s => s.Name == "Guarded");
            if (guard is not null)
            {
                damage = Math.Max(0, damage - 5 - guard.Power);
            }

            state.Player.Hp = Math.Max(0, state.Player.Hp - damage);
            AddNarration(state, $"{enemy.Name} hits for {damage} damage.");

            if (!string.IsNullOrWhiteSpace(enemy.StatusAttack) && damage > 0)
            {
                var status = RollDice(state, 1, 100, enemy.Level, $"{enemy.Name} status effect", enemy.Name);
                if (status.Total <= 26 + GameRules.DifficultyOffset(state.Settings.Difficulty) * 4)
                {
                    state.Player.StatusEffects.RemoveAll(s => s.Name == enemy.StatusAttack);
                    state.Player.StatusEffects.Add(new StatusEffect { Name = enemy.StatusAttack, Turns = 2, Power = Math.Max(2, enemy.Level) });
                    AddNarration(state, $"You are {enemy.StatusAttack.ToLowerInvariant()}.");
                }
            }

            if (state.Player.Hp <= 0)
            {
                ResolveDefeat(state);
                return;
            }
        }

        if (encounter.Enemies.All(e => e.Hp <= 0))
        {
            ResolveVictory(state);
        }
    }

    private static bool TickEnemyStatuses(GameState state, Enemy enemy)
    {
        var skipped = false;
        foreach (var status in enemy.StatusEffects.ToList())
        {
            if (status.Name is "Poisoned" or "Bleeding")
            {
                enemy.Hp = Math.Max(0, enemy.Hp - status.Power);
                AddNarration(state, $"{enemy.Name} suffers {status.Power} {status.Name.ToLowerInvariant()} damage.");
            }
            else if (status.Name == "Stunned")
            {
                skipped = true;
                AddNarration(state, $"{enemy.Name} loses its turn to stun.");
            }

            status.Turns--;
            if (status.Turns <= 0)
            {
                enemy.StatusEffects.Remove(status);
            }
        }

        return skipped || enemy.Hp <= 0;
    }

    private static void TickPlayerStatuses(GameState state, bool resting)
    {
        foreach (var status in state.Player.StatusEffects.ToList())
        {
            if (status.Name is "Poisoned" or "Bleeding")
            {
                var amount = resting ? Math.Max(1, status.Power / 2) : status.Power;
                state.Player.Hp = Math.Max(1, state.Player.Hp - amount);
                AddNarration(state, $"{status.Name} costs you {amount} HP.");
            }

            status.Turns--;
            if (status.Turns <= 0 || resting && status.Name != "Guarded")
            {
                state.Player.StatusEffects.Remove(status);
            }
        }
    }

    private static void ResolveVictory(GameState state)
    {
        var encounter = state.ActiveEncounter;
        if (encounter is null)
        {
            return;
        }

        var boss = encounter.IsBoss;
        var xp = encounter.Enemies.Sum(e => e.Level * (boss ? 34 : 18) + e.MaxHp / 4);
        var gold = RollDice(state, boss ? 4 : 2, 12, state.Player.Level * (boss ? 3 : 1), "Victory gold").Total;
        state.Player.Experience += xp;
        state.Player.Gold += gold;
        AddNarration(state, $"Victory: gain {xp} XP and {gold} gold.");

        var loot = GenerateLoot(state, boss ? 3 : 1);
        state.Player.Inventory.Add(loot);
        AddNarration(state, $"Loot drop: {loot.Name} ({loot.Rarity}).");

        if (boss)
        {
            state.DungeonDepth = 0;
            AdvanceStoryAfterBoss(state);
        }

        state.ActiveEncounter = null;
        LevelUpIfNeeded(state);
        CompleteEligibleSideQuests(state);
        ClampPlayer(state);
    }

    private static void ResolveDefeat(GameState state)
    {
        var lostGold = Math.Min(state.Player.Gold, Math.Max(10, state.Player.Gold / 5));
        state.Player.Gold -= lostGold;
        state.Player.Hp = Math.Max(1, GameRules.MaxHp(state.Player) / 2);
        state.Player.Mana = Math.Max(0, GameRules.MaxMana(state.Player) / 3);
        state.Player.StatusEffects.Clear();
        state.ActiveEncounter = null;
        state.CurrentBiomeId = "city";
        state.CampaignDay++;
        AddNarration(state, $"Defeat is not the end. Healer Oryn drags you back to Glimmerdeep. Lose {lostGold} gold and one day.");
    }

    private static void AdvanceStoryAfterBoss(GameState state)
    {
        var biome = GameData.GetBiome(state.CurrentBiomeId);
        var main = state.Quests.FirstOrDefault(q => q.Id == "main_prism_vault");
        if (main is not null && main.Status == QuestStatus.Active)
        {
            main.Progress = Math.Min(main.Target, Math.Max(main.Progress, biome.MinLevel));
        }

        if (state.CurrentBiomeId == "final")
        {
            if (main is not null)
            {
                main.Progress = main.Target;
                main.Status = QuestStatus.Completed;
                main.Goal = "Completed: Veyrath is defeated, and the colors return to the realm.";
            }

            AddNarration(state, "Finale: Veyrath breaks into ten colors, and each one chooses to stay in the world. The campaign can continue in free play.");
            return;
        }

        state.StoryAct = Math.Max(state.StoryAct + 1, biome.MinLevel + 1);
        var next = GameData.NextBiome(state.CurrentBiomeId);
        if (next is not null)
        {
            state.UnlockedBiomeIds.Add(next.Id);
            AddNarration(state, $"Story progress: {next.Name} is now unlocked.");
        }
    }

    private static void LevelUpIfNeeded(GameState state)
    {
        while (state.Player.Experience >= GameRules.XpForNextLevel(state.Player))
        {
            state.Player.Experience -= GameRules.XpForNextLevel(state.Player);
            state.Player.Level++;
            state.Player.SkillPoints++;
            state.Player.Hp = GameRules.MaxHp(state.Player);
            state.Player.Mana = GameRules.MaxMana(state.Player);
            AddNarration(state, $"Level up: level {state.Player.Level}. Gain 1 skill point, full HP, and full mana.");

            foreach (var biome in GameData.Biomes.Where(b => b.MinLevel <= state.Player.Level + 1))
            {
                state.UnlockedBiomeIds.Add(biome.Id);
            }
        }
    }

    private static void CompleteEligibleSideQuests(GameState state)
    {
        foreach (var quest in state.Quests.Where(q => !q.IsMainQuest && q.Status == QuestStatus.Active).ToList())
        {
            quest.Progress++;
            if (quest.Progress >= quest.Target)
            {
                quest.Status = QuestStatus.Completed;
                var reward = RollDice(state, 2, 20, state.Player.Level * 2, $"Quest reward: {quest.Name}").Total;
                state.Player.Gold += reward;
                state.Player.Experience += reward * 2;
                AddNarration(state, $"Quest completed: {quest.Name}. Reward: {reward} gold and {reward * 2} XP.");
            }
        }
    }

    private static void DiscoverClue(GameState state)
    {
        var biome = GameData.GetBiome(state.CurrentBiomeId);
        var next = GameData.NextBiome(state.CurrentBiomeId);
        if (next is not null && (state.Player.Level >= next.MinLevel - 1 || state.StoryAct >= next.MinLevel - 1))
        {
            state.UnlockedBiomeIds.Add(next.Id);
            AddNarration(state, $"Discovery: a color-shard clue reveals a route to {next.Name}.");
        }
        else
        {
            var xp = RollDice(state, 1, 12, biome.MinLevel, "Lore discovery XP").Total;
            state.Player.Experience += xp;
            AddNarration(state, $"Discovery: a piece of lore about {biome.Name} grants {xp} XP.");
            LevelUpIfNeeded(state);
        }
    }

    private static void TriggerTrap(GameState state, Biome biome, bool light = false)
    {
        var stat = state.Player.Class == CharacterClass.Rogue ? "Agility" : state.Player.Class == CharacterClass.Mage ? "Mind" : "Vitality";
        var dc = light ? 9 + biome.MinLevel : 11 + biome.MinLevel;
        if (SkillCheck(state, stat, dc, $"Trap in {biome.Name}"))
        {
            var gold = RollDice(state, 1, 8, biome.MinLevel, "Trap salvage").Total;
            state.Player.Gold += gold;
            AddNarration(state, $"Trap disarmed. You salvage {gold} gold worth of parts.");
        }
        else
        {
            var damage = RollDice(state, light ? 1 : 2, 6, biome.MinLevel + GameRules.DifficultyOffset(state.Settings.Difficulty), "Trap damage").Total;
            state.Player.Hp = Math.Max(1, state.Player.Hp - damage);
            AddNarration(state, $"Trap sprung: take {damage} damage.");
        }
    }

    private static void MaybeAddSideQuest(GameState state, string npc)
    {
        if (state.Quests.Count(q => !q.IsMainQuest && q.Status == QuestStatus.Active) >= 3)
        {
            return;
        }

        var rng = new CampaignRng(state.RngState);
        if (rng.NextInt(0, 100) > 55)
        {
            state.RngState = rng.State;
            return;
        }

        var name = GameData.SideQuestNames[rng.NextInt(0, GameData.SideQuestNames.Count)];
        state.RngState = rng.State;
        if (state.Quests.Any(q => q.Name == name))
        {
            return;
        }

        state.Quests.Add(new Quest
        {
            Id = "side_" + Guid.NewGuid().ToString("N")[..8],
            Name = name,
            Description = $"{npc} asks you to solve a strange local problem before the Prism Vault worsens.",
            Goal = "Win encounters or discoveries anywhere in the campaign.",
            Progress = 0,
            Target = 2 + state.Player.Level / 3
        });
        AddNarration(state, $"Side quest accepted: {name}.");
    }

    private static void AdvanceQuest(GameState state, string questId, int amount)
    {
        var quest = state.Quests.FirstOrDefault(q => q.Id == questId && q.Status == QuestStatus.Active);
        if (quest is null)
        {
            return;
        }

        quest.Progress = Math.Min(quest.Target, quest.Progress + amount);
        if (quest.Progress >= quest.Target)
        {
            quest.Status = QuestStatus.Completed;
        }
    }

    private static Enemy CreateEnemy(GameState state, EnemyTemplate template, bool boss)
    {
        var biome = GameData.GetBiome(state.CurrentBiomeId);
        var level = Math.Max(1, Math.Max(state.Player.Level, biome.MinLevel) + (boss ? 1 : 0));
        var hp = (int)Math.Round((template.BaseHp + level * (boss ? 12 : 7)) * GameRules.EnemyHealthMultiplier(state.Settings.Difficulty));
        return new Enemy
        {
            Name = template.Name,
            Description = template.Description,
            Stats = template.Stats.Clone(),
            Level = level,
            MaxHp = hp,
            Hp = hp,
            ArmorClass = template.ArmorClass + level / 3 + GameRules.DifficultyOffset(state.Settings.Difficulty),
            DamageDie = template.DamageDie,
            StatusAttack = template.Status,
            IsBoss = boss
        };
    }

    private static Item NewItem(string name, ItemType type, string slot, string rarity, int power, string die, string effect, string description, int value, string stat = "", int statBonus = 0)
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
            Description = description,
            Value = value
        };

        if (!string.IsNullOrWhiteSpace(stat) && statBonus > 0)
        {
            item.StatBonuses[stat] = statBonus;
        }

        return item;
    }

    private static string BestAttackStat(CharacterClass cls) => cls switch
    {
        CharacterClass.Mage => "Mind",
        CharacterClass.Rogue => "Agility",
        CharacterClass.Cleric => "Spirit",
        _ => "Might"
    };

    private static string Pick(GameState state, IReadOnlyList<string> values)
    {
        var rng = new CampaignRng(state.RngState);
        var value = values[rng.NextInt(0, values.Count)];
        state.RngState = rng.State;
        return value;
    }

    private static string Title(string value) => string.IsNullOrWhiteSpace(value) ? value : char.ToUpperInvariant(value[0]) + value[1..];

    private static void ClampPlayer(GameState state)
    {
        state.Player.Hp = Math.Clamp(state.Player.Hp, 0, GameRules.MaxHp(state.Player));
        state.Player.Mana = Math.Clamp(state.Player.Mana, 0, GameRules.MaxMana(state.Player));
    }

    private static void Trim<T>(List<T> list, int max)
    {
        if (list.Count > max)
        {
            list.RemoveRange(0, list.Count - max);
        }
    }
}

public static class SaveManager
{
    public static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        IncludeFields = false,
        Converters = { new JsonStringEnumConverter() }
    };

    public static string SaveDirectory
    {
        get
        {
            var local = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PrismaticVault", "Saves");
            var nearExe = Path.Combine(AppContext.BaseDirectory, "Saves");
            try
            {
                Directory.CreateDirectory(nearExe);
                return nearExe;
            }
            catch
            {
                Directory.CreateDirectory(local);
                return local;
            }
        }
    }

    public static string SlotPath(int slot) => Path.Combine(SaveDirectory, $"slot{slot}.json");

    public static void Save(GameState state, int slot)
    {
        state.SavedAt = DateTime.Now;
        Directory.CreateDirectory(SaveDirectory);
        File.WriteAllText(SlotPath(slot), JsonSerializer.Serialize(state, JsonOptions));
    }

    public static GameState? Load(int slot)
    {
        var path = SlotPath(slot);
        if (!File.Exists(path))
        {
            return null;
        }

        var state = JsonSerializer.Deserialize<GameState>(File.ReadAllText(path), JsonOptions);
        if (state is not null)
        {
            state.UnlockedBiomeIds ??= new HashSet<string> { "city" };
            state.Quests ??= new List<Quest>();
            state.NarrationLog ??= new List<string>();
            state.DiceLog ??= new List<DiceRoll>();
            state.Player.Inventory ??= new List<Item>();
            GameEngine.AddNarration(state, $"Loaded slot {slot} from {path}.");
        }

        return state;
    }

    public static bool Exists(int slot) => File.Exists(SlotPath(slot));
}

public static class AiDungeonMaster
{
    public static bool IsConfigured => !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("PRISMATIC_VAULT_AI_ENDPOINT"));

    public static async Task<string?> RequestFlavorAsync(GameState state, CancellationToken cancellationToken = default)
    {
        var endpoint = Environment.GetEnvironmentVariable("PRISMATIC_VAULT_AI_ENDPOINT");
        if (string.IsNullOrWhiteSpace(endpoint))
        {
            return null;
        }

        var key = Environment.GetEnvironmentVariable("PRISMATIC_VAULT_AI_KEY");
        var model = Environment.GetEnvironmentVariable("PRISMATIC_VAULT_AI_MODEL") ?? "gpt-4.1-mini";
        var biome = GameData.GetBiome(state.CurrentBiomeId);
        var prompt = $"Write one vivid, original fantasy Dungeon Master sentence for a tabletop RPG. Location: {biome.Name}. Hero: level {state.Player.Level} {state.Player.Class}. Current quest act: {state.StoryAct}. Keep it under 32 words.";

        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(8) };
        if (!string.IsNullOrWhiteSpace(key))
        {
            http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", key);
        }

        var payload = JsonSerializer.Serialize(new
        {
            model,
            messages = new[]
            {
                new { role = "system", content = "You are an optional flavor narrator. Do not introduce copyrighted lore." },
                new { role = "user", content = prompt }
            },
            max_tokens = 80,
            temperature = 0.85
        });

        try
        {
            using var response = await http.PostAsync(endpoint, new StringContent(payload, Encoding.UTF8, "application/json"), cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return null;
            }

            using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
            var root = doc.RootElement;
            if (root.TryGetProperty("choices", out var choices) && choices.GetArrayLength() > 0)
            {
                var choice = choices[0];
                if (choice.TryGetProperty("message", out var message) && message.TryGetProperty("content", out var content))
                {
                    return content.GetString()?.Trim();
                }
            }
        }
        catch
        {
            return null;
        }

        return null;
    }
}
