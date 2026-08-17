using System.Diagnostics;
using FarmSharp.Engine.Concepts;
using FarmSharp.Engine.Logging;
using FarmSharp.Engine.Saves;
using FarmSharp.Engine.Scripting;
using FarmSharp.Engine.Simulation;
using FarmSharp.Engine.State;
using FarmSharp.Engine.Techs;
using FarmSharp.Sdk;
using FarmSharp.Sdk.Runtime;

namespace FarmSharp.Engine;

/// <summary>
/// The game, as a renderer sees it: a snapshot to draw, a log to show, a handful of commands, and
/// no way to touch the world directly.
/// </summary>
public sealed class Game : ITechShop, IDisposable
{
    private static readonly TimeSpan AutosaveInterval = TimeSpan.FromSeconds(30);

    private readonly GameOptions _options;
    private readonly GameState _state;
    private readonly Simulation.Simulation _simulation;
    private readonly ScriptCompiler _compiler = new();
    private readonly ScriptHost _host;
    private readonly SaveStore _saves;
    private readonly FarmRuntimeDispatcher _dispatcher = new();
    private readonly Stopwatch _sinceAutosave = Stopwatch.StartNew();

    private CancellationTokenSource? _cancellation;
    private volatile bool _scriptRunning;
    private volatile CompileOutcome? _lastCompile;
    private volatile bool _slotUnreadable;

    /// <summary>Creates and prepares a game, loading the slot unless told otherwise.</summary>
    /// <param name="options">How to start.</param>
    public Game(GameOptions options)
    {
        _options = options ?? throw new ArgumentNullException(nameof(options));

        Paths = GamePaths.Discover(options.ScriptsPath);
        Log = new GameLog();
        Concepts = new ConceptLibrary(Paths.Docs);

        _saves = new SaveStore(options.SavesPath ?? Paths.Saves);
        _state = new GameState(options.Seed == 0 ? (ulong)DateTime.UtcNow.Ticks : options.Seed);

        if (!options.NewGame && options.LoadOnStart && _saves.Exists(options.Slot))
        {
            StartedFresh = !LoadInto(_state, options.Slot);
        }

        if (options.FreePlay)
        {
            _state.Techs.FreePlay = true;
        }

        if (options.Dev)
        {
            GrantDevResources();
        }

        if (options.Ascii)
        {
            _state.Settings.Ascii = true;
        }

        if (options.TicksPerSecond is { } tps)
        {
            _state.Settings.TicksPerSecond = tps;
        }

        _state.World.Resize(_state.IntendedSize);

        _simulation = new Simulation.Simulation(_state, Log) { Mode = options.Mode };
        _host = new ScriptHost(Log, Paths.Scripts);

        FarmRuntimeBinding.Bind(_dispatcher);
    }

    /// <summary>Where the repository's folders are.</summary>
    public GamePaths Paths { get; }

    /// <summary>The log panel's contents.</summary>
    public GameLog Log { get; }

    /// <summary>The concept cards.</summary>
    public ConceptLibrary Concepts { get; }

    /// <summary>The latest published state of the world.</summary>
    public WorldSnapshot Snapshot => _simulation.Snapshot;

    /// <summary>Preferences. Safe to change from the renderer.</summary>
    public GameSettings Settings => _state.Settings;

    /// <summary>Which slot is in use.</summary>
    public int Slot => _options.Slot;

    /// <summary>Whether this session began without a saved game to load.</summary>
    public bool StartedFresh { get; private set; } = true;

    /// <summary>
    /// Whether the slot holds a file this build could not read. While this is true nothing writes
    /// to it automatically, so a save the game cannot understand is never destroyed by a save the
    /// game can.
    /// </summary>
    public bool SlotUnreadable => _slotUnreadable;

    /// <summary>Whether the gate is switched off.</summary>
    public bool FreePlay => _state.Techs.FreePlay;

    /// <summary>Whether a script is executing.</summary>
    public bool IsScriptRunning => _scriptRunning;

    /// <summary>The result of the most recent compile, or <see langword="null"/> if there has not been one.</summary>
    public CompileOutcome? LastCompile => _lastCompile;

    /// <summary>Whether the simulation is running flat out.</summary>
    public bool Turbo
    {
        get => _simulation.Turbo;
        set => _simulation.Turbo = value;
    }

    /// <summary>Lifetime and current-run totals. Read only; the simulation owns it.</summary>
    public GameStats Stats => _state.Stats;

    /// <summary>
    /// Runs work against the game state on the simulation thread. For tests, which need to set a
    /// world up without going through a script.
    /// </summary>
    /// <param name="work">What to do.</param>
    internal void Invoke(Action<GameState> work)
    {
        ArgumentNullException.ThrowIfNull(work);
        _simulation.Invoke(() => work(_state));
    }

    /// <summary>
    /// Advances the world by a number of ticks without a script running. For tests, which need a
    /// crop to reach a known state before the drone touches it.
    /// </summary>
    /// <param name="ticks">How many ticks to advance.</param>
    internal void TickForTesting(int ticks) =>
        _simulation.Invoke(() =>
        {
            for (var tick = 0; tick < ticks; tick++)
            {
                _simulation.TickOnceForTesting();
            }
        });

    /// <summary>Starts the simulation thread.</summary>
    public void Start()
    {
        _simulation.Start();

        if (!Directory.Exists(Paths.Scripts))
        {
            Log.Write(LogLevel.Warning, $"There is no scripts folder at {Paths.Scripts}.");
            Log.Write(LogLevel.Warning, "Create it, or point at another one with --scripts <path>.");
            return;
        }

        Log.Write(LogLevel.Info, "Edit player/Scripts/Main.cs in your editor and save; the game reloads it.");
        Log.Write(LogLevel.Info, "Press H for help, U for the shop, R to run, X to stop.");
    }

    // ------------------------------------------------------------- scripting

    /// <summary>Reads the player's files, compiles them, and runs them if they compiled.</summary>
    public void RunScript() => CompileAndMaybeRun(run: true);

    /// <summary>Reads the player's files and compiles them without running.</summary>
    public void CompileScript() => CompileAndMaybeRun(run: false);

    /// <summary>Stops whatever is running.</summary>
    public void StopScript()
    {
        // The host owns the token source once it has been handed over: it cancels it and disposes
        // it, so nothing here may touch it again.
        _host.Stop();
        _cancellation = null;
        _dispatcher.SetPrimary(null);
        _scriptRunning = false;
        _simulation.Invoke(() =>
        {
            _simulation.ClearDroneWork();
            _state.Stats.EndRun();
        });
    }

    private void CompileAndMaybeRun(bool run)
    {
        StopScript();

        var files = ReadScriptFiles();
        if (files.Count == 0)
        {
            Log.Write(LogLevel.Warning, $"No .cs files found in {Paths.Scripts}.");
        }

        var compiled = _compiler.Compile(files, _state.Techs);
        _lastCompile = compiled;
        ReportCompile(compiled);

        if (!compiled.Success || !run)
        {
            return;
        }

        var cancellation = new CancellationTokenSource();
        _cancellation = cancellation;

        var runtime = new DroneRuntime(_simulation, _state.Drones[0], Log, this, cancellation.Token);
        _dispatcher.SetPrimary(runtime);

        _simulation.Invoke(() => _state.Stats.BeginRun(_state.World.Tick));
        _scriptRunning = true;

        _host.Start(
            compiled,
            cancellation,
            () => DroneContext.Current = runtime,
            failure => OnScriptFinished(cancellation, failure));
    }

    private void OnScriptFinished(CancellationTokenSource owner, Exception? failure)
    {
        // Belt and braces alongside the host's own check: a callback from a run that has already
        // been replaced must not clear the current run's work.
        if (!ReferenceEquals(_cancellation, owner))
        {
            return;
        }

        _scriptRunning = false;

        try
        {
            _simulation.Invoke(() =>
            {
                _simulation.ClearDroneWork();
                _state.Stats.EndRun();
            });
        }
        catch (TimeoutException)
        {
            // The simulation is shutting down; nothing useful to do here.
        }

        if (failure is null)
        {
            Log.Write(LogLevel.Info, "Script finished. Press R to run it again.");
        }
    }

    private void ReportCompile(CompileOutcome compiled)
    {
        foreach (var diagnostic in compiled.Gate)
        {
            Log.Write(LogLevel.Error, diagnostic.ToString());
        }

        foreach (var error in compiled.Errors)
        {
            Log.Write(LogLevel.Error, error);
        }

        foreach (var warning in compiled.Warnings)
        {
            Log.Write(LogLevel.Warning, warning);
        }

        if (compiled.Success)
        {
            Log.Write(LogLevel.Success, $"Compiled {ScriptFile.EntryFileName}.");
        }
    }

    /// <summary>Reads every <c>.cs</c> file the player has, entry point first.</summary>
    public IReadOnlyList<ScriptFile> ReadScriptFiles()
    {
        if (!Directory.Exists(Paths.Scripts))
        {
            return [];
        }

        var files = new List<ScriptFile>();

        foreach (var path in Directory.EnumerateFiles(Paths.Scripts, "*.cs", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(Paths.Scripts, path);
            if (relative.StartsWith("bin", StringComparison.OrdinalIgnoreCase)
                || relative.StartsWith("obj", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (TryReadWithRetries(path, out var text))
            {
                files.Add(new ScriptFile(path, Path.GetFileName(path), text));
            }
        }

        return
        [
            .. files
                .OrderByDescending(static f => f.IsEntryPoint)
                .ThenBy(static f => f.Name, StringComparer.OrdinalIgnoreCase),
        ];
    }

    /// <summary>
    /// Editors hold a brief lock while they save. Rather than telling the player their file has
    /// vanished, wait a moment and ask again.
    /// </summary>
    private bool TryReadWithRetries(string path, out string text)
    {
        for (var attempt = 0; attempt < 3; attempt++)
        {
            try
            {
                text = File.ReadAllText(path);
                return true;
            }
            catch (IOException) when (attempt < 2)
            {
                Thread.Sleep(40);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                Log.Write(LogLevel.Error, $"Could not read {Path.GetFileName(path)}: {ex.Message}");
                break;
            }
        }

        text = string.Empty;
        return false;
    }

    // ------------------------------------------------------------- the shop

    /// <inheritdoc />
    public bool Buy(Tech tech) => _simulation.Invoke(() => BuyOnSimulationThread(tech));

    /// <inheritdoc />
    public bool CanBuy(Tech tech) => _simulation.Invoke(() =>
    {
        var definition = TechCatalogue.Find(tech);
        if (definition is null)
        {
            return false;
        }

        var level = _state.Techs[tech];
        return level < definition.MaxLevel
            && _state.Techs.PrerequisitesMet(definition)
            && _state.Inventory.CanAfford(definition.CostAt(level));
    });

    /// <inheritdoc />
    public IReadOnlyDictionary<Item, int> CostOf(Tech tech)
    {
        var definition = TechCatalogue.Find(tech);
        if (definition is null)
        {
            return new Dictionary<Item, int>();
        }

        var cost = definition.CostAt(_simulation.Snapshot.Level(tech));
        return cost.ToDictionary(static line => line.Item, static line => line.Amount);
    }

    /// <inheritdoc />
    public int LevelOf(Tech tech) => _simulation.Snapshot.Level(tech);

    /// <summary>What the next level of an unlock costs, in engine terms.</summary>
    /// <param name="definition">The unlock to price.</param>
    public IReadOnlyList<ItemAmount> NextCost(TechDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);
        return definition.CostAt(_simulation.Snapshot.Level(definition.Tech));
    }

    /// <summary>Whether an unlock should appear in the shop at all.</summary>
    /// <param name="definition">The unlock to test.</param>
    public bool IsVisible(TechDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);
        var snapshot = _simulation.Snapshot;

        foreach (var required in definition.Requires)
        {
            if (snapshot.Level(required) == 0)
            {
                return false;
            }
        }

        return true;
    }

    private bool BuyOnSimulationThread(Tech tech)
    {
        var definition = TechCatalogue.Find(tech);
        if (definition is null)
        {
            Log.Write(LogLevel.Warning, $"{TechCatalogue.DisplayName(tech)} is not in the game yet.");
            return false;
        }

        var level = _state.Techs[tech];
        if (level >= definition.MaxLevel)
        {
            Log.Write(LogLevel.Warning, $"{definition.Name} cannot be bought again.");
            return false;
        }

        if (!_state.Techs.PrerequisitesMet(definition))
        {
            Log.Write(LogLevel.Warning, $"{definition.Name} needs something else first.");
            return false;
        }

        if (!_state.Inventory.TrySpend(definition.CostAt(level)))
        {
            Log.Write(LogLevel.Warning, $"Not enough to buy {definition.Name}.");
            return false;
        }

        _state.Techs.Grant(tech);
        _state.Stats.Purchases++;
        ApplyGrant(tech);

        var newLevel = _state.Techs[tech];
        Log.Write(
            LogLevel.Success,
            definition.Repeatable
                ? $"Unlocked {definition.Name}, level {newLevel}."
                : $"Unlocked {definition.Name}.");

        return true;
    }

    private void ApplyGrant(Tech tech)
    {
        if (tech is Tech.Expand)
        {
            _state.World.Resize(_state.IntendedSize);
        }
    }

    // ---------------------------------------------------------------- saves

    /// <summary>
    /// Writes the current game to its slot, at the player's explicit request. If the slot holds a
    /// file this build could not read, that file is moved aside first rather than overwritten.
    /// </summary>
    public void SaveGame()
    {
        if (_slotUnreadable)
        {
            try
            {
                var kept = _saves.SetAside(_options.Slot);
                if (kept is not null)
                {
                    Log.Write(LogLevel.Warning, $"The unreadable save was kept as {Path.GetFileName(kept)}.");
                }

                _slotUnreadable = false;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                Log.Write(LogLevel.Error, $"Could not set the unreadable save aside: {ex.Message}");
                return;
            }
        }

        if (Write())
        {
            Log.Write(LogLevel.Info, $"Saved to slot {_options.Slot}.");
        }
    }

    /// <summary>Reloads the slot from disk, discarding anything unsaved.</summary>
    public void LoadGame()
    {
        StopScript();
        _simulation.Invoke(() => LoadInto(_state, _options.Slot));
        _sinceAutosave.Restart();
    }

    /// <summary>Saves if it has been long enough since the last one.</summary>
    public void MaybeAutosave()
    {
        if (!_options.Autosave || _sinceAutosave.Elapsed < AutosaveInterval)
        {
            return;
        }

        SaveQuietly();
    }

    /// <summary>
    /// Saves without saying so, as autosave and quitting do. Refuses while the slot holds something
    /// this build could not read: the player's file is worth more than this session.
    /// </summary>
    public void SaveQuietly()
    {
        _sinceAutosave.Restart();

        if (_slotUnreadable)
        {
            Log.Write(
                LogLevel.Warning,
                $"Slot {_options.Slot} was not readable, so it has been left alone. Press S to keep a copy and save over it.");
            return;
        }

        Write();
    }

    private bool Write()
    {
        try
        {
            _simulation.Invoke(() => _saves.Save(_options.Slot, SaveMapper.ToSave(_state)));
            _sinceAutosave.Restart();
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Log.Write(LogLevel.Error, $"Could not save: {ex.Message}");
            return false;
        }
    }

    /// <summary>Starts a fresh farm, keeping unlocks, inventory and statistics.</summary>
    public void NewWorld()
    {
        StopScript();
        _simulation.Invoke(() =>
        {
            _state.NewWorld();
            Log.Write(LogLevel.Info, "A fresh farm. Your unlocks and inventory are untouched.");
        });
    }

    private bool LoadInto(GameState state, int slot)
    {
        if (!_saves.TryLoad(slot, out var model, out var error, out var migratedFrom))
        {
            RefuseToTouch(slot, error ?? $"Could not load slot {slot}.");
            return false;
        }

        try
        {
            SaveMapper.FromSave(state, model!);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException and not StackOverflowException)
        {
            RefuseToTouch(slot, $"Slot {slot} could not be restored: {ex.Message}");
            return false;
        }

        _slotUnreadable = false;

        if (migratedFrom < SaveFormat.Current)
        {
            Log.Write(
                LogLevel.Info,
                $"Save migrated from version {migratedFrom} to {SaveFormat.Current}.");
        }

        Log.Write(LogLevel.Info, $"Loaded slot {slot}.");
        return true;
    }

    private void RefuseToTouch(int slot, string reason)
    {
        _slotUnreadable = true;
        Log.Write(LogLevel.Error, reason);
        Log.Write(
            LogLevel.Warning,
            $"Slot {slot} will not be written to, so nothing is lost. Play on with --slot <n>, or press S to keep a copy and start over here.");
    }

    private void GrantDevResources()
    {
        // Only the currencies the game actually uses yet, so the inventory panel stays readable.
        foreach (var item in (Item[])[Item.Hay, Item.Wood, Item.Carrot, Item.Water])
        {
            _state.Inventory.Add(item, 10_000);
        }

        _state.Techs.GrantEverythingForSale();
        _state.World.Resize(_state.IntendedSize);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        StopScript();
        _host.Dispose();
        _simulation.Dispose();
    }
}
