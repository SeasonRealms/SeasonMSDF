// Copyright (c) SeasonEngine and contributors.
// Licensed under the MIT License.
// https://github.com/SeasonRealms/SeasonMSDF

#pragma warning disable CA2255

namespace Season.MSDF.MsdfGen;

internal static class MsdfGenNativeResolver
{
    static readonly HashSet<string> ManagedLibraries =
    [
        "msdfgen-ext"
    ];

    static readonly Dictionary<string, IntPtr> Handles = new(StringComparer.OrdinalIgnoreCase);

    [ModuleInitializer]
    public static void Init()
    {
        if (!OperatingSystem.IsWindows())
            return;

        NativeLibrary.SetDllImportResolver(typeof(MsdfGenNativeResolver).Assembly, Resolve);
    }

    static IntPtr Resolve(string libraryName, Assembly assembly, DllImportSearchPath? searchPath)
    {
        if (!ManagedLibraries.Contains(libraryName))
            return IntPtr.Zero;

        lock (Handles)
        {
            if (Handles.TryGetValue(libraryName, out IntPtr cached) && cached != IntPtr.Zero)
                return cached;

            foreach (string nativeDir in EnumerateNativeDirectories())
            {
                IntPtr handle = TryLoadFromDirectory(libraryName, nativeDir, assembly, searchPath);
                if (handle != IntPtr.Zero)
                {
                    Handles[libraryName] = handle;
                    return handle;
                }
            }
        }

        return IntPtr.Zero;
    }

    static IEnumerable<string> EnumerateNativeDirectories()
    {
        string arch = RuntimeInformation.ProcessArchitecture switch
        {
            Architecture.X64 => "x64",
            Architecture.Arm64 => "arm64",
            _ => RuntimeInformation.ProcessArchitecture.ToString().ToLowerInvariant()
        };

        string rid = $"win-{arch}";
        string baseDir = AppContext.BaseDirectory;
        yield return Path.Combine(baseDir, "runtimes", rid, "native");

        string assemblyDir = Path.GetDirectoryName(typeof(MsdfGenNativeResolver).Assembly.Location) ?? string.Empty;
        if (!string.IsNullOrEmpty(assemblyDir))
        {
            yield return Path.Combine(assemblyDir, "runtimes", rid, "native");
            yield return Path.Combine(assemblyDir, "..", "..", "..", "runtimes", rid, "native");
        }
    }

    static IntPtr TryLoadFromDirectory(string libraryName, string nativeDir, Assembly assembly, DllImportSearchPath? searchPath)
    {
        if (string.IsNullOrWhiteSpace(nativeDir))
            return IntPtr.Zero;

        string fullDir;
        try
        {
            fullDir = Path.GetFullPath(nativeDir);
        }
        catch
        {
            return IntPtr.Zero;
        }

        if (!Directory.Exists(fullDir))
            return IntPtr.Zero;

        string dllPath = Path.Combine(fullDir, $"{libraryName}.dll");
        if (!File.Exists(dllPath))
            return IntPtr.Zero;

        if (!NativeLibrary.TryLoad(dllPath, assembly, searchPath, out IntPtr handle))
            return IntPtr.Zero;

        Handles[libraryName] = handle;
        return handle;
    }
}

#pragma warning restore CA2255
