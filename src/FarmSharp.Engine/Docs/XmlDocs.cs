using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace FarmSharp.Engine.Docs;

/// <summary>
/// Reads the XML documentation file the SDK build produces, so the API reference is generated from
/// the same comments IntelliSense shows rather than written twice.
/// </summary>
public sealed partial class XmlDocs
{
    private readonly Dictionary<string, XElement> _members = new(StringComparer.Ordinal);

    private XmlDocs(XDocument document)
    {
        foreach (var member in document.Descendants("member"))
        {
            var name = member.Attribute("name")?.Value;
            if (!string.IsNullOrEmpty(name))
            {
                _members[name] = member;
            }
        }
    }

    /// <summary>Loads the documentation that sits beside an assembly, if it is there.</summary>
    /// <param name="assembly">The assembly whose comments are wanted.</param>
    public static XmlDocs? For(Assembly assembly)
    {
        ArgumentNullException.ThrowIfNull(assembly);

        if (string.IsNullOrEmpty(assembly.Location))
        {
            return null;
        }

        var path = Path.ChangeExtension(assembly.Location, ".xml");
        if (!File.Exists(path))
        {
            return null;
        }

        try
        {
            return new XmlDocs(XDocument.Load(path));
        }
        catch (Exception ex) when (ex is IOException or System.Xml.XmlException)
        {
            return null;
        }
    }

    /// <summary>The summary for a member, flattened to one line of Markdown.</summary>
    /// <param name="member">The member to describe.</param>
    public string Summary(MemberInfo member) => Section(member, "summary");

    /// <summary>The remarks for a member, flattened to Markdown.</summary>
    /// <param name="member">The member to describe.</param>
    public string Remarks(MemberInfo member) => Section(member, "remarks");

    /// <summary>The documentation comment identifier for a member.</summary>
    /// <param name="member">The member to identify.</param>
    public static string IdOf(MemberInfo member)
    {
        ArgumentNullException.ThrowIfNull(member);

        var type = member.DeclaringType?.FullName ?? string.Empty;

        return member switch
        {
            PropertyInfo property => $"P:{type}.{property.Name}",
            MethodInfo method => $"M:{type}.{method.Name}{Parameters(method)}",
            FieldInfo field => $"F:{type}.{field.Name}",
            _ => $"T:{type}",
        };
    }

    private string Section(MemberInfo member, string element)
    {
        if (!_members.TryGetValue(IdOf(member), out var entry))
        {
            return string.Empty;
        }

        var node = entry.Element(element);
        return node is null ? string.Empty : Flatten(node);
    }

    private static string Parameters(MethodInfo method)
    {
        var parameters = method.GetParameters();
        if (parameters.Length == 0)
        {
            return string.Empty;
        }

        return "(" + string.Join(",", parameters.Select(static p => TypeName(p.ParameterType))) + ")";
    }

    private static string TypeName(Type type)
    {
        if (!type.IsGenericType)
        {
            return type.FullName ?? type.Name;
        }

        var definition = type.GetGenericTypeDefinition().FullName ?? type.Name;
        var tick = definition.IndexOf('`', StringComparison.Ordinal);
        if (tick > 0)
        {
            definition = definition[..tick];
        }

        return $"{definition}{{{string.Join(",", type.GetGenericArguments().Select(TypeName))}}}";
    }

    private static string Flatten(XElement element)
    {
        var text = new StringBuilder();

        foreach (var node in element.Nodes())
        {
            switch (node)
            {
                case XText plain:
                    text.Append(plain.Value);
                    break;

                case XElement child when child.Name == "see" || child.Name == "seealso":
                    text.Append('`').Append(Reference(child)).Append('`');
                    break;

                case XElement child when child.Name == "paramref" || child.Name == "typeparamref":
                    text.Append('`').Append(child.Attribute("name")?.Value ?? string.Empty).Append('`');
                    break;

                case XElement child when child.Name == "c":
                    text.Append('`').Append(child.Value).Append('`');
                    break;

                case XElement child when child.Name == "code":
                    text.Append(Environment.NewLine).Append(child.Value.Trim()).Append(Environment.NewLine);
                    break;

                case XElement child when child.Name == "para":
                    text.Append(Flatten(child)).Append(' ');
                    break;

                case XElement child:
                    text.Append(Flatten(child));
                    break;

                default:
                    break;
            }
        }

        return Whitespace().Replace(text.ToString(), " ").Trim();
    }

    private static string Reference(XElement element)
    {
        var target = element.Attribute("cref")?.Value
            ?? element.Attribute("langword")?.Value
            ?? string.Empty;

        var colon = target.IndexOf(':', StringComparison.Ordinal);
        if (colon >= 0)
        {
            target = target[(colon + 1)..];
        }

        target = target.Replace("FarmSharp.Sdk.", string.Empty, StringComparison.Ordinal);

        // The player writes Harvest(), not Farm.Harvest(), so drop the class from cross-references.
        return target.StartsWith("Farm.", StringComparison.Ordinal) ? target["Farm.".Length..] : target;
    }

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();
}
