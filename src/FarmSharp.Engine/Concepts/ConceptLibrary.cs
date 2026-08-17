using FarmSharp.Engine.Techs;
using FarmSharp.Sdk;

namespace FarmSharp.Engine.Concepts;

/// <summary>A short lesson shown when an unlock is bought, and browsable afterwards.</summary>
/// <param name="Tech">The unlock it belongs to.</param>
/// <param name="Title">Its heading.</param>
/// <param name="Body">Its lines, as written in the Markdown file minus the heading.</param>
public sealed record ConceptCard(Tech Tech, string Title, IReadOnlyList<string> Body);

/// <summary>
/// Loads concept cards from <c>docs/concepts</c> at runtime, so they can be edited and reread
/// without rebuilding the game.
/// </summary>
public sealed class ConceptLibrary
{
    private readonly string _docsDirectory;
    private readonly Dictionary<Tech, ConceptCard> _cache = [];
    private readonly Lock _gate = new();

    private IReadOnlyList<Tech>? _available;

    /// <summary>Creates a library over a docs folder.</summary>
    /// <param name="docsDirectory">The folder holding <c>concepts/</c>.</param>
    public ConceptLibrary(string docsDirectory) =>
        _docsDirectory = docsDirectory ?? throw new ArgumentNullException(nameof(docsDirectory));

    /// <summary>
    /// Every unlock that has a card, in shop order. Cached: this is read every frame while the help
    /// view is open, and hitting the file system fifteen times a second for it would be silly.
    /// </summary>
    public IReadOnlyList<Tech> Available
    {
        get
        {
            lock (_gate)
            {
                return _available ??=
                [
                    .. TechCatalogue.All
                        .Where(d => d.ConceptCard is not null
                            && File.Exists(Path.Combine(_docsDirectory, d.ConceptCard)))
                        .Select(static d => d.Tech),
                ];
            }
        }
    }

    /// <summary>The card for an unlock, or <see langword="null"/> when there is not one.</summary>
    /// <param name="tech">The unlock to look up.</param>
    public ConceptCard? For(Tech tech)
    {
        lock (_gate)
        {
            if (_cache.TryGetValue(tech, out var cached))
            {
                return cached;
            }
        }

        var definition = TechCatalogue.Find(tech);
        if (definition?.ConceptCard is null)
        {
            return null;
        }

        var path = Path.Combine(_docsDirectory, definition.ConceptCard);
        if (!File.Exists(path))
        {
            return null;
        }

        ConceptCard card;
        try
        {
            card = Parse(tech, definition.Name, File.ReadAllLines(path));
        }
        catch (IOException)
        {
            return null;
        }

        lock (_gate)
        {
            _cache[tech] = card;
        }

        return card;
    }

    /// <summary>Forgets everything, so edited cards are picked up.</summary>
    public void Reload()
    {
        lock (_gate)
        {
            _cache.Clear();
            _available = null;
        }
    }

    private static ConceptCard Parse(Tech tech, string fallbackTitle, string[] lines)
    {
        var title = fallbackTitle;
        var body = new List<string>(lines.Length);
        var seenHeading = false;

        foreach (var line in lines)
        {
            if (!seenHeading && line.StartsWith("# ", StringComparison.Ordinal))
            {
                title = line[2..].Trim();
                seenHeading = true;
                continue;
            }

            body.Add(line);
        }

        while (body.Count > 0 && string.IsNullOrWhiteSpace(body[0]))
        {
            body.RemoveAt(0);
        }

        while (body.Count > 0 && string.IsNullOrWhiteSpace(body[^1]))
        {
            body.RemoveAt(body.Count - 1);
        }

        return new ConceptCard(tech, title, body);
    }
}
