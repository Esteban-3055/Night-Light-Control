using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;

namespace NightLightControl.Core;

public static class WpfShutdownRuntime
{
    private static readonly string[] LibraryNames =
    [
        "vcruntime140_cor3.dll", "D3DCompiler_47_cor3.dll",
        "PresentationNative_cor3.dll", "wpfgfx_cor3.dll", "PenImc_cor3.dll"
    ];

    public static void Load(string? cacheRoot = null)
    {
        var assembly = typeof(WpfShutdownRuntime).Assembly;
        if (Array.Find(assembly.GetManifestResourceNames(), n => n.StartsWith("NightLightControl.WpfShutdownRuntime.", StringComparison.Ordinal)) == null)
            return; // Framework-dependent builds use the shared WPF runtime.
        foreach (string library in LibraryNames)
        {
            using var resource = assembly.GetManifestResourceStream("NightLightControl.WpfShutdownRuntime." + library)
                ?? throw new InvalidDataException("Missing embedded WPF library: " + library);
            LoadLibrary(resource, library, cacheRoot);
        }
    }

    private static void LoadLibrary(Stream resource, string library, string? cacheRoot)
    {
        using var buffer = new MemoryStream();
        resource.CopyTo(buffer);
        byte[] bytes = buffer.ToArray();
        byte[] hash = SHA256.HashData(bytes);
        string folder = Path.Combine(cacheRoot ?? Path.Combine(Settings.Folder, "runtime"), Convert.ToHexString(hash));
        Directory.CreateDirectory(folder);
        string path = Path.Combine(folder, library);

        if (!Matches(path, hash))
        {
            string temporary = Path.Combine(folder, Guid.NewGuid().ToString("N") + ".tmp");
            try
            {
                File.WriteAllBytes(temporary, bytes);
                try { File.Move(temporary, path, overwrite: true); }
                catch (IOException) when (Matches(path, hash)) { } // Another process populated the cache.
            }
            finally { File.Delete(temporary); }
        }

        // Keep the native module loaded through WPF's process-exit callbacks.
        NativeLibrary.Load(path);
    }

    private static bool Matches(string path, byte[] hash)
    {
        try
        {
            using var file = File.OpenRead(path);
            return CryptographicOperations.FixedTimeEquals(SHA256.HashData(file), hash);
        }
        catch (FileNotFoundException) { return false; }
    }
}
