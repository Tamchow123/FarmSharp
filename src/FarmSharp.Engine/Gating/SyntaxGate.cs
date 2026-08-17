using FarmSharp.Engine.State;
using FarmSharp.Engine.Techs;
using FarmSharp.Sdk;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace FarmSharp.Engine.Gating;

/// <summary>
/// Reads the player's code before it is compiled and reports anything they have not unlocked yet,
/// naming the unlock and its price.
/// </summary>
/// <remarks>
/// Deliberately permissive. Syntax that is not in <see cref="SyntaxTechMap"/> is allowed, and any
/// symbol the compiler could not resolve is ignored, so the gate never blocks code the player is
/// entitled to write. <c>--free-play</c> turns it off entirely.
/// </remarks>
public sealed class SyntaxGate
{
    /// <summary>At most this many complaints, so the log stays readable.</summary>
    public const int MaxDiagnostics = 6;

    private static readonly Dictionary<string, Tech> CollectionTypes = new(StringComparer.Ordinal)
    {
        ["System.Collections.Generic.List<T>"] = Tech.Collections,
        ["System.Collections.Generic.Dictionary<TKey, TValue>"] = Tech.KeyedCollections,
        ["System.Collections.Generic.HashSet<T>"] = Tech.KeyedCollections,
        ["System.Collections.Generic.Queue<T>"] = Tech.KeyedCollections,
        ["System.Collections.Generic.Stack<T>"] = Tech.KeyedCollections,
        ["System.Collections.Generic.KeyValuePair<TKey, TValue>"] = Tech.KeyedCollections,
        ["System.Collections.Generic.SortedDictionary<TKey, TValue>"] = Tech.KeyedCollections,
        ["System.Collections.Generic.SortedSet<T>"] = Tech.KeyedCollections,
        ["System.Collections.Concurrent.ConcurrentDictionary<TKey, TValue>"] = Tech.DroneBay,
        ["System.Func<TResult>"] = Tech.LambdasAndLinq,
        ["System.Action"] = Tech.LambdasAndLinq,
    };

    /// <summary>
    /// Checks the player's syntax trees against what they own.
    /// </summary>
    /// <param name="compilation">A compilation over those trees, for symbol resolution.</param>
    /// <param name="trees">The player's trees only - not the injected global usings.</param>
    /// <param name="techs">What the player owns.</param>
    /// <returns>At most <see cref="MaxDiagnostics"/> complaints, earliest first.</returns>
    public IReadOnlyList<GateDiagnostic> Check(
        Compilation compilation,
        IReadOnlyList<SyntaxTree> trees,
        TechState techs)
    {
        ArgumentNullException.ThrowIfNull(compilation);
        ArgumentNullException.ThrowIfNull(trees);
        ArgumentNullException.ThrowIfNull(techs);

        if (techs.FreePlay)
        {
            return [];
        }

        // One complaint per unlock, at its earliest location: naming the same unlock six times
        // helps nobody.
        var found = new Dictionary<Tech, GateDiagnostic>();

        foreach (var tree in trees)
        {
            var model = compilation.GetSemanticModel(tree);
            var root = tree.GetRoot();

            foreach (var node in root.DescendantNodesAndSelf())
            {
                if (SyntaxTechMap.TryGetForNode(node.Kind(), out var syntaxTech) && !techs.Has(syntaxTech))
                {
                    Record(found, techs, syntaxTech, node.GetLocation(), SyntaxTechMap.Describe(node.Kind()));
                }

                CheckSemantics(node, model, techs, found);
            }

            foreach (var token in root.DescendantTokens())
            {
                if (SyntaxTechMap.TryGetForModifier(token.Kind(), out var modifierTech) && !techs.Has(modifierTech))
                {
                    Record(
                        found,
                        techs,
                        modifierTech,
                        token.GetLocation(),
                        SyntaxTechMap.DescribeModifier(token.Kind()));
                }
            }
        }

        return
        [
            .. found.Values
                .OrderBy(static d => d.File, StringComparer.Ordinal)
                .ThenBy(static d => d.Line)
                .ThenBy(static d => d.Column)
                .Take(MaxDiagnostics),
        ];
    }

    /// <summary>
    /// Builds the complaint for extra script files before Files &amp; Namespaces is owned.
    /// </summary>
    /// <param name="fileName">The extra file.</param>
    /// <param name="techs">What the player owns.</param>
    public static GateDiagnostic ExtraFile(string fileName, TechState techs)
    {
        ArgumentNullException.ThrowIfNull(techs);
        return new GateDiagnostic(
            fileName,
            1,
            1,
            Tech.FilesAndNamespaces,
            Explain(Tech.FilesAndNamespaces, techs, "putting code in more than one file"));
    }

    private void CheckSemantics(
        SyntaxNode node,
        SemanticModel model,
        TechState techs,
        Dictionary<Tech, GateDiagnostic> found)
    {
        switch (node)
        {
            case InvocationExpressionSyntax invocation:
                CheckSymbol(model.GetSymbolInfo(invocation).Symbol, invocation, model, techs, found);
                break;

            case MemberAccessExpressionSyntax member:
                CheckSymbol(model.GetSymbolInfo(member).Symbol, member, model, techs, found);
                break;

            case IdentifierNameSyntax identifier when identifier.Parent is not MemberAccessExpressionSyntax:
                CheckSymbol(model.GetSymbolInfo(identifier).Symbol, identifier, model, techs, found);
                break;

            case ObjectCreationExpressionSyntax creation:
                CheckType(model.GetTypeInfo(creation).Type, creation, techs, found);
                break;

            case GenericNameSyntax generic:
                CheckType(model.GetSymbolInfo(generic).Symbol as ITypeSymbol, generic, techs, found);
                break;

            default:
                break;
        }
    }

    private static void CheckSymbol(
        ISymbol? symbol,
        SyntaxNode node,
        SemanticModel model,
        TechState techs,
        Dictionary<Tech, GateDiagnostic> found)
    {
        if (symbol is null)
        {
            return;
        }

        if (FarmMemberTechMap.IsFarmMember(symbol))
        {
            CheckFarmMember(symbol, node, model, techs, found);
            return;
        }

        // Anything reached through System.Linq - extension methods included - is the LINQ unlock.
        if (NamespaceOf(symbol) == "System.Linq" && !techs.Has(Tech.LambdasAndLinq))
        {
            Record(found, techs, Tech.LambdasAndLinq, node.GetLocation(), $"'{symbol.Name}' from System.Linq");
        }
    }

    private static void CheckFarmMember(
        ISymbol symbol,
        SyntaxNode node,
        SemanticModel model,
        TechState techs,
        Dictionary<Tech, GateDiagnostic> found)
    {
        // Plant is special: which unlock you need depends on what you are sowing.
        if (symbol.Name == "Plant"
            && node is InvocationExpressionSyntax { ArgumentList.Arguments.Count: > 0 } invocation
            && TryGetCrop(invocation.ArgumentList.Arguments[0].Expression, model, out var crop))
        {
            var cropTech = TechRequirements.ForCrop(crop);
            if (!techs.Has(cropTech))
            {
                Record(found, techs, cropTech, node.GetLocation(), $"'Plant(Crop.{crop})'");
            }

            return;
        }

        var required = FarmMemberTechMap.Required(symbol);
        if (required.Count == 0)
        {
            return;
        }

        foreach (var tech in required)
        {
            if (techs.Has(tech))
            {
                return;
            }
        }

        var label = symbol is IMethodSymbol ? $"'{symbol.Name}()'" : $"'{symbol.Name}'";
        Record(found, techs, required[0], node.GetLocation(), label);
    }

    private static void CheckType(
        ITypeSymbol? type,
        SyntaxNode node,
        TechState techs,
        Dictionary<Tech, GateDiagnostic> found)
    {
        if (type is not INamedTypeSymbol named)
        {
            return;
        }

        var key = named.IsGenericType
            ? named.ConstructedFrom.ToDisplayString()
            : named.ToDisplayString();

        if (CollectionTypes.TryGetValue(key, out var tech) && !techs.Has(tech))
        {
            Record(found, techs, tech, node.GetLocation(), $"'{named.Name}'");
        }
    }

    private static bool TryGetCrop(ExpressionSyntax expression, SemanticModel model, out Crop crop)
    {
        crop = default;

        var constant = model.GetConstantValue(expression);
        if (constant is { HasValue: true, Value: int value } && Enum.IsDefined((Crop)value))
        {
            crop = (Crop)value;
            return true;
        }

        return false;
    }

    private static string? NamespaceOf(ISymbol symbol)
    {
        var container = symbol as INamespaceOrTypeSymbol ?? symbol.ContainingType;
        return container switch
        {
            ITypeSymbol type => type.ContainingNamespace?.ToDisplayString(),
            _ => symbol.ContainingNamespace?.ToDisplayString(),
        };
    }

    private static void Record(
        Dictionary<Tech, GateDiagnostic> found,
        TechState techs,
        Tech tech,
        Location location,
        string what)
    {
        var span = location.GetLineSpan();
        var line = span.StartLinePosition.Line + 1;
        var column = span.StartLinePosition.Character + 1;
        var file = Path.GetFileName(span.Path);

        if (found.TryGetValue(tech, out var existing)
            && (existing.Line < line || (existing.Line == line && existing.Column <= column)))
        {
            return;
        }

        found[tech] = new GateDiagnostic(file, line, column, tech, Explain(tech, techs, what));
    }

    private static string Explain(Tech tech, TechState techs, string what)
    {
        var name = TechCatalogue.DisplayName(tech);
        var definition = TechCatalogue.Find(tech);

        if (definition is null)
        {
            return $"{what} needs the {name} unlock, which arrives in a later version of the game.";
        }

        var cost = definition.CostAt(techs[tech]);
        return cost.Count == 0
            ? $"{what} needs the {name} unlock. Press U to buy it."
            : $"{what} needs the {name} unlock ({FormatCost(cost)}). Press U to buy it.";
    }

    private static string FormatCost(IReadOnlyList<ItemAmount> cost) =>
        string.Join(" + ", cost.Select(static line => $"{line.Amount} {line.Item}"));
}
