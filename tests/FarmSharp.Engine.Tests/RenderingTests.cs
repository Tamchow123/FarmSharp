using System.Text;
using FarmSharp.Console;
using FarmSharp.Engine;
using FarmSharp.Engine.Simulation;
using Spectre.Console;
using Xunit;

namespace FarmSharp.Engine.Tests;

/// <summary>
/// The renderer is a pure function of a snapshot, so it can be exercised without a terminal. This
/// is the <c>--smoke</c> path: every view is built at a couple of sizes and must not throw.
/// </summary>
public class RenderingTests : IDisposable
{
    private readonly IAnsiConsole _original = AnsiConsole.Console;
    private readonly string _directory =
        Path.Combine(Path.GetTempPath(), "farmsharp-render", Guid.NewGuid().ToString("N"));

    [Theory]
    [InlineData(120, 40)]
    [InlineData(100, 34)]
    [InlineData(84, 26)]
    [InlineData(60, 20)]
    public void Every_view_renders_without_throwing(int width, int height)
    {
        var output = Render(width, height, dev: true);

        Assert.False(string.IsNullOrWhiteSpace(output));
    }

    [Fact]
    public void The_farm_grid_shows_the_drone_the_axes_and_the_legend()
    {
        var output = Render(120, 40, dev: false);

        Assert.Contains("@", output, StringComparison.Ordinal);
        Assert.Contains("drone", output, StringComparison.Ordinal);
        Assert.Contains("Inventory", output, StringComparison.Ordinal);
        Assert.Contains("Status", output, StringComparison.Ordinal);
        Assert.Contains("Log", output, StringComparison.Ordinal);
    }

    [Fact]
    public void A_terminal_that_is_too_small_says_so_instead_of_corrupting_the_layout()
    {
        var output = Render(50, 12, dev: false);

        Assert.Contains("Too small", output, StringComparison.Ordinal);
    }

    public void Dispose()
    {
        AnsiConsole.Console = _original;

        try
        {
            if (Directory.Exists(_directory))
            {
                Directory.Delete(_directory, recursive: true);
            }
        }
        catch (IOException)
        {
            // Not worth failing a test over.
        }

        GC.SuppressFinalize(this);
    }

    private string Render(int width, int height, bool dev)
    {
        var buffer = new StringBuilder();
        var writer = new StringWriter(buffer);

        var console = AnsiConsole.Create(new AnsiConsoleSettings
        {
            Ansi = AnsiSupport.No,
            ColorSystem = ColorSystemSupport.NoColors,
            Interactive = InteractionSupport.No,
            Out = new AnsiConsoleOutput(writer),
        });

        console.Profile.Width = width;
        console.Profile.Height = height;
        AnsiConsole.Console = console;

        using var game = new Game(new GameOptions
        {
            NewGame = true,
            Dev = dev,
            Seed = 11,
            SavesPath = _directory,
            Mode = SimulationMode.Lockstep,
            LoadOnStart = false,
            Autosave = false,
        });

        using var app = new App(game);

        foreach (var frame in app.SmokeFrames())
        {
            console.Write(frame);
        }

        return buffer.ToString();
    }
}
