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
    /// <summary>
    /// Renders lines of Markdown as Spectre markup. Prose is reflowed to the width on offer, since
    /// the source files are wrapped for reading in an editor rather than for this terminal; code and
    /// headings are left exactly as they were written.
    /// </summary>
    /// <param name="lines">The Markdown source.</param>
    /// <param name="ascii">Whether to keep to plain ASCII bullets.</param>
    /// <param name="width">How many columns the text may use.</param>
    internal static string Render(IEnumerable<string> lines, bool ascii, int width)
    {
        ArgumentNullException.ThrowIfNull(lines);

        var columns = Math.Max(24, width);
        var output = new List<string>();
        var paragraph = new List<string>();
        var inCode = false;

        void Flush()
        {
            if (paragraph.Count == 0)
            {
                return;
            }

            output.AddRange(
                Wrap(string.Join(' ', paragraph), columns, string.Empty, string.Empty)
                    .Select(text => RenderText(text, ascii)));

            paragraph.Clear();
        }

        foreach (var line in lines)
        {
            if (line.TrimStart().StartsWith("```", StringComparison.Ordinal))
            {
                Flush();
                inCode = !inCode;
                continue;
            }

            if (inCode)
            {
                output.Add(RenderCode(line));
                continue;
            }

            if (line.Length == 0 || line.StartsWith('#'))
            {
                Flush();
                output.Add(line.Length == 0 ? string.Empty : RenderText(line, ascii));
                continue;
            }

            if (line.StartsWith("- ", StringComparison.Ordinal))
            {
                Flush();
                var bullet = ascii ? "*" : "•";
                output.AddRange(
                    Wrap(line[2..], columns, $"  {bullet} ", "    ")
                        .Select(text => RenderText(text, ascii)));

                continue;
            }

            paragraph.Add(line.Trim());
        }

        Flush();

        return string.Join(Environment.NewLine, output).TrimEnd();
    }

    /// <summary>
    /// Breaks one paragraph over as many lines as it needs, hanging the continuations. Bold, inline
    /// code and links count as single words, so a break never lands inside one and leaves its
    /// punctuation on show.
    /// </summary>
    private static IEnumerable<string> Wrap(string text, int width, string first, string rest)
    {
        var line = new StringBuilder(first);
        var empty = true;

        foreach (Match match in WordPattern().Matches(text))
        {
            if (!empty && line.Length + 1 + match.Length > width)
            {
                yield return line.ToString();
                line.Clear().Append(rest);
                empty = true;
            }

            if (!empty)
            {
                line.Append(' ');
            }

            line.Append(match.Value);
            empty = false;
        }

        if (!empty)
        {
            yield return line.ToString();
        }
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

    [GeneratedRegex(@"\[[^\]]+\]\([^)]+\)|\*\*[^*]+\*\*|`[^`]+`|\S+")]
    private static partial Regex WordPattern();

    [GeneratedRegex(@"\*\*([^*]+)\*\*")]
    private static partial Regex BoldPattern();

    [GeneratedRegex("`([^`]+)`")]
    private static partial Regex CodePattern();
}
