using System.Text;
using System.Text.RegularExpressions;
using Spectre.Console;

namespace FarmSharp.Console.Ui;

/// <summary>
/// Just enough Markdown to make a concept card read well in a terminal: headings, fenced code,
/// bullets, inline code, bold, and links flattened to "text (url)".
/// </summary>
internal static partial class MarkdownView
{
    /// <summary>Renders lines of Markdown as Spectre markup, one line per input line.</summary>
    /// <param name="lines">The Markdown source.</param>
    /// <param name="ascii">Whether to keep to plain ASCII bullets.</param>
    internal static string Render(IEnumerable<string> lines, bool ascii)
    {
        ArgumentNullException.ThrowIfNull(lines);

        var output = new StringBuilder();
        var inCode = false;

        foreach (var line in lines)
        {
            if (line.TrimStart().StartsWith("```", StringComparison.Ordinal))
            {
                inCode = !inCode;
                continue;
            }

            output.AppendLine(inCode ? RenderCode(line) : RenderText(line, ascii));
        }

        return output.ToString().TrimEnd();
    }

    private static string RenderCode(string line) => $"[#9cdcfe on #16181d]  {Markup.Escape(line.PadRight(2))}[/]";

    private static string RenderText(string line, bool ascii)
    {
        if (line.StartsWith("### ", StringComparison.Ordinal))
        {
            return $"[bold #ffd54f]{Markup.Escape(line[4..])}[/]";
        }

        if (line.StartsWith("## ", StringComparison.Ordinal))
        {
            return $"[bold underline #ffd54f]{Markup.Escape(line[3..])}[/]";
        }

        if (line.StartsWith("# ", StringComparison.Ordinal))
        {
            return $"[bold underline white]{Markup.Escape(line[2..])}[/]";
        }

        var bullet = ascii ? "*" : "•";
        var text = line;

        if (text.StartsWith("- ", StringComparison.Ordinal))
        {
            text = $"  {bullet} {text[2..]}";
        }

        text = LinkPattern().Replace(text, "$1 ($2)");
        text = Markup.Escape(text);
        text = BoldPattern().Replace(text, "[bold]$1[/]");
        text = CodePattern().Replace(text, "[aqua]$1[/]");

        return text;
    }

    [GeneratedRegex(@"\[([^\]]+)\]\(([^)]+)\)")]
    private static partial Regex LinkPattern();

    [GeneratedRegex(@"\*\*([^*]+)\*\*")]
    private static partial Regex BoldPattern();

    [GeneratedRegex("`([^`]+)`")]
    private static partial Regex CodePattern();
}
