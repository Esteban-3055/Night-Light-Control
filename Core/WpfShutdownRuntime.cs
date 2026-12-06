using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;

namespace NightLightControl.Core;

public static class WpfShutdownRuntime
{
    private const string LibraryName = "vcruntime140_cor3.dll";

    public static void Load(string? cacheRoot = null)
    {
        using var resource = typeof(WpfShutdownRuntime).Assembly.GetManifestResourceStream("NightLightControl.WpfShutdownRuntime");
        if (resource == null) return; // Framework-dependent builds use the shared WPF runtime.

        using var buffer = new MemoryStream();
        resource.CopyTo(buffer);
        byte[] bytes = buffer.ToArray();
        byte[] hash = SHA256.HashData(bytes);
        string folder = Path.Combine(cacheRoot ?? Path.Combine(Settings.Folder, "runtime"), Convert.ToHexString(hash));
        Directory.CreateDirectory(folder);
        string path = Path.Combine(folder, LibraryName);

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
