
using System;
using System.Collections.Generic;
using System.Reflection;
using NLua;
using RectangleVideoEditor.Models;
using RectangleVideoEditor.Validation;

namespace RectangleVideoEditor.Scripting;

/// <summary>
/// Registers and manages lazy-loaded Lua libraries in a Lua environment.
/// </summary>
public class LuaLibraryRegistrar
{
    private readonly Lua _lua;
    private readonly Func<ResolvedScriptPack, LoadedScriptPackLibraries?> _getLibraries;

    // Maps each loaded ScriptPack to its library scripts.
    private readonly Dictionary<
        LoadedScriptPackLibraries,
        Dictionary<string, LoadedLibraryScript>
    > _librariesByPack = new();

    // Tracks which ScriptPack owns the code currently being executed.
    private readonly Stack<LoadedScriptPackLibraries> _packContextStack = new();

    // Stores libraries that have already been initialized.
    private readonly Dictionary<string, LuaTable> _loadedLibraries =
        new(StringComparer.Ordinal);

    // Tracks libraries currently being initialized.
    private readonly HashSet<string> _loadingLibraries =
        new(StringComparer.Ordinal);

    public LuaLibraryRegistrar(
    Lua lua,
    LoadedScriptPackLibraries currentPack,
    ScriptPackRuntimeCatalog runtimeCatalog)
    : this(lua, currentPack, CreateRuntimeLibraryResolver(runtimeCatalog))
    {
    }

    public LuaLibraryRegistrar(
        Lua lua,
        LoadedScriptPackLibraries currentPack,
        Func<ResolvedScriptPack, LoadedScriptPackLibraries?> getLibraries)
    {
        _lua = lua ?? throw new ArgumentNullException(nameof(lua));
        _getLibraries = getLibraries
            ?? throw new ArgumentNullException(nameof(getLibraries));

        ArgumentNullException.ThrowIfNull(currentPack);

        if (!currentPack.IsValid)
        {
            throw new InvalidOperationException(
                "Cannot register libraries from an invalid ScriptPack."
            );
        }

        // Initially, the effect's own ScriptPack is the current context.
        _packContextStack.Push(currentPack);

        // Make the current ScriptPack's libraries available.
        RegisterPackLibraries(currentPack);

        RegisterRequireFunction();
    }

    private static Func<ResolvedScriptPack, LoadedScriptPackLibraries?>
        CreateRuntimeLibraryResolver(ScriptPackRuntimeCatalog runtimeCatalog)
    {
        ArgumentNullException.ThrowIfNull(runtimeCatalog);

        return resolvedDependency =>
        {
            var metadata = resolvedDependency.Metadata;

            if (metadata == null)
                return null;

            if (!runtimeCatalog.TryGetPack(
                metadata.Id,
                metadata.Version,
                out LoadedScriptPackRuntime? dependencyRuntime) ||
                dependencyRuntime == null)
            {
                return null;
            }

            if (!ReferenceEquals(dependencyRuntime.Pack, resolvedDependency))
                return null;

            return dependencyRuntime.Libraries;
        };
    }

    /// <summary>
    /// Loads a library and returns its Lua table.
    /// Called by Lua through skare.require().
    /// </summary>
    public LuaTable Require(string libraryName)
    {
        if (string.IsNullOrWhiteSpace(libraryName))
        {
            throw new ArgumentException(
                "The library name cannot be empty.",
                nameof(libraryName)
            );
        }

        string[] segments = libraryName.Split('.');

        if (segments.Length < 2)
        {
            throw new InvalidOperationException(
                "Library names must include a pack alias. " +
                "For example: 'self.TextTools'."
            );
        }

        foreach (string segment in segments)
        {
            if (!LuaIdentifierValidator.IsValid(segment))
            {
                throw new InvalidOperationException(
                    $"Invalid library namespace segment '{segment}'."
                );
            }
        }

        string packAlias = segments[0];
        string libraryPath = string.Join(".", segments, 1, segments.Length - 1);

        // Identify the ScriptPack whose code is currently executing.
        LoadedScriptPackLibraries currentOwner = _packContextStack.Peek();

        // Resolve the requested ScriptPack relative to that owner.
        LoadedScriptPackLibraries loadedPack;

        if (packAlias == "self")
        {
            loadedPack = currentOwner;
        }
        else
        {
            if (!currentOwner.Pack.ResolvedDependencies.TryGetValue(
                packAlias,
                out ResolvedScriptPack? resolvedDependency))
            {
                throw new InvalidOperationException(
                    $"'{packAlias}' is not a declared dependency of " +
                    $"ScriptPack '{currentOwner.Pack.Metadata?.Name}'."
                );
            }

            loadedPack = _getLibraries(resolvedDependency)
            ?? throw new InvalidOperationException(
                $"The libraries for dependency '{packAlias}' are unavailable."
            );

            if (!ReferenceEquals(loadedPack.Pack, resolvedDependency))
            {
                throw new InvalidOperationException(
                    $"The libraries found for dependency '{packAlias}' " +
                    "do not match the resolved dependency."
                );
            }

            if (!loadedPack.IsValid)
            {
                throw new InvalidOperationException(
                    $"The dependency '{packAlias}' has invalid or unavailable libraries."
                );
            }

            RegisterPackLibraries(loadedPack);
        }

        // Find the library inside the selected ScriptPack.
        if (!_librariesByPack.TryGetValue(
            loadedPack,
            out Dictionary<string, LoadedLibraryScript>? packLibraries))
        {
            throw new InvalidOperationException(
                "Libraries for the requested ScriptPack are unavailable."
            );
        }

        if (!packLibraries.TryGetValue(
            libraryPath,
            out LoadedLibraryScript? library))
        {
            throw new InvalidOperationException(
                $"Library '{libraryPath}' does not exist in ScriptPack " +
                $"'{loadedPack.Pack.Metadata?.Name}'."
            );
        }

        string cacheKey =
            $"{loadedPack.Pack.Metadata!.Id}@" +
            $"{loadedPack.Pack.Metadata.Version}:{libraryPath}";

        // Return the existing table if the library was already loaded.
        if (_loadedLibraries.TryGetValue(cacheKey, out LuaTable? cachedTable))
            return cachedTable;

        // Detect circular library dependencies.
        if (!_loadingLibraries.Add(cacheKey))
        {
            throw new InvalidOperationException(
                $"Circular library dependency detected while loading '{libraryName}'."
            );
        }

        try
        {
            // Execute the library in the context of the ScriptPack that owns it.
            _packContextStack.Push(loadedPack);

            object[] results;

            try
            {
                results = _lua.DoString(library.SourceCode);
            }
            finally
            {
                // Restore the previous ScriptPack context.
                _packContextStack.Pop();
            }

            if (results.Length != 1 || results[0] is not LuaTable libraryTable)
            {
                throw new InvalidOperationException(
                    $"Library '{libraryName}' must return exactly one Lua table."
                );
            }

            _loadedLibraries.Add(cacheKey, libraryTable);

            return libraryTable;
        }
        finally
        {
            _loadingLibraries.Remove(cacheKey);
        }
    }

    private void RegisterPackLibraries(LoadedScriptPackLibraries loadedPack)
    {
        if (_librariesByPack.ContainsKey(loadedPack))
            return;

        var libraries = new Dictionary<string, LoadedLibraryScript>(
            StringComparer.Ordinal
        );

        foreach (LoadedLibraryScript library in loadedPack.Libraries)
        {
            string namespacePath = string.Join(
                ".",
                library.NamespaceSegments
            );

            if (!libraries.TryAdd(namespacePath, library))
            {
                throw new InvalidOperationException(
                    $"Duplicate library namespace '{namespacePath}' " +
                    $"in ScriptPack '{loadedPack.Pack.Metadata?.Name}'."
                );
            }
        }

        _librariesByPack.Add(loadedPack, libraries);
    }

    private void RegisterRequireFunction()
    {
        LuaTable luaSkare = _lua.GetTable("skare")
            ?? throw new InvalidOperationException(
                "The global 'skare' table has not been initialized."
            );

        MethodInfo method = typeof(LuaLibraryRegistrar).GetMethod(
            nameof(Require),
            BindingFlags.Public | BindingFlags.Instance
        )!;

        _lua.RegisterFunction("skare.require", this, method);
    }
}
