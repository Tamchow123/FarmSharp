using FarmSharp.Console.Input;
using FarmSharp.Console.Ui;
using FarmSharp.Engine;
using FarmSharp.Engine.Concepts;
using FarmSharp.Engine.Logging;
using FarmSharp.Engine.Simulation;
using FarmSharp.Engine.State;
using FarmSharp.Engine.Techs;
using Spectre.Console;
using Spectre.Console.Rendering;

namespace FarmSharp.Console;

/// <summary>Which view the terminal is showing.</summary>
internal enum UiMode
{
    /// <summary>The farm and its panels.</summary>
    Farm,

    /// <summary>The unlock shop.</summary>
    Shop,

    /// <summary>Help and the concept card index.</summary>
    Help,

    /// <summary>One concept card, full width.</summary>
    Concept,

    /// <summary>The first-run explanation.</summary>
    Welcome,
}

/// <summary>
/// The terminal host: one live display driven from immutable snapshots, one key thread, one file
/// watcher. It holds no game rules of its own.
/// </summary>
internal sealed class App : IDisposable
{
    private const int MinimumWidth = 82;
    private const int MinimumHeight = 24;
    private const int SideColumnWidth = 38;
    private const int StatusPanelLines = 11;
    private const int KeysPanelLines = 8;

    private static readonly int[] SpeedSteps = [1, 2, 3, 5, 10, 15, 20, 30, 50, 100, 200];

    private readonly Game _game;
    private readonly Theme _theme;
    private readonly KeyPump _keys;
    private readonly ScriptWatcher _watcher;
    private readonly ShopState _shop = new();

    private UiMode _mode;
    private UiMode _returnMode = UiMode.Farm;
    private ConceptCard? _card;
    private int _helpIndex;
    private int _scroll;
    private bool _quit;

    internal App(Game game)
    {
        _game = game ?? throw new ArgumentNullException(nameof(game));
        _theme = new Theme(game.Settings.Ascii);
        _keys = new KeyPump();
        _watcher = new ScriptWatcher(game.Paths.Scripts);
        _mode = game.StartedFresh ? UiMode.Welcome : UiMode.Farm;
    }

    /// <summary>Runs the display until the player quits.</summary>
    internal void Run()
    {
        _game.Start();
        _game.CompileScript();

        AnsiConsole.Live(BuildView())
            .AutoClear(false)
            .Overflow(VerticalOverflow.Ellipsis)
            .Cropping(VerticalOverflowCropping.Bottom)
            .Start(context =>
            {
                while (!_quit)
                {
                    DrainKeys();
                    ReactToFileChanges();
                    _game.MaybeAutosave();

                    context.UpdateTarget(BuildView());
                    context.Refresh();

                    Thread.Sleep(_game.Turbo ? 100 : 66);
                }
            });

        _game.StopScript();
        _game.SaveQuietly();
    }

    /// <summary>Asks the display to shut down cleanly, as Ctrl+C does.</summary>
    internal void RequestQuit() => _quit = true;

    /// <summary>Which view is open. For tests.</summary>
    internal UiMode Mode => _mode;

    /// <summary>Whether the player has asked to quit. For tests.</summary>
    internal bool QuitRequested => _quit;

    /// <summary>The concept card on screen, if any. For tests.</summary>
    internal ConceptCard? OpenCard => _mode is UiMode.Concept ? _card : null;

    /// <summary>Feeds one key press through the same handler the key thread uses. For tests.</summary>
    /// <param name="key">The key that was pressed.</param>
    internal void PressForTesting(ConsoleKeyInfo key) => Handle(key);

    /// <summary>Builds a single frame, for <c>--smoke</c>.</summary>
    internal IRenderable OneFrame() => BuildView();

    /// <summary>
    /// Builds one frame per view, so <c>--smoke</c> exercises every piece of layout code rather than
    /// only whichever view happened to be open.
    /// </summary>
    internal IReadOnlyList<IRenderable> SmokeFrames()
    {
        var frames = new List<IRenderable>();
        var was = _mode;

        foreach (var mode in (UiMode[])[UiMode.Welcome, UiMode.Farm, UiMode.Shop, UiMode.Help])
        {
            _mode = mode;
            _shop.ToggleDetails();
            frames.Add(BuildView());
            _shop.ToggleDetails();
            frames.Add(BuildView());
        }

        var cards = HelpView.UnlockedCards(_game);
        if (cards.Count > 0 && _game.Concepts.For(cards[0]) is { } card)
        {
            _card = card;
            _mode = UiMode.Concept;
            frames.Add(BuildView());
        }

        _mode = was;
        return frames;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _watcher.Dispose();
        _keys.Dispose();
    }

    // ----------------------------------------------------------------- keys

    private void DrainKeys()
    {
        while (_keys.TryDequeue(out var key))
        {
            Handle(key);
        }
    }

    private void Handle(ConsoleKeyInfo key)
    {
        switch (_mode)
        {
            case UiMode.Welcome:
                Open(UiMode.Farm);
                return;

            case UiMode.Shop:
                HandleShop(key);
                return;

            case UiMode.Help:
                HandleHelp(key);
                return;

            case UiMode.Concept:
                HandleConcept(key);
                return;

            default:
                HandleFarm(key);
                return;
        }
    }

    private void HandleFarm(ConsoleKeyInfo key)
    {
        switch (char.ToUpperInvariant(key.KeyChar))
        {
            case 'R':
                _game.RunScript();
                return;
            case 'X':
                _game.StopScript();
                _game.Log.Write(LogLevel.Info, "Stopped.");
                return;
            case 'A':
                _game.Settings.AutoRestart = !_game.Settings.AutoRestart;
                _game.Log.Write(
                    LogLevel.Info,
                    _game.Settings.AutoRestart
                        ? "Saving a script will restart it."
                        : "Saving a script will only compile it. Press R to run.");
                return;
            case 'U':
                Open(UiMode.Shop);
                return;
            case 'H':
                _helpIndex = 0;
                Open(UiMode.Help);
                return;
            case 'T':
                _game.Turbo = !_game.Turbo;
                return;
            case 'S':
                _game.SaveGame();
                return;
            case 'L':
                _game.LoadGame();
                return;
            case 'N':
                _game.NewWorld();
                return;
            case 'Q':
                _quit = true;
                return;
            default:
                break;
        }

        switch (key.KeyChar)
        {
            case '+' or '=':
                ChangeSpeed(1);
                return;
            case '-' or '_':
                ChangeSpeed(-1);
                return;
            default:
                return;
        }
    }

    private void HandleShop(ConsoleKeyInfo key)
    {
        var offers = ShopView.Visible(_game);

        switch (key.Key)
        {
            case ConsoleKey.UpArrow:
                _shop.Move(-1, offers.Count);
                return;
            case ConsoleKey.DownArrow:
                _shop.Move(1, offers.Count);
                return;
            case ConsoleKey.PageUp:
                _shop.Move(-5, offers.Count);
                return;
            case ConsoleKey.PageDown:
                _shop.Move(5, offers.Count);
                return;
            case ConsoleKey.Enter:
                Buy(offers);
                return;
            case ConsoleKey.Escape:
                Open(UiMode.Farm);
                return;
            default:
                break;
        }

        switch (char.ToUpperInvariant(key.KeyChar))
        {
            case '?':
                _shop.ToggleDetails();
                return;
            case 'U':
                Open(UiMode.Farm);
                return;
            default:
                return;
        }
    }

    private void HandleHelp(ConsoleKeyInfo key)
    {
        var cards = HelpView.UnlockedCards(_game);

        switch (key.Key)
        {
            case ConsoleKey.UpArrow:
                _helpIndex = Math.Max(0, _helpIndex - 1);
                _scroll = 0;
                return;
            case ConsoleKey.DownArrow:
                _helpIndex = Math.Min(Math.Max(0, cards.Count - 1), _helpIndex + 1);
                _scroll = 0;
                return;
            case ConsoleKey.PageDown:
                _scroll += 10;
                return;
            case ConsoleKey.PageUp:
                _scroll = Math.Max(0, _scroll - 10);
                return;
            case ConsoleKey.Enter when cards.Count > 0:
                Show(_game.Concepts.For(cards[Math.Clamp(_helpIndex, 0, cards.Count - 1)]), UiMode.Help);
                return;
            case ConsoleKey.Escape:
                Open(UiMode.Farm);
                return;
            default:
                break;
        }

        if (char.ToUpperInvariant(key.KeyChar) is 'H' or 'Q')
        {
            Open(UiMode.Farm);
        }
    }

    private void HandleConcept(ConsoleKeyInfo key)
    {
        switch (key.Key)
        {
            case ConsoleKey.DownArrow:
                _scroll++;
                return;
            case ConsoleKey.UpArrow:
                _scroll = Math.Max(0, _scroll - 1);
                return;
            case ConsoleKey.PageDown:
                _scroll += 10;
                return;
            case ConsoleKey.PageUp:
                _scroll = Math.Max(0, _scroll - 10);
                return;
            case ConsoleKey.Escape or ConsoleKey.Enter or ConsoleKey.Spacebar:
                Open(_returnMode);
                return;
            default:
                return;
        }
    }

    private void Open(UiMode mode)
    {
        _mode = mode;
        _scroll = 0;
    }

    private void Buy(IReadOnlyList<TechDefinition> offers)
    {
        if (offers.Count == 0)
        {
            return;
        }

        var definition = offers[Math.Clamp(_shop.Index, 0, offers.Count - 1)];
        if (!_game.Buy(definition.Tech))
        {
            return;
        }

        Show(_game.Concepts.For(definition.Tech), UiMode.Shop);
    }

    private void Show(ConceptCard? card, UiMode returnTo)
    {
        if (card is null)
        {
            return;
        }

        _card = card;
        _returnMode = returnTo;
        Open(UiMode.Concept);
    }

    private void ChangeSpeed(int direction)
    {
        var current = _game.Settings.TicksPerSecond;
        var index = Array.FindIndex(SpeedSteps, step => step >= current);
        if (index < 0)
        {
            index = SpeedSteps.Length - 1;
        }

        var next = Math.Clamp(index + direction, 0, SpeedSteps.Length - 1);
        _game.Settings.TicksPerSecond = SpeedSteps[next];

        if (_game.Turbo)
        {
            _game.Turbo = false;
        }
    }

    private void ReactToFileChanges()
    {
        if (!_watcher.TryConsumeChange())
        {
            return;
        }

        _game.Concepts.Reload();

        if (_game.Settings.AutoRestart)
        {
            _game.RunScript();
        }
        else
        {
            _game.CompileScript();
        }
    }

    // ---------------------------------------------------------------- views

    private IRenderable BuildView()
    {
        // A live display that throws mid-frame leaves the terminal in a mess and takes the game
        // with it. Draw the failure instead; the simulation is untouched either way.
        try
        {
            return BuildViewCore();
        }
        catch (Exception ex)
        {
            _game.Log.Write(LogLevel.Error, $"Could not draw the screen: {ex.Message}");

            return new Panel(new Markup(Markup.Escape($"{ex.GetType().Name}: {ex.Message}")))
                .Header("Drawing failed")
                .Border(BoxBorder.Ascii)
                .BorderColor(Color.Red);
        }
    }

    private IRenderable BuildViewCore()
    {
        var width = AnsiConsole.Profile.Width;
        var height = AnsiConsole.Profile.Height;

        if (width < MinimumWidth || height < MinimumHeight)
        {
            return TooSmall(width, height);
        }

        // The modal views own the whole window. They are longer than most terminals are tall, so
        // they scroll rather than being silently cropped.
        switch (_mode)
        {
            case UiMode.Welcome:
                return Modal("Welcome", WelcomeLines(), Color.Yellow, height, "press any key to start");

            case UiMode.Help:
                return Modal("Help", HelpView.Lines(_game, _helpIndex), Color.Aqua, height, "Esc closes");

            case UiMode.Concept when _card is not null:
                return Modal(
                    _card.Title,
                    HelpView.CardLines(_card, _theme, Math.Max(20, width - 4)),
                    Color.Yellow,
                    height,
                    "up and down to scroll, Esc to close");

            default:
                break;
        }

        var logLines = height >= 34 ? 8 : height >= 28 ? 5 : 3;
        var top = height - logLines - 2;

        return new Rows(TopRow(_game.Snapshot, top), LogView.Build(_game.Log, logLines, _theme));
    }

    private IRenderable TopRow(WorldSnapshot snapshot, int budget)
    {
        var items = 0;
        foreach (var item in Inventory.Items)
        {
            if (snapshot.Count(item) > 0)
            {
                items++;
            }
        }

        var inventoryLines = Math.Max(1, items) + 2;
        var side = new List<IRenderable>();

        if (_mode is UiMode.Shop)
        {
            var showInventory = budget >= inventoryLines + 14;
            side.Add(ShopView.Build(
                _game,
                _shop,
                _theme,
                budget - (showInventory ? inventoryLines : 0)));

            if (showInventory)
            {
                side.Add(SidePanels.Inventory(snapshot, _theme));
            }
        }
        else
        {
            side.Add(SidePanels.Inventory(snapshot, _theme));
            side.Add(SidePanels.Status(_game, snapshot, _theme));

            if (budget >= inventoryLines + StatusPanelLines + KeysPanelLines)
            {
                side.Add(SidePanels.Keys(_theme));
            }
        }

        var grid = new Grid().Expand();
        grid.AddColumn(new GridColumn());
        grid.AddColumn(new GridColumn().Width(SideColumnWidth));
        grid.AddRow(FarmView.Build(snapshot, _theme), new Rows(side));

        return grid;
    }

    /// <summary>A full-window panel showing a scrollable window onto a long list of lines.</summary>
    private IRenderable Modal(string header, IReadOnlyList<string> lines, Color colour, int height, string hint)
    {
        // A line wider than the panel wraps, so the window is measured in rendered rows rather than
        // in list entries: one long line of example code can be worth two or three of them.
        var inner = Math.Max(20, AnsiConsole.Profile.Width - 4);
        var reserved = RowCount(FooterFor(hint, lines.Count, lines.Count), inner);
        var budget = Math.Max(1, height - 2 - reserved);

        // The furthest useful scroll is the offset whose window still ends on the last line.
        var furthest = lines.Count;
        var tail = 0;

        for (var i = lines.Count - 1; i >= 0; i--)
        {
            tail += RowCount(lines[i], inner);
            if (tail > budget)
            {
                break;
            }

            furthest = i;
        }

        _scroll = Math.Clamp(_scroll, 0, Math.Max(0, furthest));

        var window = new List<string>();
        var used = 0;

        for (var i = _scroll; i < lines.Count; i++)
        {
            var cost = RowCount(lines[i], inner);
            if (used + cost > budget && window.Count > 0)
            {
                break;
            }

            window.Add(lines[i]);
            used += cost;
        }

        window.Add(furthest == 0
            ? $"[grey54]{Markup.Escape(hint)}[/]"
            : FooterFor(hint, _scroll + 1, lines.Count));

        return new Panel(new Markup(string.Join(Environment.NewLine, window)))
            .Header($"[bold]{Markup.Escape(header)}[/]")
            .Border(_theme.Border)
            .BorderColor(colour)
            .Expand();
    }

    private static string FooterFor(string hint, int line, int count) =>
        $"[grey54]{Markup.Escape(hint)}  -  line {line} of {count}[/]";

    private static int RowCount(string line, int width) =>
        Math.Max(1, ((Markup.Remove(line).Length + width) - 1) / width);

    private IReadOnlyList<string> WelcomeLines() =>
    [
        "[bold underline white]The Farmer Was Refactored[/]",
        string.Empty,
        "  A drone works this farm. You write the C# that tells it what to do.",
        string.Empty,
        $"  1. Open [aqua]{Markup.Escape(Path.Combine(_game.Paths.Scripts, "Main.cs"))}[/] in your editor.",
        "  2. Change it and save. The game recompiles and reruns it straight away.",
        "  3. Harvesting pays items. Press [bold]U[/] to spend them on unlocks.",
        "  4. Each unlock gives you more farm, or more C#, or both - with a short card",
        "     explaining the idea and one idiomatic way to use it.",
        string.Empty,
        "  Actions cost time; senses are free. The farm grows whether you are watching or not.",
        "  Harvesting something unripe destroys it - which is why Senses is worth buying.",
    ];

    private IRenderable TooSmall(int width, int height) =>
        new Panel(new Markup(
            $"""
             This terminal is [red]{width}x{height}[/].
             The farm needs at least [green]{MinimumWidth}x{MinimumHeight}[/].

             Make the window bigger and the game will carry on drawing.
             [grey54]Windows Terminal handles this better than the legacy console host.[/]
             """))
            .Header("Too small")
            .Border(_theme.Border)
            .BorderColor(Color.Red);
}
