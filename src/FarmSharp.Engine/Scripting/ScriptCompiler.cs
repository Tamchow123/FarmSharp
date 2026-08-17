using System.Text;
using FarmSharp.Engine.Gating;
using FarmSharp.Engine.Techs;
using FarmSharp.Sdk;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Emit;
using Microsoft.CodeAnalysis.Text;

namespace FarmSharp.Engine.Scripting;

/// <summary>
/// Turns the player's <c>.cs</c> files into an assembly in memory, with the gate in front of the
/// compiler and a cancellation rewrite behind it.
/// </summary>
/// <remarks>
/// Ordinary C# files and the ordinary compiler - not the scripting API, not <c>.csx</c>. The point
/// is that the same text a real IDE understands is the text the game runs.
/// </remarks>
public sealed class ScriptCompiler
{
    private const string GlobalUsingsFileName = "FarmSharpGlobalUsings.g.cs";

    private const string GlobalUsings = """
        global using System;
        global using System.Collections.Generic;
        global using System.Linq;
        global using System.Threading.Tasks;
        global using FarmSharp.Sdk;
        global using static FarmSharp.Sdk.Farm;
        """;

    private static readonly Lazy<MetadataReference[]> RuntimeReferences = new(BuildReferences);

    private static readonly CSharpParseOptions ParseOptions =
        new(LanguageVersion.Latest, DocumentationMode.None, SourceCodeKind.Regular);

    private readonly SyntaxGate _gate = new();

    private int _compileCount;

    /// <summary>The global usings the game injects, mirrored by <c>player/GlobalUsings.cs</c>.</summary>
    public static string InjectedGlobalUsings => GlobalUsings;

    /// <summary>Compiles the player's files.</summary>
    /// <param name="files">Everything in <c>player/Scripts</c>.</param>
    /// <param name="techs">What the player owns; drives the gate.</param>
    /// <returns>Bytes to run, or the reasons why not.</returns>
    public CompileOutcome Compile(IReadOnlyList<ScriptFile> files, TechState techs)
    {
        ArgumentNullException.ThrowIfNull(files);
        ArgumentNullException.ThrowIfNull(techs);

        if (files.Count == 0)
        {
            return new CompileOutcome
            {
                Errors = [$"There is no {ScriptFile.EntryFileName} in your scripts folder."],
            };
        }

        var (included, gate) = SelectFiles(files, techs);
        if (gate.Count > 0)
        {
            return new CompileOutcome { Gate = gate };
        }

        var assemblyName = $"PlayerScript{Interlocked.Increment(ref _compileCount)}";
        var playerTrees = included.Select(ToSyntaxTree).ToArray();
        var usingsTree = CSharpSyntaxTree.ParseText(
            SourceText.From(GlobalUsings, Encoding.UTF8),
            ParseOptions,
            GlobalUsingsFileName);

        var options = new CSharpCompilationOptions(
            OutputKind.ConsoleApplication,
            optimizationLevel: OptimizationLevel.Debug,
            nullableContextOptions: NullableContextOptions.Enable,
            allowUnsafe: false,
            platform: Platform.AnyCpu);

        var compilation = CSharpCompilation.Create(
            assemblyName,
            [usingsTree, .. playerTrees],
            RuntimeReferences.Value,
            options);

        var gateDiagnostics = _gate.Check(compilation, playerTrees, techs);
        if (gateDiagnostics.Count > 0)
        {
            return new CompileOutcome { AssemblyName = assemblyName, Gate = gateDiagnostics };
        }

        // Diagnostics come from the untouched trees, so every line and column is exactly what the
        // player wrote.
        var diagnostics = compilation.GetDiagnostics();
        var errors = Format(diagnostics, DiagnosticSeverity.Error);
        var warnings = Format(diagnostics, DiagnosticSeverity.Warning);

        if (errors.Count > 0)
        {
            return new CompileOutcome { AssemblyName = assemblyName, Errors = errors, Warnings = warnings };
        }

        var emitting = WithCancellationChecks(compilation, playerTrees);

        using var peStream = new MemoryStream();
        using var pdbStream = new MemoryStream();

        var emit = emitting.Emit(
            peStream,
            pdbStream,
            options: new EmitOptions(debugInformationFormat: DebugInformationFormat.PortablePdb));

        if (!emit.Success)
        {
            // Should not happen: the untouched trees already compiled cleanly.
            return new CompileOutcome
            {
                AssemblyName = assemblyName,
                Errors = [.. Format(emit.Diagnostics, DiagnosticSeverity.Error)],
                Warnings = warnings,
            };
        }

        return new CompileOutcome
        {
            AssemblyName = assemblyName,
            Assembly = peStream.ToArray(),
            Pdb = pdbStream.ToArray(),
            Warnings = warnings,
        };
    }

    private static (IReadOnlyList<ScriptFile> Included, IReadOnlyList<GateDiagnostic> Gate) SelectFiles(
        IReadOnlyList<ScriptFile> files,
        TechState techs)
    {
        if (techs.Has(Tech.FilesAndNamespaces) || files.Count == 1)
        {
            return (files, []);
        }

        var extras = files.Where(static f => !f.IsEntryPoint).ToArray();
        if (extras.Length == 0)
        {
            return (files, []);
        }

        return ([], [.. extras.Select(f => SyntaxGate.ExtraFile(f.Name, techs))]);
    }

    private static SyntaxTree ToSyntaxTree(ScriptFile file) =>
        CSharpSyntaxTree.ParseText(
            SourceText.From(file.Text, Encoding.UTF8),
            ParseOptions,
            file.Path);

    private static CSharpCompilation WithCancellationChecks(
        CSharpCompilation compilation,
        IReadOnlyList<SyntaxTree> playerTrees)
    {
        var rewriter = new CancellationRewriter();
        var result = compilation;

        foreach (var tree in playerTrees)
        {
            var root = tree.GetRoot();
            var rewritten = rewriter.Visit(root);
            if (ReferenceEquals(rewritten, root))
            {
                continue;
            }

            // Rebuilt rather than WithRootAndOptions so the encoding survives: the emit needs it to
            // write source checksums into the PDB.
            var replacement = CSharpSyntaxTree.Create(
                (CSharpSyntaxNode)rewritten,
                ParseOptions,
                tree.FilePath,
                Encoding.UTF8);

            result = result.ReplaceSyntaxTree(tree, replacement);
        }

        return result;
    }

    private static List<string> Format(IEnumerable<Diagnostic> diagnostics, DiagnosticSeverity severity)
    {
        var result = new List<string>();

        foreach (var diagnostic in diagnostics)
        {
            if (diagnostic.Severity != severity || diagnostic.IsSuppressed)
            {
                continue;
            }

            var span = diagnostic.Location.GetLineSpan();
            var file = Path.GetFileName(span.Path);
            var line = span.StartLinePosition.Line + 1;
            var column = span.StartLinePosition.Character + 1;
            var kind = severity is DiagnosticSeverity.Error ? "error" : "warning";
            var where = string.IsNullOrEmpty(file) ? string.Empty : $"{file}({line},{column}): ";

            result.Add($"{where}{kind} {diagnostic.Id}: {diagnostic.GetMessage()}");

            if (severity is DiagnosticSeverity.Error && DiagnosticHints.For(diagnostic.Id) is { } hint)
            {
                result.Add($"    hint: {hint}");
            }
        }

        return result;
    }

    private static MetadataReference[] BuildReferences()
    {
        var byName = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        if (AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES") is string trusted)
        {
            foreach (var path in trusted.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
            {
                if (path.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
                {
                    byName.TryAdd(Path.GetFileNameWithoutExtension(path), path);
                }
            }
        }

        // Belt and braces: the SDK must be referenced even if the host was started oddly.
        var sdk = typeof(Farm).Assembly.Location;
        if (!string.IsNullOrEmpty(sdk))
        {
            byName[Path.GetFileNameWithoutExtension(sdk)] = sdk;
        }

        var references = new List<MetadataReference>(byName.Count);
        foreach (var path in byName.Values)
        {
            try
            {
                references.Add(MetadataReference.CreateFromFile(path));
            }
            catch (Exception ex) when (ex is IOException or BadImageFormatException or UnauthorizedAccessException)
            {
                // A native or otherwise unreadable file on the probing path. Skip it.
            }
        }

        return [.. references];
    }
}
