using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Win32;

namespace PhotoshopPatch.Core;

/// <summary>
/// Locates an installed payload. Registry first (that is where the installer records it),
/// then the two default Program Files shapes. Nothing is written here.
/// </summary>
public static class Discovery
{
    private const string UninstallKey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall";

    public static IEnumerable<string> Candidates(string productId)
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var root in Roots())
        {
            var direct = Path.Combine(root, "Adobe", "Adobe Photoshop 2026");
            if (seen.Add(direct) && Directory.Exists(direct)) yield return direct;
        }

        foreach (var fromRegistry in RegistryCandidates(productId))
            if (seen.Add(fromRegistry) && Directory.Exists(fromRegistry))
                yield return fromRegistry;
    }

    private static IEnumerable<string> Roots()
    {
        yield return Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
        yield return Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
    }

    private static IEnumerable<string> RegistryCandidates(string productId)
    {
        if (!OperatingSystem.IsWindows()) yield break;

        foreach (var hive in new[] { RegistryHive.LocalMachine, RegistryHive.CurrentUser })
        {
            using var baseKey = RegistryKey.OpenBaseKey(hive, RegistryView.Registry64);
            using var uninstall = baseKey.OpenSubKey(UninstallKey);
            if (uninstall is null) continue;

            foreach (var name in uninstall.GetSubKeyNames())
            {
                if (!name.Contains("Photoshop", StringComparison.OrdinalIgnoreCase)) continue;

                using var entry = uninstall.OpenSubKey(name);
                var location = entry?.GetValue("InstallLocation") as string;
                if (string.IsNullOrWhiteSpace(location)) continue;

                var normalised = location.TrimEnd('\\', '/');
                if (Directory.Exists(normalised)) yield return normalised;
            }
        }
    }

    public static string? FindTarget(string directory, string fileName)
    {
        var direct = Path.Combine(directory, fileName);
        if (File.Exists(direct)) return direct;

        try
        {
            foreach (var hit in Directory.EnumerateFiles(directory, fileName, SearchOption.AllDirectories))
                return hit;
        }
        catch (UnauthorizedAccessException)
        {
            // protected subfolder, the direct probe above is all we get
        }

        return null;
    }
}
