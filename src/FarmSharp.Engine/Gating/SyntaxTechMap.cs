using System.Text;
using FarmSharp.Sdk;
using Microsoft.CodeAnalysis.CSharp;

namespace FarmSharp.Engine.Gating;

/// <summary>
/// Which unlock each piece of C# syntax belongs to.
/// </summary>
/// <remarks>
/// This is a required-tech map rather than a per-tier allowlist, which is the safe way round:
/// syntax that is absent from the map is always permitted, so forgetting an entry makes the gate
/// more permissive rather than blocking legal code. The gate is a nudge, not a sandbox.
/// </remarks>
public static class SyntaxTechMap
{
    private static readonly Dictionary<SyntaxKind, Tech> Nodes = new()
    {
        // ---- Loops ---------------------------------------------------------------------------
        [SyntaxKind.WhileStatement] = Tech.Loops,
        [SyntaxKind.ForStatement] = Tech.Loops,
        [SyntaxKind.DoStatement] = Tech.Loops,
        [SyntaxKind.BreakStatement] = Tech.Loops,
        [SyntaxKind.ContinueStatement] = Tech.Loops,

        // ---- Variables & Operators ------------------------------------------------------------
        [SyntaxKind.LocalDeclarationStatement] = Tech.VariablesAndOperators,
        [SyntaxKind.VariableDeclaration] = Tech.VariablesAndOperators,
        [SyntaxKind.VariableDeclarator] = Tech.VariablesAndOperators,
        [SyntaxKind.AddExpression] = Tech.VariablesAndOperators,
        [SyntaxKind.SubtractExpression] = Tech.VariablesAndOperators,
        [SyntaxKind.MultiplyExpression] = Tech.VariablesAndOperators,
        [SyntaxKind.DivideExpression] = Tech.VariablesAndOperators,
        [SyntaxKind.ModuloExpression] = Tech.VariablesAndOperators,
        [SyntaxKind.EqualsExpression] = Tech.VariablesAndOperators,
        [SyntaxKind.NotEqualsExpression] = Tech.VariablesAndOperators,
        [SyntaxKind.LessThanExpression] = Tech.VariablesAndOperators,
        [SyntaxKind.LessThanOrEqualExpression] = Tech.VariablesAndOperators,
        [SyntaxKind.GreaterThanExpression] = Tech.VariablesAndOperators,
        [SyntaxKind.GreaterThanOrEqualExpression] = Tech.VariablesAndOperators,
        [SyntaxKind.SimpleAssignmentExpression] = Tech.VariablesAndOperators,
        [SyntaxKind.AddAssignmentExpression] = Tech.VariablesAndOperators,
        [SyntaxKind.SubtractAssignmentExpression] = Tech.VariablesAndOperators,
        [SyntaxKind.MultiplyAssignmentExpression] = Tech.VariablesAndOperators,
        [SyntaxKind.DivideAssignmentExpression] = Tech.VariablesAndOperators,
        [SyntaxKind.ModuloAssignmentExpression] = Tech.VariablesAndOperators,
        [SyntaxKind.PreIncrementExpression] = Tech.VariablesAndOperators,
        [SyntaxKind.PostIncrementExpression] = Tech.VariablesAndOperators,
        [SyntaxKind.PreDecrementExpression] = Tech.VariablesAndOperators,
        [SyntaxKind.PostDecrementExpression] = Tech.VariablesAndOperators,
        [SyntaxKind.UnaryMinusExpression] = Tech.VariablesAndOperators,
        [SyntaxKind.InterpolatedStringExpression] = Tech.VariablesAndOperators,

        // ---- Conditionals ---------------------------------------------------------------------
        [SyntaxKind.IfStatement] = Tech.Conditionals,
        [SyntaxKind.ElseClause] = Tech.Conditionals,
        [SyntaxKind.LogicalAndExpression] = Tech.Conditionals,
        [SyntaxKind.LogicalOrExpression] = Tech.Conditionals,
        [SyntaxKind.LogicalNotExpression] = Tech.Conditionals,
        [SyntaxKind.ConditionalExpression] = Tech.Conditionals,

        // ---- Methods --------------------------------------------------------------------------
        [SyntaxKind.LocalFunctionStatement] = Tech.Methods,
        [SyntaxKind.MethodDeclaration] = Tech.Methods,
        [SyntaxKind.ArrowExpressionClause] = Tech.Methods,

        // ---- Arrays, Lists & foreach ----------------------------------------------------------
        [SyntaxKind.ForEachStatement] = Tech.Collections,
        [SyntaxKind.ForEachVariableStatement] = Tech.Collections,
        [SyntaxKind.ArrayType] = Tech.Collections,
        [SyntaxKind.ArrayCreationExpression] = Tech.Collections,
        [SyntaxKind.ImplicitArrayCreationExpression] = Tech.Collections,
        [SyntaxKind.ElementAccessExpression] = Tech.Collections,
        [SyntaxKind.CollectionExpression] = Tech.Collections,
        [SyntaxKind.ArrayInitializerExpression] = Tech.Collections,
        [SyntaxKind.CollectionInitializerExpression] = Tech.Collections,

        // ---- Tuples, Switch & Patterns ---------------------------------------------------------
        [SyntaxKind.TupleType] = Tech.PatternsAndTuples,
        [SyntaxKind.TupleExpression] = Tech.PatternsAndTuples,

        // Deconstruction only. DeclarationExpression itself is NOT here: it also covers
        // 'out var x', which anybody who can call a method is entitled to write.
        [SyntaxKind.ParenthesizedVariableDesignation] = Tech.PatternsAndTuples,
        [SyntaxKind.SwitchStatement] = Tech.PatternsAndTuples,
        [SyntaxKind.SwitchExpression] = Tech.PatternsAndTuples,
        [SyntaxKind.IsExpression] = Tech.PatternsAndTuples,
        [SyntaxKind.IsPatternExpression] = Tech.PatternsAndTuples,
        [SyntaxKind.DeclarationPattern] = Tech.PatternsAndTuples,
        [SyntaxKind.RecursivePattern] = Tech.PatternsAndTuples,
        [SyntaxKind.RelationalPattern] = Tech.PatternsAndTuples,
        [SyntaxKind.AndPattern] = Tech.PatternsAndTuples,
        [SyntaxKind.OrPattern] = Tech.PatternsAndTuples,
        [SyntaxKind.NotPattern] = Tech.PatternsAndTuples,
        [SyntaxKind.ListPattern] = Tech.PatternsAndTuples,

        // ---- Classes, Records & Structs -------------------------------------------------------
        [SyntaxKind.ClassDeclaration] = Tech.Types,
        [SyntaxKind.StructDeclaration] = Tech.Types,
        [SyntaxKind.RecordDeclaration] = Tech.Types,
        [SyntaxKind.RecordStructDeclaration] = Tech.Types,
        [SyntaxKind.EnumDeclaration] = Tech.Types,
        [SyntaxKind.PropertyDeclaration] = Tech.Types,
        [SyntaxKind.FieldDeclaration] = Tech.Types,
        [SyntaxKind.ConstructorDeclaration] = Tech.Types,
        [SyntaxKind.IndexerDeclaration] = Tech.Types,
        [SyntaxKind.OperatorDeclaration] = Tech.Types,
        [SyntaxKind.ObjectInitializerExpression] = Tech.Types,
        [SyntaxKind.ThisExpression] = Tech.Types,

        // ---- Interfaces & Polymorphism ---------------------------------------------------------
        [SyntaxKind.InterfaceDeclaration] = Tech.Interfaces,
        [SyntaxKind.BaseList] = Tech.Interfaces,
        [SyntaxKind.BaseExpression] = Tech.Interfaces,

        // ---- Files & Namespaces ----------------------------------------------------------------
        [SyntaxKind.NamespaceDeclaration] = Tech.FilesAndNamespaces,
        [SyntaxKind.FileScopedNamespaceDeclaration] = Tech.FilesAndNamespaces,

        // ---- Exceptions --------------------------------------------------------------------------
        [SyntaxKind.TryStatement] = Tech.Exceptions,
        [SyntaxKind.CatchClause] = Tech.Exceptions,
        [SyntaxKind.FinallyClause] = Tech.Exceptions,
        [SyntaxKind.ThrowStatement] = Tech.Exceptions,
        [SyntaxKind.ThrowExpression] = Tech.Exceptions,

        // ---- Lambdas & LINQ ----------------------------------------------------------------------
        [SyntaxKind.SimpleLambdaExpression] = Tech.LambdasAndLinq,
        [SyntaxKind.ParenthesizedLambdaExpression] = Tech.LambdasAndLinq,
        [SyntaxKind.AnonymousMethodExpression] = Tech.LambdasAndLinq,
        [SyntaxKind.QueryExpression] = Tech.LambdasAndLinq,

        // ---- Generics -----------------------------------------------------------------------------
        [SyntaxKind.TypeParameterList] = Tech.Generics,
        [SyntaxKind.TypeParameterConstraintClause] = Tech.Generics,

        // ---- Nullable & Modern C# ------------------------------------------------------------------
        [SyntaxKind.NullableType] = Tech.ModernCSharp,
        [SyntaxKind.ConditionalAccessExpression] = Tech.ModernCSharp,
        [SyntaxKind.CoalesceExpression] = Tech.ModernCSharp,
        [SyntaxKind.CoalesceAssignmentExpression] = Tech.ModernCSharp,
        [SyntaxKind.WithExpression] = Tech.ModernCSharp,
        [SyntaxKind.SuppressNullableWarningExpression] = Tech.ModernCSharp,
        [SyntaxKind.InitAccessorDeclaration] = Tech.ModernCSharp,

        // ---- Async, Concurrency & Drone Bay ---------------------------------------------------------
        [SyntaxKind.AwaitExpression] = Tech.DroneBay,
    };

    private static readonly Dictionary<SyntaxKind, Tech> Modifiers = new()
    {
        [SyntaxKind.AbstractKeyword] = Tech.Interfaces,
        [SyntaxKind.VirtualKeyword] = Tech.Interfaces,
        [SyntaxKind.OverrideKeyword] = Tech.Interfaces,
        [SyntaxKind.SealedKeyword] = Tech.Interfaces,
        [SyntaxKind.PartialKeyword] = Tech.FilesAndNamespaces,
        [SyntaxKind.AsyncKeyword] = Tech.DroneBay,
        [SyntaxKind.RequiredKeyword] = Tech.ModernCSharp,
    };

    private static readonly Dictionary<SyntaxKind, string> Names = new()
    {
        [SyntaxKind.WhileStatement] = "'while'",
        [SyntaxKind.ForStatement] = "'for'",
        [SyntaxKind.DoStatement] = "'do'",
        [SyntaxKind.BreakStatement] = "'break'",
        [SyntaxKind.ContinueStatement] = "'continue'",
        [SyntaxKind.LocalDeclarationStatement] = "declaring a variable",
        [SyntaxKind.VariableDeclaration] = "declaring a variable",
        [SyntaxKind.VariableDeclarator] = "declaring a variable",
        [SyntaxKind.ModuloExpression] = "the '%' operator",
        [SyntaxKind.InterpolatedStringExpression] = "string interpolation",
        [SyntaxKind.IfStatement] = "'if'",
        [SyntaxKind.ElseClause] = "'else'",
        [SyntaxKind.LogicalAndExpression] = "the '&&' operator",
        [SyntaxKind.LogicalOrExpression] = "the '||' operator",
        [SyntaxKind.LogicalNotExpression] = "the '!' operator",
        [SyntaxKind.ConditionalExpression] = "the '?:' operator",
        [SyntaxKind.LocalFunctionStatement] = "a local function",
        [SyntaxKind.MethodDeclaration] = "declaring a method",
        [SyntaxKind.ArrowExpressionClause] = "an expression body ('=>')",
        [SyntaxKind.ForEachStatement] = "'foreach'",
        [SyntaxKind.ForEachVariableStatement] = "'foreach'",
        [SyntaxKind.ArrayType] = "an array type",
        [SyntaxKind.ArrayCreationExpression] = "creating an array",
        [SyntaxKind.ImplicitArrayCreationExpression] = "creating an array",
        [SyntaxKind.ElementAccessExpression] = "indexing with '[]'",
        [SyntaxKind.CollectionExpression] = "a collection expression",
        [SyntaxKind.TupleType] = "a tuple type",
        [SyntaxKind.TupleExpression] = "a tuple",
        [SyntaxKind.ParenthesizedVariableDesignation] = "deconstruction",
        [SyntaxKind.SwitchStatement] = "'switch'",
        [SyntaxKind.SwitchExpression] = "a switch expression",
        [SyntaxKind.IsExpression] = "the 'is' operator",
        [SyntaxKind.IsPatternExpression] = "pattern matching",
        [SyntaxKind.ClassDeclaration] = "declaring a class",
        [SyntaxKind.StructDeclaration] = "declaring a struct",
        [SyntaxKind.RecordDeclaration] = "declaring a record",
        [SyntaxKind.RecordStructDeclaration] = "declaring a record struct",
        [SyntaxKind.EnumDeclaration] = "declaring an enum",
        [SyntaxKind.PropertyDeclaration] = "declaring a property",
        [SyntaxKind.FieldDeclaration] = "declaring a field",
        [SyntaxKind.ConstructorDeclaration] = "declaring a constructor",
        [SyntaxKind.InterfaceDeclaration] = "declaring an interface",
        [SyntaxKind.NamespaceDeclaration] = "a namespace",
        [SyntaxKind.FileScopedNamespaceDeclaration] = "a namespace",
        [SyntaxKind.TryStatement] = "'try'",
        [SyntaxKind.CatchClause] = "'catch'",
        [SyntaxKind.FinallyClause] = "'finally'",
        [SyntaxKind.ThrowStatement] = "'throw'",
        [SyntaxKind.SimpleLambdaExpression] = "a lambda",
        [SyntaxKind.ParenthesizedLambdaExpression] = "a lambda",
        [SyntaxKind.QueryExpression] = "a LINQ query",
        [SyntaxKind.TypeParameterList] = "a type parameter",
        [SyntaxKind.NullableType] = "a nullable type ('?')",
        [SyntaxKind.ConditionalAccessExpression] = "the '?.' operator",
        [SyntaxKind.CoalesceExpression] = "the '??' operator",
        [SyntaxKind.WithExpression] = "the 'with' expression",
        [SyntaxKind.AwaitExpression] = "'await'",
    };

    /// <summary>The unlock a syntax node needs, if any.</summary>
    /// <param name="kind">The node kind.</param>
    /// <param name="tech">The unlock required.</param>
    public static bool TryGetForNode(SyntaxKind kind, out Tech tech) => Nodes.TryGetValue(kind, out tech);

    /// <summary>The unlock a modifier keyword needs, if any.</summary>
    /// <param name="kind">The token kind.</param>
    /// <param name="tech">The unlock required.</param>
    public static bool TryGetForModifier(SyntaxKind kind, out Tech tech) => Modifiers.TryGetValue(kind, out tech);

    /// <summary>Every syntax kind the gate knows about, for tests.</summary>
    public static IReadOnlyDictionary<SyntaxKind, Tech> NodeKinds => Nodes;

    /// <summary>How to name a construct in a diagnostic.</summary>
    /// <param name="kind">The syntax kind to describe.</param>
    public static string Describe(SyntaxKind kind) =>
        Names.TryGetValue(kind, out var name) ? name : Humanise(kind.ToString());

    /// <summary>How to name a modifier keyword in a diagnostic.</summary>
    /// <param name="kind">The token kind to describe.</param>
    public static string DescribeModifier(SyntaxKind kind) =>
        $"'{kind.ToString().Replace("Keyword", string.Empty, StringComparison.Ordinal).ToLowerInvariant()}'";

    private static string Humanise(string kindName)
    {
        foreach (var suffix in (string[])["Statement", "Expression", "Declaration", "Clause"])
        {
            if (kindName.EndsWith(suffix, StringComparison.Ordinal) && kindName.Length > suffix.Length)
            {
                kindName = kindName[..^suffix.Length];
                break;
            }
        }

        var builder = new StringBuilder();
        for (var i = 0; i < kindName.Length; i++)
        {
            if (i > 0 && char.IsUpper(kindName[i]))
            {
                builder.Append(' ');
            }

            builder.Append(i == 0 ? kindName[i] : char.ToLowerInvariant(kindName[i]));
        }

        return builder.ToString();
    }
}
