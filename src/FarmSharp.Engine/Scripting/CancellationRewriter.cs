using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace FarmSharp.Engine.Scripting;

/// <summary>
/// Drops a <c>ScriptGuard.Tick()</c> into the top of every loop body, method body and local
/// function, so that stopping a run also stops a <c>while (true) { }</c> that never touches the
/// farm. <c>Thread.Abort</c> does not exist on .NET, and would be the wrong answer even if it did.
/// </summary>
/// <remarks>
/// Nothing it inserts contains a newline, so every line of the player's code keeps its number.
/// Diagnostics are reported from the original tree in any case; this rewrite only feeds the emit.
/// </remarks>
internal sealed class CancellationRewriter : CSharpSyntaxRewriter
{
    private static readonly StatementSyntax GuardCall =
        SyntaxFactory.ParseStatement("global::FarmSharp.Sdk.Runtime.ScriptGuard.Tick();");

    public override SyntaxNode? VisitWhileStatement(WhileStatementSyntax node)
    {
        var visited = (WhileStatementSyntax)base.VisitWhileStatement(node)!;
        return visited.WithStatement(Guard(visited.Statement));
    }

    public override SyntaxNode? VisitForStatement(ForStatementSyntax node)
    {
        var visited = (ForStatementSyntax)base.VisitForStatement(node)!;
        return visited.WithStatement(Guard(visited.Statement));
    }

    public override SyntaxNode? VisitDoStatement(DoStatementSyntax node)
    {
        var visited = (DoStatementSyntax)base.VisitDoStatement(node)!;
        return visited.WithStatement(Guard(visited.Statement));
    }

    public override SyntaxNode? VisitForEachStatement(ForEachStatementSyntax node)
    {
        var visited = (ForEachStatementSyntax)base.VisitForEachStatement(node)!;
        return visited.WithStatement(Guard(visited.Statement));
    }

    public override SyntaxNode? VisitForEachVariableStatement(ForEachVariableStatementSyntax node)
    {
        var visited = (ForEachVariableStatementSyntax)base.VisitForEachVariableStatement(node)!;
        return visited.WithStatement(Guard(visited.Statement));
    }

    public override SyntaxNode? VisitMethodDeclaration(MethodDeclarationSyntax node)
    {
        var visited = (MethodDeclarationSyntax)base.VisitMethodDeclaration(node)!;
        return visited.Body is null ? visited : visited.WithBody(GuardBlock(visited.Body));
    }

    public override SyntaxNode? VisitLocalFunctionStatement(LocalFunctionStatementSyntax node)
    {
        var visited = (LocalFunctionStatementSyntax)base.VisitLocalFunctionStatement(node)!;
        return visited.Body is null ? visited : visited.WithBody(GuardBlock(visited.Body));
    }

    public override SyntaxNode? VisitConstructorDeclaration(ConstructorDeclarationSyntax node)
    {
        var visited = (ConstructorDeclarationSyntax)base.VisitConstructorDeclaration(node)!;
        return visited.Body is null ? visited : visited.WithBody(GuardBlock(visited.Body));
    }

    private static StatementSyntax Guard(StatementSyntax body) =>
        body is BlockSyntax block
            ? GuardBlock(block)
            : SyntaxFactory.Block(
                SyntaxFactory.Token(SyntaxKind.OpenBraceToken),
                SyntaxFactory.List([GuardCall, body]),
                SyntaxFactory.Token(SyntaxKind.CloseBraceToken));

    private static BlockSyntax GuardBlock(BlockSyntax block) =>
        block.WithStatements(block.Statements.Insert(0, GuardCall));
}
