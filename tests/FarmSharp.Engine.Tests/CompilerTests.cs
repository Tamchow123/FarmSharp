using FarmSharp.Engine.Scripting;
using FarmSharp.Engine.Techs;
using FarmSharp.Sdk;
using Microsoft.CodeAnalysis.CSharp;
using Xunit;

namespace FarmSharp.Engine.Tests;

public class CompilerTests
{
    [Fact]
    public void The_cancellation_rewrite_keeps_every_line_where_it_was()
    {
        const string Source = """
            var laps = 0;

            while (laps < 3)
            {
                Harvest();
                laps++;
            }

            void Helper()
            {
                for (var i = 0; i < 2; i++)
                {
                    Move(Direction.East);
                }
            }
            """;

        var original = CSharpSyntaxTree.ParseText(Source).GetRoot();
        var rewritten = new CancellationRewriter().Visit(original)!;

        Assert.Equal(Lines(original.ToFullString()), Lines(rewritten.ToFullString()));
    }

    [Fact]
    public void The_cancellation_rewrite_guards_loops_and_methods()
    {
        const string Source = """
            while (true) Harvest();

            void Helper()
            {
                Move(Direction.East);
            }
            """;

        var rewritten = new CancellationRewriter()
            .Visit(CSharpSyntaxTree.ParseText(Source).GetRoot())!
            .ToFullString();

        Assert.Equal(2, Occurrences(rewritten, "ScriptGuard.Tick()"));
    }

    [Fact]
    public void A_body_that_is_not_a_block_gets_wrapped_rather_than_broken()
    {
        const string Source = "while (true) Harvest();";

        var rewritten = new CancellationRewriter()
            .Visit(CSharpSyntaxTree.ParseText(Source).GetRoot())!;

        Assert.Empty(CSharpSyntaxTree.ParseText(rewritten.ToFullString()).GetDiagnostics());
    }

    [Fact]
    public void A_compile_error_is_reported_with_the_file_line_column_and_a_hint()
    {
        var outcome = Compile("Harvest()\n");

        var error = Assert.Single(outcome.Errors, static line => line.Contains("error CS", StringComparison.Ordinal));
        Assert.StartsWith("Main.cs(1,", error, StringComparison.Ordinal);
        Assert.Contains(outcome.Errors, static line => line.Contains("hint:", StringComparison.Ordinal));
    }

    [Fact]
    public void An_unknown_name_is_reported_with_a_hint_about_unlocks()
    {
        var outcome = Compile("Nonsense();\n");

        Assert.Contains(outcome.Errors, static line => line.Contains("CS0103", StringComparison.Ordinal));
        Assert.Contains(outcome.Errors, static line => line.Contains("check you have unlocked it", StringComparison.Ordinal));
    }

    [Fact]
    public void Warnings_are_shown_but_do_not_stop_the_run()
    {
        var outcome = Compile("var unused = 1;\nHarvest();\n");

        Assert.True(outcome.Success);
        Assert.NotEmpty(outcome.Warnings);
    }

    [Fact]
    public void Every_compile_gets_its_own_assembly_name()
    {
        var compiler = new ScriptCompiler();
        var techs = new TechState { FreePlay = true };

        var first = compiler.Compile([new ScriptFile("Main.cs", "Main.cs", "Harvest();")], techs);
        var second = compiler.Compile([new ScriptFile("Main.cs", "Main.cs", "Harvest();")], techs);

        Assert.NotEqual(first.AssemblyName, second.AssemblyName);
    }

    [Fact]
    public void An_empty_scripts_folder_says_so_rather_than_throwing()
    {
        var outcome = new ScriptCompiler().Compile([], new TechState());

        Assert.False(outcome.Success);
        Assert.Contains(outcome.Errors, static line => line.Contains("Main.cs", StringComparison.Ordinal));
    }

    [Fact]
    public void An_async_entry_point_is_supported()
    {
        var outcome = Compile("await Task.Delay(1);\nHarvest();\n");

        Assert.True(outcome.Success, string.Join("; ", outcome.Errors.Concat(outcome.Gate.Select(g => g.ToString()))));
    }

    [Fact]
    public void More_than_one_file_compiles_once_files_and_namespaces_is_owned()
    {
        var techs = new TechState();
        techs.Grant(Tech.FilesAndNamespaces);
        techs.Grant(Tech.Methods);
        techs.Grant(Tech.Types);

        var outcome = new ScriptCompiler().Compile(
            [
                new ScriptFile("Main.cs", "Main.cs", "Helpers.Work();"),
                new ScriptFile(
                    "Helpers.cs",
                    "Helpers.cs",
                    "static class Helpers { public static void Work() { Harvest(); } }"),
            ],
            techs);

        Assert.Empty(outcome.Gate);
        Assert.True(outcome.Success, string.Join("; ", outcome.Errors));
    }

    private static CompileOutcome Compile(string source) =>
        new ScriptCompiler().Compile(
            [new ScriptFile("Main.cs", "Main.cs", source)],
            new TechState { FreePlay = true });

    private static int Lines(string text) => text.Count(static c => c == '\n');

    private static int Occurrences(string text, string needle)
    {
        var count = 0;
        var index = 0;

        while ((index = text.IndexOf(needle, index, StringComparison.Ordinal)) >= 0)
        {
            count++;
            index += needle.Length;
        }

        return count;
    }
}
