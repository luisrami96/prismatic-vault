namespace PrismaticVault;

public static class SmokeTests
{
    public static string LastReportPath => Path.Combine(AppContext.BaseDirectory, "smoke-test-report.txt");

    public static int Run()
    {
        var report = new List<string>
        {
            "Prismatic Vault smoke test",
            DateTime.Now.ToString("u")
        };

        try
        {
            var state = GameEngine.NewGame(CharacterClass.Warrior);
            Assert(state.Player.Hp > 0, "new game gives the player HP");
            Assert(state.Player.KnownAbilityIds.Count >= 2, "class starts with abilities");
            report.Add("New game: ok");

            foreach (var sides in new[] { 4, 6, 8, 10, 12, 20, 100 })
            {
                var roll = GameEngine.RollDice(state, 1, sides, 0, $"Smoke d{sides}");
                Assert(roll.Total >= 1 && roll.Total <= sides, $"d{sides} in range");
            }
            report.Add("Dice set: ok");

            GameEngine.SearchForLoot(state, quality: 3);
            Assert(state.DiceLog.Count >= 8, "actions write dice log");
            report.Add("Search/loot/trap path: ok");

            var generated = GameEngine.GenerateLoot(state, quality: 4);
            state.Player.Inventory.Add(generated);
            if (generated.Type is ItemType.Weapon or ItemType.Armor or ItemType.Trinket)
            {
                GameEngine.EquipItem(state, generated.Id);
            }

            var consumable = state.Player.Inventory.FirstOrDefault(i => i.Type == ItemType.Consumable);
            if (consumable is not null)
            {
                GameEngine.UseItem(state, consumable.Id);
            }
            report.Add("Inventory actions: ok");

            state.Player.Level = 3;
            state.Player.SkillPoints = 2;
            var trainable = GameData.GetClass(state.Player.Class).Abilities.FirstOrDefault(a => !state.Player.KnownAbilityIds.Contains(a.Id) && a.LevelRequired <= state.Player.Level);
            if (trainable is not null)
            {
                GameEngine.TrainAbility(state, trainable.Id);
                Assert(state.Player.KnownAbilityIds.Contains(trainable.Id), "trained ability learned");
            }
            report.Add("Skill progression: ok");

            GameEngine.TravelTo(state, "dungeon");
            Assert(state.CurrentBiomeId == "dungeon", "travel to unlocked dungeon");
            report.Add("Travel: ok");

            GameEngine.StartEncounter(state);
            var guard = 0;
            while (state.ActiveEncounter is not null && state.Player.Hp > 0 && guard++ < 30)
            {
                var ability = GameData.GetClass(state.Player.Class).Abilities.First(a => state.Player.KnownAbilityIds.Contains(a.Id));
                GameEngine.PlayerUseAbility(state, ability.Id, 0);
            }
            Assert(state.ActiveEncounter is null, "combat resolves by victory or defeat");
            report.Add("Combat loop: ok");

            GameEngine.OpenShop(state);
            Assert(state.ShopStock.Count > 0, "shop generates stock");
            report.Add("Shop: ok");

            SaveManager.Save(state, 98);
            var loaded = SaveManager.Load(98);
            Assert(loaded is not null, "save loads");
            Assert(loaded!.Player.Class == state.Player.Class, "class persisted");
            Assert(loaded.CurrentBiomeId == state.CurrentBiomeId, "location persisted");
            Assert(loaded.RngState == state.RngState, "rng state persisted");
            report.Add("Save/load: ok");

            var badSavePath = SaveManager.SlotPath(97);
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(badSavePath)!);
                File.WriteAllText(badSavePath, "{ this is not a campaign");
                Assert(!SaveManager.TryLoad(97, out _, out var badSaveMessage), "malformed save is rejected");
                Assert(badSaveMessage.Contains("could not be loaded", StringComparison.OrdinalIgnoreCase), "malformed save has friendly status");
                report.Add("Save defense: ok");
            }
            finally
            {
                TryDelete(badSavePath);
            }

            var originalEndpoint = Environment.GetEnvironmentVariable("PRISMATIC_VAULT_AI_ENDPOINT");
            try
            {
                Environment.SetEnvironmentVariable("PRISMATIC_VAULT_AI_ENDPOINT", "file:///tmp/nope");
                Assert(!AiDungeonMaster.IsConfigured, "file endpoint is rejected");
                Assert(AiDungeonMaster.ConfigurationNotice.Contains("refused", StringComparison.OrdinalIgnoreCase), "unsafe endpoint has friendly status");

                Environment.SetEnvironmentVariable("PRISMATIC_VAULT_AI_ENDPOINT", "http://example.com/v1/chat/completions");
                Assert(!AiDungeonMaster.IsConfigured, "non-local HTTP endpoint is rejected");

                Environment.SetEnvironmentVariable("PRISMATIC_VAULT_AI_ENDPOINT", "http://localhost:11434/v1/chat/completions");
                Assert(AiDungeonMaster.IsConfigured, "localhost HTTP endpoint is allowed for testing");
                report.Add("AI endpoint guard: ok");
            }
            finally
            {
                Environment.SetEnvironmentVariable("PRISMATIC_VAULT_AI_ENDPOINT", originalEndpoint);
            }

            TryDelete(SaveManager.SlotPath(98));
            report.Add("Smoke test passed.");
            File.WriteAllLines(LastReportPath, report);
            return 0;
        }
        catch (Exception ex)
        {
            report.Add("Smoke test failed:");
            report.Add(ex.ToString());
            File.WriteAllLines(LastReportPath, report);
            return 1;
        }
    }

    private static void Assert(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException("Assertion failed: " + message);
        }
    }

    private static void TryDelete(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch
        {
            // A leftover test save is harmless and easier to inspect than a failed smoke test.
        }
    }
}
