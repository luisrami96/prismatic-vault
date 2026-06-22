using System.Drawing.Drawing2D;

namespace PrismaticVault;

public sealed class GameForm : Form
{
    private readonly System.Windows.Forms.Timer _timer = new();
    private readonly AudioEngine _audio = new();
    private readonly List<UiButton> _buttons = new();
    private readonly Size[] _resolutions =
    {
        new(1280, 720),
        new(1366, 768),
        new(1600, 900),
        new(1920, 1080)
    };

    private readonly Font _titleFont = new("Segoe UI Semibold", 24f);
    private readonly Font _largeFont = new("Segoe UI Semibold", 15f);
    private readonly Font _bodyFont = new("Segoe UI", 10f);
    private readonly Font _smallFont = new("Segoe UI", 8.6f);
    private readonly Font _monoFont = new("Consolas", 9f);

    private GameState? _state;
    private ScreenMode _screen = ScreenMode.ClassSelect;
    private TabKind _activeTab = TabKind.Character;
    private int _selectedInventoryIndex;
    private int _selectedShopIndex;
    private int _inventoryOffset;
    private int _shopOffset;
    private int _targetIndex;
    private float _time;
    private string _tooltip = "";
    private string _statusMessage = "";
    private Graphics? _currentGraphics;
    private Rectangle _windowedBounds;
    private FormBorderStyle _windowedBorder;
    private CancellationTokenSource? _aiCts;

    public GameForm()
    {
        Text = "Prismatic Vault - Tabletop Fantasy RPG";
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(1100, 650);
        ClientSize = new Size(1366, 768);
        DoubleBuffered = true;
        KeyPreview = true;
        BackColor = Color.FromArgb(14, 17, 24);
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);

        _windowedBorder = FormBorderStyle;
        _windowedBounds = Bounds;
        _timer.Interval = 33;
        _timer.Tick += (_, _) =>
        {
            _time += 0.033f;
            _audio.Apply(_state);
            Invalidate();
        };
        _timer.Start();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _timer.Dispose();
            _audio.Dispose();
            _aiCts?.Cancel();
            _aiCts?.Dispose();
            _titleFont.Dispose();
            _largeFont.Dispose();
            _bodyFont.Dispose();
            _smallFont.Dispose();
            _monoFont.Dispose();
        }

        base.Dispose(disposing);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
        _buttons.Clear();
        _currentGraphics = g;

        if (_screen == ScreenMode.ClassSelect || _state is null)
        {
            DrawTitleScene(g, ClientRectangle);
            DrawClassSelect(g, ClientRectangle);
        }
        else
        {
            var biome = GameData.GetBiome(_state.CurrentBiomeId);
            DrawBiomeScene(g, ClientRectangle, biome);
            DrawCampaign(g, ClientRectangle, biome);
        }

        DrawDiceBurst(g);
        DrawTooltip(g);
        _currentGraphics = null;
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        foreach (var button in _buttons.AsEnumerable().Reverse())
        {
            if (button.Enabled && button.Bounds.Contains(e.Location))
            {
                button.Click();
                Invalidate();
                return;
            }
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var tip = "";
        foreach (var button in _buttons.AsEnumerable().Reverse())
        {
            if (button.Enabled && button.Bounds.Contains(e.Location))
            {
                tip = button.Tooltip;
                break;
            }
        }

        if (tip != _tooltip)
        {
            _tooltip = tip;
            Invalidate();
        }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode == Keys.F11)
        {
            ToggleFullscreen();
        }
        else if (e.Control && e.KeyCode == Keys.S && _state is not null)
        {
            SaveSlot(1);
        }
        else if (e.Control && e.KeyCode == Keys.L)
        {
            LoadSlot(1);
        }
        else if (e.KeyCode == Keys.Escape && _state?.Settings.Fullscreen == true)
        {
            ToggleFullscreen();
        }
        else if (_state?.ActiveEncounter is not null && e.KeyCode >= Keys.D1 && e.KeyCode <= Keys.D9)
        {
            var index = e.KeyCode - Keys.D1;
            var abilities = CurrentAbilities().ToList();
            if (index >= 0 && index < abilities.Count)
            {
                GameEngine.PlayerUseAbility(_state, abilities[index].Id, _targetIndex);
            }
        }
    }

    private void DrawClassSelect(Graphics g, Rectangle bounds)
    {
        using var veil = new SolidBrush(Color.FromArgb(178, 12, 14, 24));
        g.FillRectangle(veil, bounds);

        var header = new Rectangle(bounds.X + 52, bounds.Y + 28, bounds.Width - 104, 100);
        DrawString(g, "PRISMATIC VAULT", _titleFont, Color.White, header, ContentAlignment.MiddleLeft);
        DrawString(g, "A long tabletop-inspired dungeon campaign where the computer is your Dungeon Master.", _bodyFont, Color.FromArgb(223, 231, 240), new Rectangle(header.X + 4, header.Bottom - 24, header.Width, 24), ContentAlignment.MiddleLeft);

        var cardW = Math.Max(240, (bounds.Width - 150) / 4);
        var cardH = Math.Min(430, bounds.Height - 210);
        var y = 150;
        var x = 48;
        foreach (var profile in GameData.Classes)
        {
            var rect = new Rectangle(x, y, cardW, cardH);
            DrawPanel(g, rect, Color.FromArgb(218, 25, 30, 43), ClassColor(profile.Class), 2);
            DrawClassArt(g, new Rectangle(rect.X + 18, rect.Y + 18, rect.Width - 36, 112), profile.Class);
            DrawString(g, profile.Class.ToString(), _largeFont, Color.White, new Rectangle(rect.X + 18, rect.Y + 134, rect.Width - 36, 28), ContentAlignment.MiddleLeft);
            DrawWrapped(g, profile.Lore, _smallFont, Color.FromArgb(226, 233, 242), new Rectangle(rect.X + 18, rect.Y + 166, rect.Width - 36, 54), 3);
            DrawWrapped(g, "Strengths: " + profile.Strengths, _smallFont, Color.FromArgb(185, 237, 196), new Rectangle(rect.X + 18, rect.Y + 226, rect.Width - 36, 54), 3);
            DrawWrapped(g, "Weaknesses: " + profile.Weaknesses, _smallFont, Color.FromArgb(248, 195, 179), new Rectangle(rect.X + 18, rect.Y + 284, rect.Width - 36, 52), 3);
            DrawStatsPips(g, profile.StartingStats, new Rectangle(rect.X + 18, rect.Y + 342, rect.Width - 36, 48));

            var buttonRect = new Rectangle(rect.X + 18, rect.Bottom - 54, rect.Width - 36, 36);
            AddButton(buttonRect, $"Start {profile.Class}", () => StartNewGame(profile.Class), true, "Begin a new campaign with this class.", ClassColor(profile.Class));
            x += cardW + 18;
        }

        var loadY = bounds.Bottom - 48;
        for (var slot = 1; slot <= 3; slot++)
        {
            var exists = SaveManager.Exists(slot);
            AddButton(new Rectangle(52 + (slot - 1) * 170, loadY, 150, 32), exists ? $"Load Slot {slot}" : $"Slot {slot} Empty", () => LoadSlot(slot), exists, $"Load save slot {slot}.", Color.FromArgb(78, 183, 255));
        }

        if (!string.IsNullOrWhiteSpace(_statusMessage))
        {
            DrawWrapped(g, _statusMessage, _smallFont, Color.FromArgb(224, 232, 242), new Rectangle(52, loadY - 42, bounds.Width - 104, 34), 2);
        }
    }

    private void DrawCampaign(Graphics g, Rectangle bounds, Biome biome)
    {
        if (_state is null)
        {
            return;
        }

        using var veil = new SolidBrush(Color.FromArgb(142, 8, 10, 18));
        g.FillRectangle(veil, bounds);

        var top = new Rectangle(18, 14, bounds.Width - 36, 76);
        DrawPanel(g, top, Color.FromArgb(220, 17, 22, 33), biome.Accent, 1);
        DrawString(g, "Prismatic Vault", _largeFont, Color.White, new Rectangle(top.X + 18, top.Y + 8, 230, 30), ContentAlignment.MiddleLeft);
        DrawString(g, $"{biome.Name} - {biome.Kind} - Mood: {biome.MusicMood}", _smallFont, Color.FromArgb(220, 230, 240), new Rectangle(top.X + 20, top.Y + 42, top.Width - 420, 22), ContentAlignment.MiddleLeft);
        DrawVitals(g, new Rectangle(top.Right - 395, top.Y + 10, 370, 55));

        DrawTabs(g, new Rectangle(18, 98, bounds.Width - 36, 44), biome);

        var left = new Rectangle(18, 152, (int)(bounds.Width * 0.59), bounds.Height - 170);
        var right = new Rectangle(left.Right + 14, 152, bounds.Right - left.Right - 32, bounds.Height - 170);
        DrawPanel(g, left, Color.FromArgb(224, 17, 20, 29), biome.Secondary, 1);
        DrawPanel(g, right, Color.FromArgb(224, 17, 20, 29), biome.Accent, 1);

        DrawMainBoard(g, left, biome);
        DrawTabContent(g, right, biome);
    }

    private void DrawMainBoard(Graphics g, Rectangle rect, Biome biome)
    {
        if (_state is null)
        {
            return;
        }

        var title = new Rectangle(rect.X + 18, rect.Y + 14, rect.Width - 36, 28);
        DrawString(g, "Dungeon Master", _largeFont, Color.White, title, ContentAlignment.MiddleLeft);
        var story = new Rectangle(rect.X + 18, rect.Y + 48, rect.Width - 36, (int)(rect.Height * 0.43));
        using (var storyBrush = new SolidBrush(Color.FromArgb(142, 8, 9, 15)))
        {
            g.FillRectangle(storyBrush, story);
        }

        var lines = _state.NarrationLog.TakeLast(10).ToList();
        var y = story.Y + 12;
        foreach (var line in lines)
        {
            var used = DrawWrapped(g, line, _bodyFont, Color.FromArgb(232, 236, 244), new Rectangle(story.X + 12, y, story.Width - 24, story.Bottom - y - 8), 2);
            y += used + 4;
            if (y > story.Bottom - 24)
            {
                break;
            }
        }

        var lower = new Rectangle(rect.X + 18, story.Bottom + 14, rect.Width - 36, rect.Bottom - story.Bottom - 32);
        if (_state.ActiveEncounter is null)
        {
            DrawExploration(g, lower, biome);
        }
        else
        {
            DrawCombat(g, lower, biome);
        }
    }

    private void DrawExploration(Graphics g, Rectangle rect, Biome biome)
    {
        if (_state is null)
        {
            return;
        }

        DrawString(g, "Exploration Actions", _largeFont, Color.White, new Rectangle(rect.X, rect.Y, rect.Width, 28), ContentAlignment.MiddleLeft);
        DrawWrapped(g, biome.Description, _smallFont, Color.FromArgb(218, 226, 236), new Rectangle(rect.X, rect.Y + 32, rect.Width, 42), 2);

        var bw = Math.Max(124, (rect.Width - 20) / 4);
        var bh = 38;
        var y = rect.Y + 86;
        var x = rect.X;
        AddButton(new Rectangle(x, y, bw, bh), "Explore", () => Action(() => GameEngine.Explore(_state!)), true, "Roll d100 for a DM event: encounter, loot, trap, NPC, clue, or boss.", biome.Accent);
        AddButton(new Rectangle(x + bw + 8, y, bw, bh), "Search", () => Action(() => GameEngine.SearchForLoot(_state!)), true, "Roll a skill check to search for treasure or traps.", Color.FromArgb(100, 214, 140));
        AddButton(new Rectangle(x + (bw + 8) * 2, y, bw, bh), "Talk", () => Action(() => GameEngine.TalkToNpc(_state!)), true, "Meet an NPC and roll for dialogue choices.", Color.FromArgb(236, 181, 83));
        AddButton(new Rectangle(x + (bw + 8) * 3, y, bw, bh), "Rest", () => Action(() => GameEngine.Rest(_state!)), true, "Recover with dice rolls; a bad camp roll can trigger danger.", Color.FromArgb(104, 184, 255));

        y += bh + 10;
        AddButton(new Rectangle(x, y, bw, bh), "Market", () => Action(() => { GameEngine.OpenShop(_state!); _activeTab = TabKind.Inventory; }), true, "Generate a dice-driven shop inventory.", Color.FromArgb(255, 206, 92));
        AddButton(new Rectangle(x + bw + 8, y, bw, bh), "Delve", () => Action(() => GameEngine.DelveDeeper(_state!)), true, "Enter a procedural dungeon room with scaling danger.", Color.FromArgb(203, 132, 255));
        AddButton(new Rectangle(x + (bw + 8) * 2, y, bw, bh), "Save", () => SaveSlot(1), true, "Quick-save to slot 1.", Color.FromArgb(120, 220, 210));
        AddButton(new Rectangle(x + (bw + 8) * 3, y, bw, bh), "Oracle DM", AskOracle, _state.Settings.OptionalAiFlavor && AiDungeonMaster.IsConfigured, "Ask optional AI flavor narrator if configured; offline DM always works.", Color.FromArgb(255, 112, 188));

        var offline = _state.Settings.OptionalAiFlavor && !AiDungeonMaster.IsConfigured
            ? AiDungeonMaster.ConfigurationNotice
            : "Offline procedural DM is active. All core story, events, dice, and encounters work without an API key.";
        DrawWrapped(g, offline, _smallFont, Color.FromArgb(197, 207, 220), new Rectangle(rect.X, y + bh + 10, rect.Width, 42), 2);
    }

    private void DrawCombat(Graphics g, Rectangle rect, Biome biome)
    {
        if (_state?.ActiveEncounter is null)
        {
            return;
        }

        var encounter = _state.ActiveEncounter;
        DrawString(g, $"Combat - Round {encounter.Round}", _largeFont, Color.White, new Rectangle(rect.X, rect.Y, rect.Width, 28), ContentAlignment.MiddleLeft);

        var enemyY = rect.Y + 36;
        var enemyW = Math.Max(150, (rect.Width - 18) / Math.Max(1, encounter.Enemies.Count));
        for (var i = 0; i < encounter.Enemies.Count; i++)
        {
            var enemy = encounter.Enemies[i];
            var er = new Rectangle(rect.X + i * (enemyW + 6), enemyY, enemyW, 104);
            var selected = i == Math.Clamp(_targetIndex, 0, Math.Max(0, encounter.Enemies.Count - 1));
            DrawPanel(g, er, Color.FromArgb(selected ? 232 : 188, 22, 24, 35), selected ? Color.White : biome.Accent, selected ? 2 : 1);
            DrawEnemyIcon(g, new Rectangle(er.X + 8, er.Y + 8, 44, 44), enemy, biome);
            DrawString(g, enemy.Name, _smallFont, Color.White, new Rectangle(er.X + 58, er.Y + 8, er.Width - 66, 32), ContentAlignment.TopLeft);
            DrawBar(g, new Rectangle(er.X + 58, er.Y + 46, er.Width - 72, 10), enemy.Hp, enemy.MaxHp, Color.FromArgb(230, 72, 91));
            DrawString(g, $"HP {enemy.Hp}/{enemy.MaxHp}  AC {enemy.ArmorClass}", _smallFont, Color.FromArgb(220, 230, 240), new Rectangle(er.X + 58, er.Y + 58, er.Width - 66, 18), ContentAlignment.MiddleLeft);
            var statuses = enemy.StatusEffects.Count == 0 ? "No status" : string.Join(", ", enemy.StatusEffects.Select(s => $"{s.Name} {s.Turns}"));
            DrawString(g, statuses, _smallFont, Color.FromArgb(198, 208, 222), new Rectangle(er.X + 10, er.Bottom - 24, er.Width - 20, 18), ContentAlignment.MiddleLeft);
        }

        var controlsY = enemyY + 118;
        var abilities = CurrentAbilities().ToList();
        var bw = Math.Max(145, (rect.Width - 20) / 4);
        for (var i = 0; i < abilities.Count; i++)
        {
            var row = i / 4;
            var col = i % 4;
            var ability = abilities[i];
            var enabled = _state.Player.Mana >= ability.ManaCost;
            AddButton(new Rectangle(rect.X + col * (bw + 6), controlsY + row * 44, bw, 36), $"{i + 1}. {ability.Name}", () => Action(() => GameEngine.PlayerUseAbility(_state!, ability.Id, _targetIndex)), enabled, $"{ability.Description} Mana: {ability.ManaCost}", ClassColor(_state.Player.Class));
        }

        var miscY = controlsY + Math.Max(1, (abilities.Count + 3) / 4) * 44 + 8;
        AddButton(new Rectangle(rect.X, miscY, 130, 34), "Next Target", () => { _targetIndex = (_targetIndex + 1) % Math.Max(1, encounter.Enemies.Count); }, true, "Cycle target enemy.", biome.Accent);
        var potion = _state.Player.Inventory.FirstOrDefault(i => i.Type == ItemType.Consumable && i.Effect is "Heal" or "Mana" or "Cure" or "Bomb");
        AddButton(new Rectangle(rect.X + 140, miscY, 130, 34), potion is null ? "No Item" : $"Use {Shorten(potion.Name, 12)}", () => Action(() => { if (potion is not null) GameEngine.UseItem(_state!, potion.Id); }), potion is not null, "Use the first combat-ready consumable.", Color.FromArgb(112, 221, 155));
        AddButton(new Rectangle(rect.X + 280, miscY, 130, 34), "Basic", () => Action(() => GameEngine.BasicAttack(_state!, _targetIndex)), true, "Use your first trained ability.", Color.FromArgb(220, 185, 90));

        var status = _state.Player.StatusEffects.Count == 0 ? "No conditions" : string.Join(", ", _state.Player.StatusEffects.Select(s => $"{s.Name} {s.Turns}"));
        DrawWrapped(g, $"Your conditions: {status}", _smallFont, Color.FromArgb(220, 230, 240), new Rectangle(rect.X, miscY + 42, rect.Width, 36), 2);
    }

    private void DrawTabContent(Graphics g, Rectangle rect, Biome biome)
    {
        if (_state is null)
        {
            return;
        }

        var content = new Rectangle(rect.X + 16, rect.Y + 16, rect.Width - 32, rect.Height - 32);
        switch (_activeTab)
        {
            case TabKind.Character:
                DrawCharacterTab(g, content);
                break;
            case TabKind.Inventory:
                DrawInventoryTab(g, content);
                break;
            case TabKind.Skills:
                DrawSkillsTab(g, content);
                break;
            case TabKind.Quests:
                DrawQuestsTab(g, content);
                break;
            case TabKind.MapTravel:
                DrawMapTab(g, content, biome);
                break;
            case TabKind.DiceLog:
                DrawDiceLogTab(g, content);
                break;
            case TabKind.Settings:
                DrawSettingsTab(g, content);
                break;
            case TabKind.SaveLoad:
                DrawSaveLoadTab(g, content);
                break;
        }
    }

    private void DrawCharacterTab(Graphics g, Rectangle rect)
    {
        if (_state is null) return;
        var player = _state.Player;
        var profile = GameData.GetClass(player.Class);
        var stats = GameRules.TotalStats(player);
        DrawString(g, "Character", _largeFont, Color.White, new Rectangle(rect.X, rect.Y, rect.Width, 30), ContentAlignment.MiddleLeft);
        DrawString(g, $"{profile.Title}  Level {player.Level}", _bodyFont, ClassColor(player.Class), new Rectangle(rect.X, rect.Y + 34, rect.Width, 24), ContentAlignment.MiddleLeft);
        DrawWrapped(g, profile.Lore, _smallFont, Color.FromArgb(220, 230, 240), new Rectangle(rect.X, rect.Y + 62, rect.Width, 48), 2);

        var y = rect.Y + 116;
        DrawStatLine(g, "Might", stats.Might, rect.X, ref y);
        DrawStatLine(g, "Mind", stats.Mind, rect.X, ref y);
        DrawStatLine(g, "Agility", stats.Agility, rect.X, ref y);
        DrawStatLine(g, "Spirit", stats.Spirit, rect.X, ref y);
        DrawStatLine(g, "Vitality", stats.Vitality, rect.X, ref y);

        y += 8;
        DrawString(g, $"HP {player.Hp}/{GameRules.MaxHp(player)}   Mana {player.Mana}/{GameRules.MaxMana(player)}   AC {GameRules.ArmorClass(player)}", _bodyFont, Color.White, new Rectangle(rect.X, y, rect.Width, 24), ContentAlignment.MiddleLeft);
        y += 34;
        DrawString(g, "Equipment", _bodyFont, Color.FromArgb(245, 220, 140), new Rectangle(rect.X, y, rect.Width, 24), ContentAlignment.MiddleLeft);
        y += 26;
        DrawEquipmentLine(g, "Weapon", player.Equipment.Weapon, rect.X, ref y);
        DrawEquipmentLine(g, "Armor", player.Equipment.Armor, rect.X, ref y);
        DrawEquipmentLine(g, "Trinket", player.Equipment.Trinket, rect.X, ref y);
        y += 8;
        var conditions = player.StatusEffects.Count == 0 ? "None" : string.Join(", ", player.StatusEffects.Select(s => $"{s.Name} ({s.Turns})"));
        DrawWrapped(g, $"Strengths: {profile.Strengths}\nWeaknesses: {profile.Weaknesses}\nConditions: {conditions}", _smallFont, Color.FromArgb(220, 230, 240), new Rectangle(rect.X, y, rect.Width, rect.Bottom - y), 8);
    }

    private void DrawInventoryTab(Graphics g, Rectangle rect)
    {
        if (_state is null) return;
        DrawString(g, $"Inventory - { _state.Player.Gold} gold", _largeFont, Color.White, new Rectangle(rect.X, rect.Y, rect.Width, 30), ContentAlignment.MiddleLeft);
        var invRect = _state.ShopOpen ? new Rectangle(rect.X, rect.Y + 38, rect.Width, (rect.Height - 76) / 2) : new Rectangle(rect.X, rect.Y + 38, rect.Width, rect.Height - 120);
        DrawItemList(g, invRect, _state.Player.Inventory, _inventoryOffset, _selectedInventoryIndex, index => { _selectedInventoryIndex = index; }, "Pack");

        var selected = _selectedInventoryIndex >= 0 && _selectedInventoryIndex < _state.Player.Inventory.Count ? _state.Player.Inventory[_selectedInventoryIndex] : null;
        var actionsY = invRect.Bottom + 8;
        AddButton(new Rectangle(rect.X, actionsY, 78, 30), "Equip", () => Action(() => { if (selected is not null) GameEngine.EquipItem(_state!, selected.Id); }), selected?.Type is ItemType.Weapon or ItemType.Armor or ItemType.Trinket, "Equip selected weapon, armor, or trinket.", Color.FromArgb(120, 190, 255));
        AddButton(new Rectangle(rect.X + 84, actionsY, 72, 30), "Use", () => Action(() => { if (selected is not null) GameEngine.UseItem(_state!, selected.Id); }), selected?.Type == ItemType.Consumable, "Use selected consumable.", Color.FromArgb(120, 225, 145));
        AddButton(new Rectangle(rect.X + 162, actionsY, 82, 30), "Inspect", () => Action(() => { if (selected is not null) GameEngine.InspectItem(_state!, selected.Id); }), selected is not null, "Describe the selected item.", Color.FromArgb(230, 196, 97));
        AddButton(new Rectangle(rect.X + 250, actionsY, 70, 30), "Drop", () => Action(() => { if (selected is not null) GameEngine.DropItem(_state!, selected.Id); _selectedInventoryIndex = Math.Max(0, _selectedInventoryIndex - 1); }), selected is not null, "Drop selected item.", Color.FromArgb(240, 113, 113));
        AddButton(new Rectangle(rect.Right - 82, actionsY, 38, 30), "Up", () => { _inventoryOffset = Math.Max(0, _inventoryOffset - 1); }, _inventoryOffset > 0, "Scroll inventory up.", Color.Gray);
        AddButton(new Rectangle(rect.Right - 40, actionsY, 38, 30), "Dn", () => { _inventoryOffset = Math.Min(Math.Max(0, _state.Player.Inventory.Count - 1), _inventoryOffset + 1); }, _inventoryOffset + 6 < _state.Player.Inventory.Count, "Scroll inventory down.", Color.Gray);

        if (_state.ShopOpen)
        {
            var shopRect = new Rectangle(rect.X, actionsY + 40, rect.Width, Math.Max(80, rect.Bottom - actionsY - 82));
            DrawItemList(g, shopRect, _state.ShopStock, _shopOffset, _selectedShopIndex, index => { _selectedShopIndex = index; }, "Market Stock");
            var shopItem = _selectedShopIndex >= 0 && _selectedShopIndex < _state.ShopStock.Count ? _state.ShopStock[_selectedShopIndex] : null;
            AddButton(new Rectangle(rect.X, shopRect.Bottom + 6, 120, 28), shopItem is null ? "Buy" : $"Buy {shopItem.Value}g", () => Action(() => { if (shopItem is not null) GameEngine.BuyItem(_state!, shopItem.Id); }), shopItem is not null && _state.Player.Gold >= shopItem.Value, "Buy selected shop item.", Color.FromArgb(255, 206, 92));
            AddButton(new Rectangle(rect.Right - 82, shopRect.Bottom + 6, 38, 28), "Up", () => { _shopOffset = Math.Max(0, _shopOffset - 1); }, _shopOffset > 0, "Scroll shop up.", Color.Gray);
            AddButton(new Rectangle(rect.Right - 40, shopRect.Bottom + 6, 38, 28), "Dn", () => { _shopOffset = Math.Min(Math.Max(0, _state.ShopStock.Count - 1), _shopOffset + 1); }, _shopOffset + 4 < _state.ShopStock.Count, "Scroll shop down.", Color.Gray);
        }
    }

    private void DrawSkillsTab(Graphics g, Rectangle rect)
    {
        if (_state is null) return;
        var profile = GameData.GetClass(_state.Player.Class);
        DrawString(g, $"Skills - {_state.Player.SkillPoints} point(s)", _largeFont, Color.White, new Rectangle(rect.X, rect.Y, rect.Width, 30), ContentAlignment.MiddleLeft);
        var y = rect.Y + 40;
        DrawString(g, "Abilities", _bodyFont, Color.FromArgb(245, 220, 140), new Rectangle(rect.X, y, rect.Width, 24), ContentAlignment.MiddleLeft);
        y += 28;
        foreach (var ability in profile.Abilities)
        {
            var known = _state.Player.KnownAbilityIds.Contains(ability.Id);
            var can = !known && _state.Player.Level >= ability.LevelRequired && _state.Player.SkillPoints > 0;
            DrawWrapped(g, $"{(known ? "[Known]" : $"[Lv {ability.LevelRequired}]")} {ability.Name}: {ability.Description} Mana {ability.ManaCost}", _smallFont, known ? Color.FromArgb(196, 240, 204) : Color.FromArgb(218, 226, 236), new Rectangle(rect.X, y, rect.Width - 86, 42), 2);
            AddButton(new Rectangle(rect.Right - 78, y + 4, 74, 26), known ? "Known" : "Train", () => Action(() => GameEngine.TrainAbility(_state!, ability.Id)), can, $"Train {ability.Name}.", ClassColor(_state.Player.Class));
            y += 48;
        }

        y += 8;
        DrawString(g, "Passive Progression", _bodyFont, Color.FromArgb(245, 220, 140), new Rectangle(rect.X, y, rect.Width, 24), ContentAlignment.MiddleLeft);
        y += 28;
        foreach (var passive in profile.Passives)
        {
            var known = _state.Player.LearnedPassiveIds.Contains(passive.Id);
            var can = !known && _state.Player.Level >= passive.LevelRequired && _state.Player.SkillPoints > 0;
            DrawWrapped(g, $"{(known ? "[Learned]" : $"[Lv {passive.LevelRequired}]")} {passive.Name}: {passive.Description}", _smallFont, known ? Color.FromArgb(196, 240, 204) : Color.FromArgb(218, 226, 236), new Rectangle(rect.X, y, rect.Width - 86, 42), 2);
            AddButton(new Rectangle(rect.Right - 78, y + 4, 74, 26), known ? "Done" : "Learn", () => Action(() => GameEngine.TrainPassive(_state!, passive.Id)), can, $"Learn {passive.Name}.", Color.FromArgb(115, 210, 170));
            y += 48;
        }
    }

    private void DrawQuestsTab(Graphics g, Rectangle rect)
    {
        if (_state is null) return;
        DrawString(g, "Quests", _largeFont, Color.White, new Rectangle(rect.X, rect.Y, rect.Width, 30), ContentAlignment.MiddleLeft);
        var y = rect.Y + 42;
        foreach (var quest in _state.Quests.Take(9))
        {
            var color = quest.Status == QuestStatus.Completed ? Color.FromArgb(150, 235, 165) : quest.IsMainQuest ? Color.FromArgb(255, 218, 118) : Color.FromArgb(218, 226, 236);
            DrawString(g, $"{quest.Name} [{quest.Status}] {quest.Progress}/{quest.Target}", _bodyFont, color, new Rectangle(rect.X, y, rect.Width, 24), ContentAlignment.MiddleLeft);
            y += 26;
            var used = DrawWrapped(g, quest.Goal, _smallFont, Color.FromArgb(206, 216, 228), new Rectangle(rect.X + 8, y, rect.Width - 8, 44), 2);
            y += used + 10;
            if (y > rect.Bottom - 40) break;
        }
    }

    private void DrawMapTab(Graphics g, Rectangle rect, Biome current)
    {
        if (_state is null) return;
        DrawString(g, "Map / Travel", _largeFont, Color.White, new Rectangle(rect.X, rect.Y, rect.Width, 30), ContentAlignment.MiddleLeft);
        var y = rect.Y + 42;
        foreach (var biome in GameData.Biomes)
        {
            var unlocked = _state.UnlockedBiomeIds.Contains(biome.Id);
            var active = biome.Id == current.Id;
            var row = new Rectangle(rect.X, y, rect.Width, 48);
            using var rowBrush = new SolidBrush(Color.FromArgb(active ? 92 : 36, biome.Primary));
            g.FillRectangle(rowBrush, row);
            using var pen = new Pen(active ? Color.White : Color.FromArgb(80, biome.Accent), active ? 2 : 1);
            g.DrawRectangle(pen, row);
            DrawString(g, $"{biome.MinLevel}. {biome.Name}", _bodyFont, unlocked ? Color.White : Color.FromArgb(145, 150, 160), new Rectangle(row.X + 8, row.Y + 4, row.Width - 96, 20), ContentAlignment.MiddleLeft);
            DrawString(g, unlocked ? biome.Kind : "Locked", _smallFont, unlocked ? Color.FromArgb(220, 230, 240) : Color.FromArgb(130, 135, 145), new Rectangle(row.X + 8, row.Y + 24, row.Width - 96, 18), ContentAlignment.MiddleLeft);
            AddButton(new Rectangle(row.Right - 82, row.Y + 9, 74, 30), active ? "Here" : "Travel", () => Action(() => GameEngine.TravelTo(_state!, biome.Id)), unlocked && !active, $"Travel to {biome.Name}.", biome.Accent);
            y += 54;
            if (y > rect.Bottom - 30) break;
        }
    }

    private void DrawDiceLogTab(Graphics g, Rectangle rect)
    {
        if (_state is null) return;
        DrawString(g, "Dice Log", _largeFont, Color.White, new Rectangle(rect.X, rect.Y, rect.Width, 30), ContentAlignment.MiddleLeft);
        var y = rect.Y + 42;
        foreach (var roll in _state.DiceLog.TakeLast(18).Reverse())
        {
            var color = roll.Critical == "Critical Success" ? Color.FromArgb(120, 245, 160) : roll.Critical == "Critical Failure" ? Color.FromArgb(255, 122, 122) : Color.FromArgb(224, 232, 242);
            var text = $"{roll.Time:HH:mm:ss} {roll.Actor}: {roll.Notation} = {roll.Total} [{string.Join(",", roll.Rolls)}] {roll.Reason}";
            DrawString(g, text, _monoFont, color, new Rectangle(rect.X, y, rect.Width, 20), ContentAlignment.MiddleLeft);
            y += 22;
            if (y > rect.Bottom - 20) break;
        }
    }

    private void DrawSettingsTab(Graphics g, Rectangle rect)
    {
        if (_state is null) return;
        DrawString(g, "Settings", _largeFont, Color.White, new Rectangle(rect.X, rect.Y, rect.Width, 30), ContentAlignment.MiddleLeft);
        var y = rect.Y + 48;
        AddSettingButton(g, rect, ref y, "Window Mode", _state.Settings.Fullscreen ? "Fullscreen" : "Windowed", ToggleFullscreen);
        AddSettingButton(g, rect, ref y, "Resolution", $"{_resolutions[_state.Settings.ResolutionIndex].Width}x{_resolutions[_state.Settings.ResolutionIndex].Height}", CycleResolution);
        AddSettingButton(g, rect, ref y, "Volume", $"{_state.Settings.Volume}%", () => { _state.Settings.Volume = (_state.Settings.Volume + 25) % 125; _audio.Apply(_state); });
        AddSettingButton(g, rect, ref y, "Text Speed", TextSpeedName(_state.Settings.TextSpeed), () => { _state.Settings.TextSpeed = _state.Settings.TextSpeed % 3 + 1; });
        AddSettingButton(g, rect, ref y, "Difficulty", _state.Settings.Difficulty.ToString(), () => { _state.Settings.Difficulty = (Difficulty)(((int)_state.Settings.Difficulty + 1) % Enum.GetValues<Difficulty>().Length); });
        AddSettingButton(g, rect, ref y, "Optional AI", _state.Settings.OptionalAiFlavor ? "On" : "Off", () => { _state.Settings.OptionalAiFlavor = !_state.Settings.OptionalAiFlavor; GameEngine.AddNarration(_state, _state.Settings.OptionalAiFlavor ? "Optional AI flavor enabled. Configure endpoint variables or use offline fallback." : "Optional AI flavor disabled. Offline DM remains active."); });
        y += 10;
        DrawWrapped(g, "Controls: F11 toggles fullscreen. Ctrl+S saves slot 1. Ctrl+L loads slot 1. In combat, number keys 1-9 activate trained abilities. Mouse controls all tabs and actions.", _smallFont, Color.FromArgb(218, 226, 236), new Rectangle(rect.X, y, rect.Width, 92), 5);
    }

    private void DrawSaveLoadTab(Graphics g, Rectangle rect)
    {
        DrawString(g, "Save / Load", _largeFont, Color.White, new Rectangle(rect.X, rect.Y, rect.Width, 30), ContentAlignment.MiddleLeft);
        var y = rect.Y + 48;
        for (var slot = 1; slot <= 3; slot++)
        {
            var exists = SaveManager.Exists(slot);
            DrawString(g, $"Slot {slot}: {SaveManager.SlotSummary(slot)}", _bodyFont, Color.FromArgb(224, 232, 242), new Rectangle(rect.X, y, rect.Width, 24), ContentAlignment.MiddleLeft);
            AddButton(new Rectangle(rect.X, y + 30, 112, 32), $"Save {slot}", () => SaveSlot(slot), _state is not null, $"Save to slot {slot}.", Color.FromArgb(111, 218, 196));
            AddButton(new Rectangle(rect.X + 122, y + 30, 112, 32), $"Load {slot}", () => LoadSlot(slot), exists, $"Load slot {slot}.", Color.FromArgb(108, 180, 250));
            y += 78;
        }

        y += 8;
        AddButton(new Rectangle(rect.X, y, 160, 34), "New Campaign", () => { _screen = ScreenMode.ClassSelect; _state = null; _audio.Stop(); }, true, "Return to class selection. Save first if needed.", Color.FromArgb(240, 128, 128));
        DrawWrapped(g, $"Save folder: {SaveManager.SaveDirectory}", _smallFont, Color.FromArgb(190, 202, 216), new Rectangle(rect.X, y + 44, rect.Width, 62), 3);
        if (!string.IsNullOrWhiteSpace(_statusMessage))
        {
            DrawWrapped(g, _statusMessage, _smallFont, Color.FromArgb(224, 232, 242), new Rectangle(rect.X, y + 106, rect.Width, 34), 2);
        }
    }

    private void DrawTabs(Graphics g, Rectangle rect, Biome biome)
    {
        var tabs = Enum.GetValues<TabKind>();
        var w = rect.Width / tabs.Length;
        for (var i = 0; i < tabs.Length; i++)
        {
            var tab = tabs[i];
            var r = new Rectangle(rect.X + i * w, rect.Y, i == tabs.Length - 1 ? rect.Right - (rect.X + i * w) : w - 4, rect.Height);
            var active = tab == _activeTab;
            AddButton(r, TabLabel(tab), () => { _activeTab = tab; }, true, $"Open {TabLabel(tab)} tab.", active ? biome.Accent : Color.FromArgb(70, 84, 105));
            if (active)
            {
                using var pen = new Pen(Color.White, 2);
                g.DrawRectangle(pen, r);
            }
        }
    }

    private void DrawVitals(Graphics g, Rectangle rect)
    {
        if (_state is null) return;
        var p = _state.Player;
        DrawString(g, $"{p.Class} Lv {p.Level}  Gold {p.Gold}  Day {_state.CampaignDay}", _smallFont, Color.FromArgb(232, 238, 246), new Rectangle(rect.X, rect.Y, rect.Width, 18), ContentAlignment.MiddleLeft);
        DrawBar(g, new Rectangle(rect.X, rect.Y + 22, 170, 12), p.Hp, GameRules.MaxHp(p), Color.FromArgb(231, 76, 91));
        DrawBar(g, new Rectangle(rect.X + 188, rect.Y + 22, 170, 12), p.Mana, GameRules.MaxMana(p), Color.FromArgb(78, 169, 255));
        DrawBar(g, new Rectangle(rect.X, rect.Y + 42, rect.Width - 8, 8), p.Experience, GameRules.XpForNextLevel(p), Color.FromArgb(246, 204, 84));
    }

    private void DrawBiomeScene(Graphics g, Rectangle rect, Biome biome)
    {
        using var bg = new LinearGradientBrush(rect, Darken(biome.Primary, 0.45f), Darken(biome.Secondary, 0.35f), LinearGradientMode.Vertical);
        g.FillRectangle(bg, rect);
        using var haze = new SolidBrush(Color.FromArgb(45, biome.Accent));

        switch (biome.Id)
        {
            case "city":
                for (var i = 0; i < 12; i++)
                {
                    var w = 70 + i % 3 * 24;
                    var h = 180 + (i * 37) % 220;
                    var x = i * rect.Width / 11 - 30;
                    var y = rect.Bottom - h;
                    using var b = new SolidBrush(Color.FromArgb(110, i % 2 == 0 ? biome.Primary : biome.Secondary));
                    g.FillRectangle(b, x, y, w, h);
                    using var lamp = new SolidBrush(Color.FromArgb(210, biome.Accent));
                    for (var ly = y + 24; ly < rect.Bottom - 20; ly += 42) g.FillEllipse(lamp, x + 14, ly, 8, 8);
                }
                break;
            case "dungeon":
            case "temple":
                for (var i = 0; i < 9; i++)
                {
                    var x = i * rect.Width / 8;
                    using var pen = new Pen(Color.FromArgb(90, biome.Secondary), 18);
                    g.DrawArc(pen, x - 90, rect.Bottom - 310, 180, 260, 180, 180);
                }
                for (var i = 0; i < 40; i++)
                {
                    using var b = new SolidBrush(Color.FromArgb(50, biome.Accent));
                    g.FillEllipse(b, (i * 97) % rect.Width, rect.Top + 80 + (i * 53) % (rect.Height - 120), 8 + i % 18, 8 + i % 18);
                }
                break;
            case "forest":
            case "swamp":
                for (var i = 0; i < 16; i++)
                {
                    var x = i * rect.Width / 15 - 20;
                    using var trunk = new Pen(Color.FromArgb(135, 45, 69, 47), 16 + i % 5);
                    g.DrawLine(trunk, x, rect.Bottom, x + (i % 3 - 1) * 30, rect.Top + 100 + i % 4 * 30);
                    using var leaf = new SolidBrush(Color.FromArgb(96, i % 2 == 0 ? biome.Secondary : biome.Accent));
                    g.FillEllipse(leaf, x - 70, rect.Top + 70 + i % 4 * 35, 160, 110);
                }
                if (biome.Id == "swamp")
                {
                    using var water = new SolidBrush(Color.FromArgb(95, 30, 82, 84));
                    g.FillEllipse(water, rect.X - 60, rect.Bottom - 150, rect.Width + 120, 220);
                }
                break;
            case "mountain":
                for (var i = 0; i < 7; i++)
                {
                    var x = i * rect.Width / 6 - 120;
                    Point[] peak = { new(x, rect.Bottom), new(x + 210, rect.Top + 70 + i % 2 * 70), new(x + 420, rect.Bottom) };
                    using var b = new SolidBrush(Color.FromArgb(122, i % 2 == 0 ? biome.Primary : biome.Secondary));
                    g.FillPolygon(b, peak);
                    using var snow = new SolidBrush(Color.FromArgb(170, Color.White));
                    Point[] cap = { new(x + 175, rect.Top + 120 + i % 2 * 70), new(x + 210, rect.Top + 70 + i % 2 * 70), new(x + 250, rect.Top + 125 + i % 2 * 70) };
                    g.FillPolygon(snow, cap);
                }
                break;
            case "desert":
                using (var sun = new SolidBrush(Color.FromArgb(165, biome.Accent)))
                {
                    g.FillEllipse(sun, rect.Right - 260, rect.Top + 70, 150, 150);
                }
                for (var i = 0; i < 8; i++)
                {
                    var x = i * rect.Width / 7 - 80;
                    Point[] ruin = { new(x, rect.Bottom - 60), new(x + 90, rect.Bottom - 260 - i % 2 * 50), new(x + 180, rect.Bottom - 60) };
                    using var b = new SolidBrush(Color.FromArgb(115, biome.Secondary));
                    g.FillPolygon(b, ruin);
                }
                break;
            case "crystal":
            case "final":
                for (var i = 0; i < 26; i++)
                {
                    var x = (i * 83) % rect.Width;
                    var y = rect.Top + 70 + (i * 47) % (rect.Height - 100);
                    var h = 70 + i % 7 * 18;
                    Point[] shard = { new(x, y), new(x + 26, y - h / 2), new(x + 52, y), new(x + 34, y + h), new(x + 12, y + h) };
                    using var b = new SolidBrush(Color.FromArgb(90 + i % 4 * 20, i % 3 == 0 ? biome.Accent : biome.Secondary));
                    g.FillPolygon(b, shard);
                }
                break;
            case "graveyard":
                for (var i = 0; i < 18; i++)
                {
                    var x = i * rect.Width / 17 - 25;
                    var y = rect.Bottom - 110 - i % 4 * 18;
                    using var tomb = new SolidBrush(Color.FromArgb(130, biome.Secondary));
                    g.FillPie(tomb, x, y, 50, 60, 180, 180);
                    g.FillRectangle(tomb, x, y + 30, 50, 72);
                    using var fire = new SolidBrush(Color.FromArgb(180, biome.Accent));
                    g.FillEllipse(fire, x + 16, y - 16, 18, 26);
                }
                break;
        }

        g.FillRectangle(haze, rect);
    }

    private void DrawTitleScene(Graphics g, Rectangle rect)
    {
        var fakeBiome = GameData.GetBiome("crystal");
        DrawBiomeScene(g, rect, fakeBiome);
        using var veil = new LinearGradientBrush(rect, Color.FromArgb(190, 8, 10, 21), Color.FromArgb(100, 20, 20, 40), LinearGradientMode.Horizontal);
        g.FillRectangle(veil, rect);
        using var dieBrush = new SolidBrush(Color.FromArgb(180, 255, 255, 255));
        for (var i = 0; i < 7; i++)
        {
            DrawDie(g, new Point(rect.Right - 210 + i % 2 * 58, rect.Top + 92 + i * 58), 22 + i % 3 * 4, dieBrush, GameData.GetBiome("final").Accent, $"d{new[] { 4, 6, 8, 10, 12, 20, 100 }[i]}");
        }
    }

    private void DrawClassArt(Graphics g, Rectangle rect, CharacterClass cls)
    {
        using var bg = new LinearGradientBrush(rect, Color.FromArgb(90, ClassColor(cls)), Color.FromArgb(30, Color.White), LinearGradientMode.ForwardDiagonal);
        g.FillRectangle(bg, rect);
        using var pen = new Pen(Color.FromArgb(210, ClassColor(cls)), 4);
        using var brush = new SolidBrush(Color.FromArgb(190, ClassColor(cls)));
        var cx = rect.X + rect.Width / 2;
        var cy = rect.Y + rect.Height / 2;
        switch (cls)
        {
            case CharacterClass.Warrior:
                g.FillRectangle(brush, cx - 10, cy - 42, 20, 84);
                g.DrawLine(pen, cx - 42, cy + 18, cx + 42, cy - 34);
                g.DrawEllipse(pen, cx - 58, cy - 30, 48, 66);
                break;
            case CharacterClass.Mage:
                g.DrawLine(pen, cx - 34, cy + 46, cx + 30, cy - 42);
                g.FillEllipse(brush, cx + 18, cy - 52, 28, 28);
                g.DrawArc(pen, cx - 60, cy - 25, 120, 72, 20, 300);
                break;
            case CharacterClass.Rogue:
                g.DrawLine(pen, cx - 44, cy + 38, cx + 20, cy - 44);
                g.DrawLine(pen, cx + 44, cy + 38, cx - 20, cy - 44);
                g.FillPolygon(brush, new[] { new Point(cx, cy - 50), new Point(cx + 44, cy), new Point(cx, cy + 50), new Point(cx - 44, cy) });
                break;
            case CharacterClass.Cleric:
                g.DrawLine(pen, cx, cy - 48, cx, cy + 48);
                g.DrawLine(pen, cx - 42, cy - 10, cx + 42, cy - 10);
                g.DrawEllipse(pen, cx - 36, cy - 36, 72, 72);
                break;
        }
    }

    private void DrawEnemyIcon(Graphics g, Rectangle rect, Enemy enemy, Biome biome)
    {
        using var brush = new SolidBrush(enemy.IsBoss ? biome.Accent : biome.Secondary);
        using var pen = new Pen(Color.White, enemy.IsBoss ? 2 : 1);
        if (enemy.IsBoss)
        {
            Point[] crown =
            {
                new(rect.X + rect.Width / 2, rect.Y),
                new(rect.Right, rect.Y + rect.Height / 2),
                new(rect.X + rect.Width / 2, rect.Bottom),
                new(rect.X, rect.Y + rect.Height / 2)
            };
            g.FillPolygon(brush, crown);
            g.DrawPolygon(pen, crown);
        }
        else
        {
            g.FillEllipse(brush, rect);
            g.DrawEllipse(pen, rect);
        }
    }

    private void DrawItemList(Graphics g, Rectangle rect, List<Item> items, int offset, int selectedIndex, Action<int> select, string title)
    {
        DrawString(g, title, _bodyFont, Color.FromArgb(245, 220, 140), new Rectangle(rect.X, rect.Y, rect.Width, 22), ContentAlignment.MiddleLeft);
        var y = rect.Y + 26;
        var rows = Math.Max(1, (rect.Bottom - y) / 34);
        for (var i = 0; i < rows && i + offset < items.Count; i++)
        {
            var index = i + offset;
            var item = items[index];
            var row = new Rectangle(rect.X, y + i * 34, rect.Width, 30);
            var selected = index == selectedIndex;
            using var b = new SolidBrush(Color.FromArgb(selected ? 88 : 38, RarityColor(item.Rarity)));
            g.FillRectangle(b, row);
            using var p = new Pen(selected ? Color.White : Color.FromArgb(70, RarityColor(item.Rarity)), selected ? 2 : 1);
            g.DrawRectangle(p, row);
            DrawString(g, $"{item.Name} [{item.Rarity}] {(item.Type == ItemType.Consumable ? item.Effect : item.Slot)}", _smallFont, Color.White, new Rectangle(row.X + 8, row.Y + 2, row.Width - 82, 26), ContentAlignment.MiddleLeft);
            DrawString(g, $"{item.Value}g", _smallFont, Color.FromArgb(228, 232, 240), new Rectangle(row.Right - 70, row.Y + 2, 64, 26), ContentAlignment.MiddleRight);
            AddButton(row, item.Name, () => select(index), true, item.Description, Color.Transparent, draw: false);
        }

        if (items.Count == 0)
        {
            DrawString(g, "Empty", _smallFont, Color.FromArgb(170, 180, 194), new Rectangle(rect.X, y, rect.Width, 28), ContentAlignment.MiddleLeft);
        }
    }

    private void DrawStatsPips(Graphics g, Stats stats, Rectangle rect)
    {
        var names = new[] { ("MIG", stats.Might), ("MND", stats.Mind), ("AGI", stats.Agility), ("SPI", stats.Spirit), ("VIT", stats.Vitality) };
        var w = rect.Width / names.Length;
        for (var i = 0; i < names.Length; i++)
        {
            DrawString(g, names[i].Item1, _smallFont, Color.FromArgb(220, 228, 238), new Rectangle(rect.X + i * w, rect.Y, w, 16), ContentAlignment.MiddleCenter);
            DrawString(g, names[i].Item2.ToString(), _bodyFont, Color.White, new Rectangle(rect.X + i * w, rect.Y + 18, w, 22), ContentAlignment.MiddleCenter);
        }
    }

    private void DrawStatLine(Graphics g, string name, int value, int x, ref int y)
    {
        DrawString(g, $"{name}: {value}", _bodyFont, Color.FromArgb(226, 234, 244), new Rectangle(x, y, 120, 22), ContentAlignment.MiddleLeft);
        using var pip = new SolidBrush(Color.FromArgb(180, 120, 200, 255));
        for (var i = 0; i < value; i++)
        {
            g.FillEllipse(pip, x + 118 + i * 13, y + 6, 8, 8);
        }
        y += 24;
    }

    private void DrawEquipmentLine(Graphics g, string slot, Item? item, int x, ref int y)
    {
        var text = item is null ? $"{slot}: none" : $"{slot}: {item.Name} +{item.Power}";
        DrawString(g, text, _smallFont, item is null ? Color.FromArgb(150, 160, 175) : RarityColor(item.Rarity), new Rectangle(x, y, 420, 22), ContentAlignment.MiddleLeft);
        y += 24;
    }

    private void AddSettingButton(Graphics g, Rectangle rect, ref int y, string label, string value, Action action)
    {
        DrawString(g, label, _bodyFont, Color.FromArgb(224, 232, 242), new Rectangle(rect.X, y, rect.Width - 145, 32), ContentAlignment.MiddleLeft);
        AddButton(new Rectangle(rect.Right - 138, y, 138, 32), value, action, true, $"Change {label}.", Color.FromArgb(104, 184, 255));
        y += 44;
    }

    private void DrawDiceBurst(Graphics g)
    {
        if (_state?.DiceLog.Count > 0 != true)
        {
            return;
        }

        var roll = _state.DiceLog.Last();
        var age = Math.Max(0, (DateTime.Now - roll.Time).TotalSeconds);
        if (age > 4.5)
        {
            return;
        }

        var alpha = (int)(220 * Math.Max(0, 1 - age / 4.5));
        var center = new Point(ClientRectangle.Width / 2, 62);
        using var fill = new SolidBrush(Color.FromArgb(alpha, roll.Critical == "Critical Failure" ? Color.FromArgb(235, 77, 77) : roll.Critical == "Critical Success" ? Color.FromArgb(88, 235, 139) : Color.FromArgb(255, 213, 91)));
        DrawDie(g, center, 34 + (int)(Math.Sin(_time * 8) * 2), fill, Color.White, $"d{roll.Sides}");
        DrawString(g, roll.Total.ToString(), _largeFont, Color.FromArgb(alpha, 15, 18, 28), new Rectangle(center.X - 40, center.Y - 17, 80, 34), ContentAlignment.MiddleCenter);
        DrawString(g, roll.Reason, _smallFont, Color.FromArgb(alpha, 255, 255, 255), new Rectangle(center.X - 220, center.Y + 38, 440, 22), ContentAlignment.MiddleCenter);
    }

    private void DrawDie(Graphics g, Point center, int radius, Brush fill, Color outline, string label)
    {
        var points = new List<Point>();
        for (var i = 0; i < 6; i++)
        {
            var angle = Math.PI / 6 + i * Math.PI / 3;
            points.Add(new Point(center.X + (int)(Math.Cos(angle) * radius), center.Y + (int)(Math.Sin(angle) * radius)));
        }

        g.FillPolygon(fill, points.ToArray());
        using var pen = new Pen(outline, 2);
        g.DrawPolygon(pen, points.ToArray());
        DrawString(g, label, _smallFont, Color.FromArgb(24, 28, 38), new Rectangle(center.X - radius, center.Y - radius, radius * 2, radius), ContentAlignment.MiddleCenter);
    }

    private void DrawTooltip(Graphics g)
    {
        if (string.IsNullOrWhiteSpace(_tooltip))
        {
            return;
        }

        var mouse = PointToClient(MousePosition);
        var size = g.MeasureString(_tooltip, _smallFont, 320).ToSize();
        var rect = new Rectangle(mouse.X + 16, mouse.Y + 18, Math.Min(340, size.Width + 18), size.Height + 14);
        if (rect.Right > ClientRectangle.Right - 10) rect.X = ClientRectangle.Right - rect.Width - 10;
        if (rect.Bottom > ClientRectangle.Bottom - 10) rect.Y = mouse.Y - rect.Height - 12;
        DrawPanel(g, rect, Color.FromArgb(240, 18, 22, 32), Color.FromArgb(255, 218, 113), 1);
        DrawWrapped(g, _tooltip, _smallFont, Color.White, new Rectangle(rect.X + 8, rect.Y + 7, rect.Width - 16, rect.Height - 12), 4);
    }

    private void DrawPanel(Graphics g, Rectangle rect, Color fill, Color border, int thickness)
    {
        using var brush = new SolidBrush(fill);
        using var pen = new Pen(Color.FromArgb(180, border), thickness);
        g.FillRectangle(brush, rect);
        g.DrawRectangle(pen, rect);
    }

    private void DrawBar(Graphics g, Rectangle rect, int value, int max, Color color)
    {
        using var bg = new SolidBrush(Color.FromArgb(75, 0, 0, 0));
        g.FillRectangle(bg, rect);
        var pct = max <= 0 ? 0 : Math.Clamp(value / (float)max, 0, 1);
        using var fill = new SolidBrush(color);
        g.FillRectangle(fill, rect.X, rect.Y, (int)(rect.Width * pct), rect.Height);
        using var pen = new Pen(Color.FromArgb(130, Color.White), 1);
        g.DrawRectangle(pen, rect);
    }

    private int DrawWrapped(Graphics g, string text, Font font, Color color, Rectangle rect, int maxLines)
    {
        var lines = Wrap(g, text, font, rect.Width);
        if (maxLines > 0 && lines.Count > maxLines)
        {
            lines = lines.Take(maxLines).ToList();
            lines[^1] = Shorten(lines[^1] + "...", Math.Max(12, rect.Width / 7));
        }

        using var brush = new SolidBrush(color);
        var y = rect.Y;
        var lineHeight = (int)Math.Ceiling(font.GetHeight(g)) + 2;
        foreach (var line in lines)
        {
            if (y + lineHeight > rect.Bottom) break;
            g.DrawString(line, font, brush, new RectangleF(rect.X, y, rect.Width, lineHeight));
            y += lineHeight;
        }

        return Math.Max(0, y - rect.Y);
    }

    private List<string> Wrap(Graphics g, string text, Font font, int width)
    {
        var result = new List<string>();
        foreach (var paragraph in text.Replace("\r", "").Split('\n'))
        {
            var words = paragraph.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            var line = "";
            foreach (var word in words)
            {
                var candidate = string.IsNullOrEmpty(line) ? word : line + " " + word;
                if (g.MeasureString(candidate, font).Width <= width || string.IsNullOrEmpty(line))
                {
                    line = candidate;
                }
                else
                {
                    result.Add(line);
                    line = word;
                }
            }

            if (!string.IsNullOrWhiteSpace(line))
            {
                result.Add(line);
            }
        }

        return result.Count == 0 ? new List<string> { "" } : result;
    }

    private void DrawString(Graphics g, string text, Font font, Color color, Rectangle rect, ContentAlignment alignment)
    {
        using var brush = new SolidBrush(color);
        using var format = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };
        format.Alignment = alignment is ContentAlignment.TopCenter or ContentAlignment.MiddleCenter or ContentAlignment.BottomCenter ? StringAlignment.Center
            : alignment is ContentAlignment.TopRight or ContentAlignment.MiddleRight or ContentAlignment.BottomRight ? StringAlignment.Far : StringAlignment.Near;
        format.LineAlignment = alignment is ContentAlignment.MiddleLeft or ContentAlignment.MiddleCenter or ContentAlignment.MiddleRight ? StringAlignment.Center
            : alignment is ContentAlignment.BottomLeft or ContentAlignment.BottomCenter or ContentAlignment.BottomRight ? StringAlignment.Far : StringAlignment.Near;
        g.DrawString(text, font, brush, rect, format);
    }

    private void AddButton(Rectangle rect, string text, Action action, bool enabled, string tooltip, Color accent, bool draw = true)
    {
        _buttons.Add(new UiButton(rect, text, action, enabled, tooltip));
        if (!draw)
        {
            return;
        }

        var g = _currentGraphics;
        if (g is null)
        {
            return;
        }

        using var fill = new SolidBrush(enabled ? Color.FromArgb(210, Darken(accent, 0.18f)) : Color.FromArgb(105, 65, 69, 78));
        using var pen = new Pen(enabled ? Color.FromArgb(210, accent) : Color.FromArgb(90, 120, 125, 135), 1);
        g.FillRectangle(fill, rect);
        g.DrawRectangle(pen, rect);
        DrawString(g, text, _smallFont, enabled ? Color.White : Color.FromArgb(150, 155, 164), rect, ContentAlignment.MiddleCenter);
    }

    private void Action(Action action)
    {
        if (_state is null)
        {
            return;
        }

        action();
        _selectedInventoryIndex = Math.Clamp(_selectedInventoryIndex, 0, Math.Max(0, _state.Player.Inventory.Count - 1));
        _selectedShopIndex = Math.Clamp(_selectedShopIndex, 0, Math.Max(0, _state.ShopStock.Count - 1));
        _targetIndex = Math.Clamp(_targetIndex, 0, Math.Max(0, _state.ActiveEncounter?.Enemies.Count - 1 ?? 0));
        _audio.Apply(_state);
    }

    private IEnumerable<Ability> CurrentAbilities()
    {
        if (_state is null) return Enumerable.Empty<Ability>();
        var profile = GameData.GetClass(_state.Player.Class);
        return profile.Abilities.Where(a => _state.Player.KnownAbilityIds.Contains(a.Id));
    }

    private void StartNewGame(CharacterClass cls)
    {
        _state = GameEngine.NewGame(cls);
        _screen = ScreenMode.Campaign;
        _activeTab = TabKind.Character;
        _selectedInventoryIndex = 0;
        _selectedShopIndex = 0;
        _targetIndex = 0;
        ApplyWindowModeFromSettings();
        _audio.Apply(_state);
    }

    private void SaveSlot(int slot)
    {
        if (_state is null)
        {
            return;
        }

        if (SaveManager.TrySave(_state, slot, out var message))
        {
            ShowStatus(message);
            return;
        }

        ShowStatus(message);
    }

    private void LoadSlot(int slot)
    {
        if (!SaveManager.TryLoad(slot, out var loaded, out var message) || loaded is null)
        {
            ShowStatus(message);
            return;
        }

        _state = loaded;
        _statusMessage = message;
        _screen = ScreenMode.Campaign;
        _activeTab = TabKind.Character;
        _selectedInventoryIndex = 0;
        _selectedShopIndex = 0;
        _targetIndex = 0;
        ApplyWindowModeFromSettings();
        _audio.Apply(_state);
    }

    private void ShowStatus(string message)
    {
        _statusMessage = message;
        if (_state is not null)
        {
            GameEngine.AddNarration(_state, message);
        }

        Invalidate();
    }

    private async void AskOracle()
    {
        if (_state is null)
        {
            return;
        }

        _aiCts?.Cancel();
        _aiCts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        GameEngine.AddNarration(_state, "The optional Oracle DM listens through the static between worlds...");
        var line = await AiDungeonMaster.RequestFlavorAsync(_state, _aiCts.Token);
        if (!IsDisposed && _state is not null)
        {
            BeginInvoke(() =>
            {
                GameEngine.AddNarration(_state, line is null ? "The Oracle DM is silent, so the offline Dungeon Master continues without missing a beat." : "Oracle DM: " + line);
                Invalidate();
            });
        }
    }

    private void ToggleFullscreen()
    {
        if (_state is null)
        {
            return;
        }

        _state.Settings.Fullscreen = !_state.Settings.Fullscreen;
        ApplyWindowModeFromSettings();
    }

    private void CycleResolution()
    {
        if (_state is null)
        {
            return;
        }

        _state.Settings.ResolutionIndex = (_state.Settings.ResolutionIndex + 1) % _resolutions.Length;
        if (!_state.Settings.Fullscreen)
        {
            ClientSize = _resolutions[_state.Settings.ResolutionIndex];
            CenterToScreen();
        }
    }

    private void ApplyWindowModeFromSettings()
    {
        if (_state is null)
        {
            return;
        }

        if (_state.Settings.Fullscreen)
        {
            if (FormBorderStyle != FormBorderStyle.None)
            {
                _windowedBounds = Bounds;
                _windowedBorder = FormBorderStyle;
            }

            FormBorderStyle = FormBorderStyle.None;
            WindowState = FormWindowState.Maximized;
        }
        else
        {
            WindowState = FormWindowState.Normal;
            FormBorderStyle = _windowedBorder == FormBorderStyle.None ? FormBorderStyle.Sizable : _windowedBorder;
            if (_windowedBounds.Width > 0 && _windowedBounds.Height > 0)
            {
                Bounds = _windowedBounds;
            }
        }
    }

    private static string TabLabel(TabKind tab) => tab switch
    {
        TabKind.MapTravel => "Map/Travel",
        TabKind.DiceLog => "Dice Log",
        TabKind.SaveLoad => "Save/Load",
        _ => tab.ToString()
    };

    private static string TextSpeedName(int speed) => speed switch
    {
        1 => "Slow",
        2 => "Normal",
        _ => "Fast"
    };

    private static Color ClassColor(CharacterClass cls) => cls switch
    {
        CharacterClass.Warrior => Color.FromArgb(229, 83, 76),
        CharacterClass.Mage => Color.FromArgb(113, 172, 255),
        CharacterClass.Rogue => Color.FromArgb(130, 223, 140),
        CharacterClass.Cleric => Color.FromArgb(255, 218, 105),
        _ => Color.White
    };

    private static Color RarityColor(string rarity) => rarity switch
    {
        "Mythic" => Color.FromArgb(255, 86, 184),
        "Rare" => Color.FromArgb(98, 177, 255),
        "Uncommon" => Color.FromArgb(116, 232, 144),
        _ => Color.FromArgb(222, 224, 230)
    };

    private static Color Darken(Color color, float amount)
    {
        amount = Math.Clamp(amount, 0, 1);
        return Color.FromArgb(color.A, (int)(color.R * (1 - amount)), (int)(color.G * (1 - amount)), (int)(color.B * (1 - amount)));
    }

    private static string Shorten(string text, int max) => text.Length <= max ? text : text[..Math.Max(0, max - 1)] + "...";
}

internal sealed record UiButton(Rectangle Bounds, string Text, Action Click, bool Enabled, string Tooltip);
