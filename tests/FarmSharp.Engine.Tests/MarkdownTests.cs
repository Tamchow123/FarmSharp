using FarmSharp.Console.Ui;
using Xunit;

namespace FarmSharp.Engine.Tests;

/// <summary>
/// Concept cards are written wrapped for an editor, so the renderer reflows their prose to whatever
/// the terminal is offering. Code must survive that untouched, or the examples stop being examples.
/// </summary>
public class MarkdownTests
{
    [Fact]
    public void Prose_is_reflowed_to_the_width_on_offer()
    {
        string[] source =
        [
            "A conditional runs a block only when a boolean expression is true, which is the",
            "whole of it.",
        ];

        var lines = MarkdownView.Render(source, ascii: true, width: 40).Split(Environment.NewLine);

        Assert.True(lines.Length > 1);
        Assert.All(lines, line => Assert.True(line.Length <= 40, line));
        Assert.DoesNotContain(lines, string.IsNullOrWhiteSpace);
    }

    [Fact]
    public void Code_keeps_its_own_line_breaks_and_its_indentation()
    {
        string[] source = ["```csharp", "if (CanHarvest())", "{", "    Harvest();", "}", "```"];

        var lines = MarkdownView.Render(source, ascii: true, width: 30).Split(Environment.NewLine);

        Assert.Equal(4, lines.Length);
        Assert.Contains("    Harvest();", lines[2], StringComparison.Ordinal);
    }

    [Fact]
    public void A_line_break_never_lands_inside_bold_or_inline_code()
    {
        string[] source = ["Watering costs two ticks and **the tank runs dry**, so `Water(); Move(d);` twice is waste."];

        var rendered = MarkdownView.Render(source, ascii: true, width: 30);

        Assert.DoesNotContain("**", rendered, StringComparison.Ordinal);
        Assert.DoesNotContain("`", rendered, StringComparison.Ordinal);
        Assert.Contains("[bold]the tank runs dry[/]", rendered, StringComparison.Ordinal);
        Assert.Contains("[aqua]Water(); Move(d);[/]", rendered, StringComparison.Ordinal);
    }

    [Fact]
    public void A_bullet_hangs_its_continuation_under_the_text_rather_than_the_marker()
    {
        string[] source = ["- Harvest pays out only when the tile is ripe, and grass regrows next tick."];

        var lines = MarkdownView.Render(source, ascii: true, width: 34).Split(Environment.NewLine);

        Assert.True(lines.Length > 1);
        Assert.StartsWith("  * ", lines[0], StringComparison.Ordinal);
        Assert.StartsWith("    ", lines[1], StringComparison.Ordinal);
        Assert.DoesNotContain("*", lines[1], StringComparison.Ordinal);
    }

    [Fact]
    public void Headings_and_blank_lines_survive_the_reflow()
    {
        string[] source = ["## The shape of it", string.Empty, "One short paragraph."];

        var lines = MarkdownView.Render(source, ascii: true, width: 60).Split(Environment.NewLine);

        Assert.Equal(3, lines.Length);
        Assert.Contains("The shape of it", lines[0], StringComparison.Ordinal);
        Assert.Equal(string.Empty, lines[1]);
    }
}
