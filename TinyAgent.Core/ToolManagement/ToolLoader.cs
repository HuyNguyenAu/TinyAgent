using System.Diagnostics;
using System.Reflection;
using System.Runtime.Loader;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Emit;
using Microsoft.Extensions.Logging;

namespace TinyAgent.Core.ToolManagement;

public interface IToolLoader
{
    Task<IEnumerable<ITool>> LoadToolsFromDirectoryAsync(string directoryPath, string searchPattern, string compiledDirectoryPath, CancellationToken cancellationToken);
}

internal sealed class ToolLoader(ILogger<ToolLoader> logger) : IToolLoader
{
    private readonly string[] _ignoredFiles = ["ITool.cs", "BaseTool.cs", "ToolHelpers.cs", "ToolCatalog.cs"];
    private ToolAssemblyLoadContext? _currentContext;

    public async Task<IEnumerable<ITool>> LoadToolsFromDirectoryAsync(string directoryPath, string searchPattern, string compiledDirectoryPath, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(directoryPath))
        {
            throw new ArgumentException("A valid tool directory path must be provided.", nameof(directoryPath));
        }

        if (!Directory.Exists(directoryPath))
        {
            throw new ArgumentException($"Tool directory does not exist: {directoryPath}", nameof(directoryPath));
        }

        if (string.IsNullOrWhiteSpace(compiledDirectoryPath))
        {
            throw new ArgumentException("A valid tool compiled directory path must be provided.", nameof(compiledDirectoryPath));
        }

        Directory.CreateDirectory(compiledDirectoryPath);

        string[] toolFilePaths;
        
        try
        {
            toolFilePaths = Directory.GetFiles(directoryPath, searchPattern);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or PathTooLongException or DirectoryNotFoundException)
        {
            throw new LoadToolException($"Failed to access tool directory '{directoryPath}' with search pattern '{searchPattern}'.", ex);
        }

        List<string> errors = [];
        HashSet<string> failedToolNames = [];
        Stopwatch stopwatch = Stopwatch.StartNew();

        foreach (string toolFilePath in toolFilePaths)
        {
            string toolName = Path.GetFileNameWithoutExtension(toolFilePath);
            string dllPath = Path.Combine(compiledDirectoryPath, $"{toolName}.dll");

            if (!File.Exists(dllPath) || File.GetLastWriteTime(dllPath) < File.GetLastWriteTime(toolFilePath))
            {
                if (logger.IsEnabled(LogLevel.Information))
                {
                    logger.LogInformation("Compiling tool '{ToolFilePath}' to '{DllPath}'...", toolFilePath, dllPath);
                }

                try
                {
                    await CompileToolAsync(toolFilePath, dllPath, cancellationToken);
                }
                catch (Exception ex)
                {
                    errors.Add(ex.Message);
                    failedToolNames.Add(toolName);
                }
            }
        }

        // Unload previous context before creating a new one.
        // Note: This starts the unloading process. The actual collection happens when all references are gone.
        _currentContext?.Unload();
        _currentContext = new ToolAssemblyLoadContext();

        IEnumerable<ITool> tools = await LoadToolsFromCompiledDirectoryAsync(_currentContext, compiledDirectoryPath, failedToolNames, errors, cancellationToken);

        stopwatch.Stop();

        if (errors.Count > 0)
        {
            logger.LogWarning("Failed to load some tools:{NewLine}{Errors}", Environment.NewLine, string.Join(Environment.NewLine, errors));
        }

        if (logger.IsEnabled(LogLevel.Information))
        {
            logger.LogInformation("Loaded {ToolCount} tools from '{CompiledDirectoryPath}' in {ElapsedMilliseconds} s.", tools.Count(), compiledDirectoryPath, stopwatch.ElapsedMilliseconds / 1000.0);
        }

        return tools;
    }

    private async Task CompileToolAsync(string toolFilePath, string dllPath, CancellationToken cancellationToken)
    {
        if (_ignoredFiles.Contains(Path.GetFileName(toolFilePath)))
        {
            return;
        }

        string sourceCode = await File.ReadAllTextAsync(toolFilePath, cancellationToken);

        string[] usings = [
            "using System;",
            "using System.IO;",
            "using System.Linq;",
            "using System.Collections.Generic;",
            "using System.Text.Json;",
            "using System.Diagnostics;",
            "using System.Threading;",
            "using System.Threading.Tasks;",
            "using TinyAgent.Core.ToolManagement;",
            "using TinyAgent.Core.ToolManagement.Tools;"
        ];
        string sourceWithUsings = $"{string.Join(Environment.NewLine, usings)}{Environment.NewLine}{sourceCode}";
        string assemblyDirectory = Path.GetDirectoryName(typeof(object).Assembly.Location)
            ?? throw new LoadToolException("Unable to determine assembly directory for compilation references.");

        SyntaxTree syntaxTree = CSharpSyntaxTree.ParseText(sourceWithUsings, cancellationToken: cancellationToken);

        HashSet<string> locations =
        [
            typeof(object).Assembly.Location,
            typeof(Enumerable).Assembly.Location,
            typeof(ITool).Assembly.Location,
            typeof(ToolHelpers).Assembly.Location,
            typeof(System.Text.Json.JsonSerializer).Assembly.Location,
            typeof(Process).Assembly.Location,
            typeof(Console).Assembly.Location,
            typeof(Task).Assembly.Location,
            typeof(CancellationToken).Assembly.Location,
            typeof(File).Assembly.Location,
            Path.Combine(assemblyDirectory, "System.Runtime.dll"),
            Path.Combine(assemblyDirectory, "netstandard.dll")
        ];

        foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            if (!assembly.IsDynamic && !string.IsNullOrWhiteSpace(assembly.Location))
            {
                locations.Add(assembly.Location);
            }
        }

        IEnumerable<MetadataReference> references = locations.Select(location => MetadataReference.CreateFromFile(location));
        CSharpCompilation compilation = CSharpCompilation.Create(
            Path.GetFileNameWithoutExtension(dllPath),
            [syntaxTree],
            references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, optimizationLevel: OptimizationLevel.Release)
        );

        using MemoryStream compiledToolMemoryStream = new();
        EmitResult result = compilation.Emit(compiledToolMemoryStream, cancellationToken: cancellationToken);

        if (!result.Success)
        {
            string diagnosticText = string.Join(Environment.NewLine, result.Diagnostics.Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error));
            throw new InvalidOperationException($"Failed to compile tool '{toolFilePath}'. {diagnosticText}");
        }

        await File.WriteAllBytesAsync(dllPath, compiledToolMemoryStream.ToArray(), cancellationToken);
    }

    private async Task<IEnumerable<ITool>> LoadToolsFromCompiledDirectoryAsync(AssemblyLoadContext loadContext, string compiledDirectoryPath, HashSet<string> failedToolNames, List<string> errors, CancellationToken cancellationToken)
    {
        List<ITool> tools = [];
        IToolHelpers helpers = new ToolHelpers();

        foreach (string dllPath in Directory.GetFiles(compiledDirectoryPath, "*.dll"))
        {
            if (failedToolNames.Contains(Path.GetFileNameWithoutExtension(dllPath)))
            {
                logger.LogError("Skipping loading of tool '{DllPath}' due to previous compilation failure.", dllPath);
                continue;
            }

            try
            {
                using FileStream dllStream = new(dllPath, FileMode.Open, FileAccess.Read, FileShare.Read);
                Assembly assembly = loadContext.LoadFromStream(dllStream);

                IEnumerable<Type> toolTypes = assembly.GetTypes()
                    .Where(type => typeof(ITool).IsAssignableFrom(type) && !type.IsInterface && !type.IsAbstract);

                foreach (Type type in toolTypes)
                {
                    if (Activator.CreateInstance(type, helpers) is ITool tool)
                    {
                        tools.Add(tool);
                    }
                }
            }
            catch (Exception ex)
            {
                errors.Add($"Failed to load tool from '{dllPath}': {ex.Message}");
            }
        }

        return tools;
    }

    private sealed class ToolAssemblyLoadContext() : AssemblyLoadContext(isCollectible: true)
    {
        protected override Assembly? Load(AssemblyName assemblyName) => null;
    }
}

