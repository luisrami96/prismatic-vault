using System.Drawing;
using System.Text.Json.Serialization;

namespace PrismaticVault;

public enum CharacterClass
{
    Warrior,
    Mage,
    Rogue,
    Cleric
}

public enum TabKind
{
    Character,
    Inventory,
    Skills,
    Quests,
    MapTravel,
    DiceLog,
    Settings,
    SaveLoad
}

public enum ItemType
{
    Weapon,
    Armor,
    Trinket,
    Consumable,
    Quest
}

public enum QuestStatus
{
    Active,
    Completed,
    Failed
}

public enum Difficulty
{
    Story,
    Standard,
    Iron,
    Mythic
}

public enum ScreenMode
{
    ClassSelect,
    Campaign
}

public sealed class Stats
{
    public int Might { get; set; }
    public int Mind { get; set; }
    public int Agility { get; set; }
    public int Spirit { get; set; }
    public int Vitality { get; set; }

    public Stats Clone() => new()
    {
        Might = Might,
        Mind = Mind,
        Agility = Agility,
        Spirit = Spirit,
        Vitality = Vitality
    };

    public int Get(string stat) => stat switch
    {
        "Might" => Might,
        "Mind" => Mind,
        "Agility" => Agility,
        "Spirit" => Spirit,
        "Vitality" => Vitality,
        _ => 0
    };

    public void Add(Stats other)
    {
        Might += other.Might;
        Mind += other.Mind;
        Agility += other.Agility;
        Spirit += other.Spirit;
        Vitality += other.Vitality;
    }
}

public sealed class Item
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = "";
    public ItemType Type { get; set; }
    public string Slot { get; set; } = "";
    public string Rarity { get; set; } = "Common";
    public int Power { get; set; }
    public int Value { get; set; }
    public string Dice { get; set; } = "";
    public string Effect { get; set; } = "";
    public string Description { get; set; } = "";
    public Dictionary<string, int> StatBonuses { get; set; } = new();
    public List<string> Tags { get; set; } = new();

    public Item CloneFresh()
    {
        return new Item
        {
            Id = Guid.NewGuid().ToString("N"),
            Name = Name,
            Type = Type,
            Slot = Slot,
            Rarity = Rarity,
            Power = Power,
            Value = Value,
            Dice = Dice,
            Effect = Effect,
            Description = Description,
            StatBonuses = new Dictionary<string, int>(StatBonuses),
            Tags = Tags.ToList()
        };
    }
}

public sealed class EquipmentSet
{
    public Item? Weapon { get; set; }
    public Item? Armor { get; set; }
    public Item? Trinket { get; set; }

    [JsonIgnore]
    public IEnumerable<Item> All
    {
        get
        {
            if (Weapon is not null) yield return Weapon;
            if (Armor is not null) yield return Armor;
            if (Trinket is not null) yield return Trinket;
        }
    }

    public Item? GetSlot(string slot) => slot switch
    {
        "Weapon" => Weapon,
        "Armor" => Armor,
        "Trinket" => Trinket,
        _ => null
    };

    public void SetSlot(string slot, Item? item)
    {
        switch (slot)
        {
            case "Weapon": Weapon = item; break;
            case "Armor": Armor = item; break;
            case "Trinket": Trinket = item; break;
        }
    }
}

public sealed class Ability
{
    public string Id { get; init; } = "";
    public string Name { get; init; } = "";
    public string Description { get; init; } = "";
    public int LevelRequired { get; init; } = 1;
    public int ManaCost { get; init; }
    public string Stat { get; init; } = "Might";
    public string DamageDie { get; init; } = "d6";
    public int DamageDice { get; init; } = 1;
    public string HealDie { get; init; } = "";
    public bool TargetsAll { get; init; }
    public bool IsHeal { get; init; }
    public bool IsGuard { get; init; }
    public string Status { get; init; } = "";
    public int StatusChance { get; init; }
    public string Flavor { get; init; } = "";
}

public sealed class PassiveSkill
{
    public string Id { get; init; } = "";
    public string Name { get; init; } = "";
    public string Description { get; init; } = "";
    public int LevelRequired { get; init; } = 1;
    public Stats StatBonus { get; init; } = new();
    public int HpBonus { get; init; }
    public int ManaBonus { get; init; }
}

public sealed class ClassProfile
{
    public CharacterClass Class { get; init; }
    public string Title { get; init; } = "";
    public string Lore { get; init; } = "";
    public string Strengths { get; init; } = "";
    public string Weaknesses { get; init; } = "";
    public Stats StartingStats { get; init; } = new();
    public int HpBase { get; init; }
    public int ManaBase { get; init; }
    public List<Ability> Abilities { get; init; } = new();
    public List<PassiveSkill> Passives { get; init; } = new();
    public List<Item> StartingItems { get; init; } = new();
}

public sealed class Player
{
    public string Name { get; set; } = "Wayfarer";
    public CharacterClass Class { get; set; }
    public int Level { get; set; } = 1;
    public int Experience { get; set; }
    public int Gold { get; set; }
    public int Hp { get; set; }
    public int Mana { get; set; }
    public int SkillPoints { get; set; }
    public Stats BaseStats { get; set; } = new();
    public EquipmentSet Equipment { get; set; } = new();
    public List<Item> Inventory { get; set; } = new();
    public List<string> KnownAbilityIds { get; set; } = new();
    public List<string> LearnedPassiveIds { get; set; } = new();
    public List<StatusEffect> StatusEffects { get; set; } = new();
}

public sealed class StatusEffect
{
    public string Name { get; set; } = "";
    public int Turns { get; set; }
    public int Power { get; set; }
}

public sealed class Quest
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public string Goal { get; set; } = "";
    public int Progress { get; set; }
    public int Target { get; set; } = 1;
    public QuestStatus Status { get; set; } = QuestStatus.Active;
    public bool IsMainQuest { get; set; }
}

public sealed class DiceRoll
{
    public DateTime Time { get; set; } = DateTime.Now;
    public string Actor { get; set; } = "";
    public string Reason { get; set; } = "";
    public int Count { get; set; }
    public int Sides { get; set; }
    public int Modifier { get; set; }
    public List<int> Rolls { get; set; } = new();
    public int Total { get; set; }
    public string Critical { get; set; } = "";

    [JsonIgnore]
    public string Notation => $"{Count}d{Sides}{(Modifier == 0 ? "" : Modifier > 0 ? $"+{Modifier}" : Modifier.ToString())}";
}

public sealed class EnemyTemplate
{
    public string Name { get; init; } = "";
    public string Description { get; init; } = "";
    public Stats Stats { get; init; } = new();
    public int BaseHp { get; init; }
    public int ArmorClass { get; init; }
    public string DamageDie { get; init; } = "d6";
    public string Status { get; init; } = "";
    public Color Accent { get; init; } = Color.White;
}

public sealed class Enemy
{
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public Stats Stats { get; set; } = new();
    public int Level { get; set; }
    public int Hp { get; set; }
    public int MaxHp { get; set; }
    public int ArmorClass { get; set; }
    public string DamageDie { get; set; } = "d6";
    public string StatusAttack { get; set; } = "";
    public bool IsBoss { get; set; }
    public List<StatusEffect> StatusEffects { get; set; } = new();
}

public sealed class Encounter
{
    public List<Enemy> Enemies { get; set; } = new();
    public int Round { get; set; } = 1;
    public bool IsBoss { get; set; }
    public string Description { get; set; } = "";
}

public sealed class Biome
{
    public string Id { get; init; } = "";
    public string Name { get; init; } = "";
    public string Kind { get; init; } = "";
    public string Description { get; init; } = "";
    public string VisualStyle { get; init; } = "";
    public string MusicMood { get; init; } = "";
    public int MinLevel { get; init; } = 1;
    public Color Primary { get; init; }
    public Color Secondary { get; init; }
    public Color Accent { get; init; }
    public string[] Events { get; init; } = Array.Empty<string>();
    public string[] LootThemes { get; init; } = Array.Empty<string>();
    public List<EnemyTemplate> Enemies { get; init; } = new();
    public EnemyTemplate MiniBoss { get; init; } = new();
}

public sealed class GameSettings
{
    public bool Fullscreen { get; set; }
    public int ResolutionIndex { get; set; }
    public int Volume { get; set; } = 25;
    public int TextSpeed { get; set; } = 2;
    public Difficulty Difficulty { get; set; } = Difficulty.Standard;
    public bool OptionalAiFlavor { get; set; }
}

public sealed class GameState
{
    public int SaveVersion { get; set; } = 1;
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public DateTime SavedAt { get; set; } = DateTime.Now;
    public ulong RandomSeed { get; set; }
    public ulong RngState { get; set; }
    public Player Player { get; set; } = new();
    public string CurrentBiomeId { get; set; } = "city";
    public int StoryAct { get; set; } = 1;
    public int CampaignDay { get; set; } = 1;
    public int DungeonDepth { get; set; }
    public HashSet<string> UnlockedBiomeIds { get; set; } = new();
    public List<Quest> Quests { get; set; } = new();
    public List<string> NarrationLog { get; set; } = new();
    public List<DiceRoll> DiceLog { get; set; } = new();
    public Encounter? ActiveEncounter { get; set; }
    public List<Item> ShopStock { get; set; } = new();
    public bool ShopOpen { get; set; }
    public GameSettings Settings { get; set; } = new();
}

public sealed class CampaignRng
{
    public ulong State { get; set; }

    public CampaignRng(ulong seed)
    {
        State = seed == 0 ? 0x9E3779B97F4A7C15UL : seed;
    }

    public int NextInt(int minInclusive, int maxExclusive)
    {
        if (maxExclusive <= minInclusive)
        {
            return minInclusive;
        }

        var range = (uint)(maxExclusive - minInclusive);
        return minInclusive + (int)(NextUInt() % range);
    }

    public int NextIntInclusive(int minInclusive, int maxInclusive) => NextInt(minInclusive, maxInclusive + 1);

    public double NextDouble() => NextUInt() / (double)uint.MaxValue;

    public T Pick<T>(IReadOnlyList<T> values) => values[NextInt(0, values.Count)];

    private uint NextUInt()
    {
        State = unchecked(State * 6364136223846793005UL + 1442695040888963407UL);
        return (uint)(State >> 32);
    }
}
