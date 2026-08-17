namespace FarmSharp.Engine.Scripting;

/// <summary>
/// A friendly one-liner for the compiler errors a player is most likely to hit, added under the
/// error itself. Nothing here replaces the compiler's own message.
/// </summary>
public static class DiagnosticHints
{
    private static readonly Dictionary<string, string> Hints = new(StringComparer.Ordinal)
    {
        ["CS0103"] = "That name is not in scope. Check the spelling, and check you have unlocked it.",
        ["CS0117"] = "That type has no member with that name - IntelliSense will list the real ones.",
        ["CS0246"] = "That type name is unknown. Check the spelling, or you may need a using directive.",
        ["CS1002"] = "A semicolon is missing at the end of the statement.",
        ["CS1513"] = "A closing brace '}' is missing.",
        ["CS1026"] = "A closing bracket ')' is missing.",
        ["CS1061"] = "That member does not exist on that type. Hover over the value to see what it is.",
        ["CS0029"] = "The types do not match. Convert one side, or change the variable's type.",
        ["CS1503"] = "An argument has the wrong type. Check the method signature in IntelliSense.",
        ["CS1501"] = "No overload takes that many arguments.",
        ["CS0165"] = "That variable is used before anything has been assigned to it.",
        ["CS0136"] = "A variable with that name already exists in an enclosing scope. Rename one of them.",
        ["CS0161"] = "Not every path through the method returns a value.",
        ["CS8801"] = "Top-level statements have to come before any type or namespace declarations.",
        ["CS8802"] = "Only one file may have top-level statements. Keep them in Main.cs.",
        ["CS0201"] = "That expression is not a statement on its own. Did you mean to call it, or assign it?",
        ["CS0019"] = "That operator cannot be used on those types.",
        ["CS0128"] = "A variable with that name has already been declared in this scope.",
        ["CS7036"] = "A required argument is missing.",
    };

    /// <summary>A hint for a diagnostic id, or <see langword="null"/> when there is nothing useful to add.</summary>
    /// <param name="id">The compiler diagnostic id, such as <c>CS0103</c>.</param>
    public static string? For(string id) => Hints.GetValueOrDefault(id);
}
