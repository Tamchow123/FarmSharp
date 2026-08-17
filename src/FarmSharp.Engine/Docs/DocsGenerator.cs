using System.Reflection;
using System.Text;
using FarmSharp.Engine.Gating;
using FarmSharp.Engine.State;
using FarmSharp.Engine.Techs;
using FarmSharp.Sdk;

namespace FarmSharp.Engine.Docs;

/// <summary>
/// Writes <c>docs/UNLOCKS.md</c> from the unlock data and <c>docs/API.md</c> from the SDK's own XML
/// comments, so neither can drift from the code. Regenerate with
/// <c>dotnet run --project src/FarmSharp.Console -- --docs</c>; a test checks the files are current.
/// </summary>
public static class DocsGenerator
{
    private const string Generated =
        "<!-- Generated from the code. Run: dotnet run --project src/FarmSharp.Console -- --docs -->";

    /// <summary>Regenerates both files.</summary>
    /// <param name="docsDirectory">The <c>docs</c> folder.</param>
    /// <returns>The paths written.</returns>
    public static IReadOnlyList<string> WriteAll(string docsDirectory)
    {
        ArgumentNullException.ThrowIfNull(docsDirectory);
        Directory.CreateDirectory(docsDirectory);

        var unlocks = Path.Combine(docsDirectory, "UNLOCKS.md");
        var api = Path.Combine(docsDirectory, "API.md");

        File.WriteAllText(unlocks, Unlocks());
        File.WriteAllText(api, Api());

        return [unlocks, api];
    }

    /// <summary>The unlock tree as it stands in <see cref="TechCatalogue"/>.</summary>
    public static string Unlocks()
    {
        var text = new StringBuilder();

        text.AppendLine("# Unlocks");
        text.AppendLine();
        text.AppendLine(Generated);
        text.AppendLine();
        text.AppendLine("Everything the shop sells today. Press `U` in game to buy, `?` to see what an");
        text.AppendLine("unlock grants before you spend. Later tiers are in [ROADMAP.md](ROADMAP.md); the game");
        text.AppendLine("already knows their names, so writing C# from a later tier tells you which unlock it");
        text.AppendLine("belongs to.");
        text.AppendLine();

        foreach (var tier in TechCatalogue.All.GroupBy(static d => d.Tier).OrderBy(static g => g.Key))
        {
            text.AppendLine($"## Tier {tier.Key}");
            text.AppendLine();
            text.AppendLine("| Unlock | Cost | Repeats | On the farm | In C# |");
            text.AppendLine("| --- | --- | --- | --- | --- |");

            foreach (var definition in tier)
            {
                text.Append("| ").Append(Link(definition));
                text.Append(" | ").Append(Cost(definition.BaseCost));
                text.Append(" | ").Append(Repeats(definition));
                text.Append(" | ").Append(Join(definition.GameGrants));
                text.Append(" | ").Append(Join(definition.LanguageGrants));
                text.AppendLine(" |");
            }

            text.AppendLine();
        }

        text.AppendLine("Repeatable unlocks are priced at `round(base * growth^level)`, so each level costs more");
        text.AppendLine("than the last. The cost shown above is the first level.");
        text.AppendLine();

        return text.ToString();
    }

    /// <summary>The SDK reference, taken from the XML comments on <see cref="Farm"/>.</summary>
    public static string Api()
    {
        var docs = XmlDocs.For(typeof(Farm).Assembly);
        var text = new StringBuilder();

        text.AppendLine("# The farm API");
        text.AppendLine();
        text.AppendLine(Generated);
        text.AppendLine();
        text.AppendLine("Everything your scripts can call. `global using static FarmSharp.Sdk.Farm;` is injected");
        text.AppendLine("for you, so write `Harvest();` rather than `Farm.Harvest();`.");
        text.AppendLine();
        text.AppendLine("Members you have not unlocked yet are still visible in IntelliSense - that is deliberate,");
        text.AppendLine("so you can see what is coming - but calling one is reported before your script runs,");
        text.AppendLine("naming the unlock you need.");
        text.AppendLine();
        text.AppendLine("Actions cost time and block your script until they have happened. Senses cost nothing and");
        text.AppendLine("return immediately.");
        text.AppendLine();

        foreach (var group in Members().GroupBy(GateFor).OrderBy(static g => Order(g.Key)))
        {
            text.AppendLine($"## {group.Key}");
            text.AppendLine();

            foreach (var member in group.OrderBy(static m => m.Name, StringComparer.Ordinal).ThenBy(Arity))
            {
                text.AppendLine($"### `{Signature(member)}`");
                text.AppendLine();

                var summary = docs?.Summary(member) ?? string.Empty;
                text.AppendLine(string.IsNullOrEmpty(summary) ? "_No description._" : summary);
                text.AppendLine();

                var remarks = docs?.Remarks(member) ?? string.Empty;
                if (!string.IsNullOrEmpty(remarks))
                {
                    text.AppendLine(remarks);
                    text.AppendLine();
                }
            }
        }

        text.AppendLine("## Types");
        text.AppendLine();

        foreach (var type in (Type[])[typeof(Direction), typeof(Crop), typeof(Entity), typeof(Ground), typeof(Item)])
        {
            text.AppendLine($"`{type.Name}`: {string.Join(", ", Enum.GetNames(type).Select(name => $"`{name}`"))}");
            text.AppendLine();
        }

        text.AppendLine("`TileInfo` is a record of `X`, `Y`, `Entity`, `Ground`, `Ripe`, `Water` and `Measure`.");
        text.AppendLine("`DroneHandle` names a drone you have spawned. `FarmException` is thrown only when the");
        text.AppendLine("farm is unreachable - ordinary gameplay failures return `false` and write to the log.");
        text.AppendLine();
        text.AppendLine($"`Tech` has one value per unlock: {string.Join(", ", Enum.GetNames<Tech>().Select(name => $"`{name}`"))}.");
        text.AppendLine();

        return text.ToString();
    }

    private static IEnumerable<MemberInfo> Members() =>
        typeof(Farm)
            .GetMembers(BindingFlags.Public | BindingFlags.Static)
            .Where(static member => member.DeclaringType == typeof(Farm))
            .Where(static member => member is PropertyInfo or MethodInfo)
            .Where(static member => member is not MethodInfo method || !method.IsSpecialName);

    private static int Arity(MemberInfo member) =>
        member is MethodInfo method ? method.GetParameters().Length : 0;

    private static string GateFor(MemberInfo member)
    {
        if (member is MethodInfo { Name: "Wait" } wait)
        {
            return wait.GetParameters() is [{ ParameterType.Name: nameof(DroneHandle) }]
                ? TechCatalogue.DisplayName(Tech.DroneBay)
                : TechCatalogue.DisplayName(Tech.DebugAndTiming);
        }

        var required = FarmMemberTechMap.RequiredByName(member.Name);

        return required.Count switch
        {
            0 => "Yours from the start",
            1 => TechCatalogue.DisplayName(required[0]),
            _ => "Any of " + string.Join(", ", required.Select(TechCatalogue.DisplayName)),
        };
    }

    private static int Order(string heading) => heading switch
    {
        "Yours from the start" => 0,
        _ => 1,
    };

    private static string Signature(MemberInfo member) => member switch
    {
        PropertyInfo property => $"{Friendly(property.PropertyType)} {property.Name} {{ get; }}",
        MethodInfo method =>
            $"{Friendly(method.ReturnType)} {method.Name}("
            + string.Join(", ", method.GetParameters().Select(static p => $"{Friendly(p.ParameterType)} {p.Name}"))
            + ")",
        _ => member.Name,
    };

    private static string Friendly(Type type)
    {
        if (type == typeof(void))
        {
            return "void";
        }

        if (type == typeof(int))
        {
            return "int";
        }

        if (type == typeof(long))
        {
            return "long";
        }

        if (type == typeof(bool))
        {
            return "bool";
        }

        if (type == typeof(double))
        {
            return "double";
        }

        if (type == typeof(object))
        {
            return "object?";
        }

        if (!type.IsGenericType)
        {
            return type.Name;
        }

        var name = type.Name;
        var tick = name.IndexOf('`', StringComparison.Ordinal);
        if (tick > 0)
        {
            name = name[..tick];
        }

        if (Nullable.GetUnderlyingType(type) is { } underlying)
        {
            return Friendly(underlying) + "?";
        }

        return $"{name}<{string.Join(", ", type.GetGenericArguments().Select(Friendly))}>";
    }

    private static string Link(TechDefinition definition) =>
        definition.ConceptCard is null
            ? definition.Name
            : $"[{definition.Name}]({definition.ConceptCard})";

    private static string Repeats(TechDefinition definition) =>
        definition.Repeatable
            ? $"yes, to level {definition.MaxLevel} (x{definition.CostGrowth:0.0} each)"
            : "no";

    private static string Cost(IReadOnlyList<ItemAmount> cost) =>
        cost.Count == 0 ? "-" : string.Join(" + ", cost.Select(static line => $"{line.Amount} {line.Item}"));

    private static string Join(IReadOnlyList<string> values) =>
        values.Count == 0 ? "-" : string.Join("; ", values.Select(Escape));

    /// <summary>A bare pipe would end the table cell, and `||` is a real thing we have to write.</summary>
    private static string Escape(string value) =>
        value.Replace("|", @"\|", StringComparison.Ordinal);
}
