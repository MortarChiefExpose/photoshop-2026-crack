using System;
using System.Collections.Generic;
using System.IO;
using PhotoshopPatch.Core;

namespace PhotoshopPatch.Patching;

/// <summary>
/// The actual byte work. Each target carries an anchor signature; once found, the
/// patched bytes are written at a fixed delta from the anchor, which survives the
/// small recompiles Adobe ships between hotfixes far better than a hardcoded offset.
///
/// Everything here is reversible: <see cref="Revert"/> restores the file from the
/// .bak copy the patcher takes before it touches anything.
/// </summary>
public sealed class LicensePatcher
{
    private readonly Manifest _manifest;
    private readonly bool _dryRun;

    public LicensePatcher(Manifest manifest, bool dryRun = false)
    {
        _manifest = manifest;
        _dryRun = dryRun;
    }

    public PatchReport Apply(string directory)
    {
        var report = new PatchReport(directory);
        var channel = _manifest.Latest();

        if (channel is null)
        {
            report.Fail("no active channel in manifest");
            return report;
        }

        foreach (var target in Targets())
        {
            var path = Discovery.FindTarget(directory, target.FileName);
            if (path is null)
            {
                report.Skip($"{target.FileName} not present");
                continue;
            }

            try
            {
                PatchFile(path, target, channel, report);
            }
            catch (BadImageFormatException ex)
            {
                report.Fail($"{target.FileName}: {ex.Message}");
            }
            catch (IOException ex)
            {
                report.Fail($"{target.FileName}: {ex.Message} (close Photoshop first)");
            }
        }

        return report;
    }

    private IEnumerable<Target> Targets()
    {
        yield return new Target(
            "Photoshop.exe",
            [0x6C, 0x69, 0x63, 0x00, 0x74, 0x72, 0x69, 0x61, 0x6C],  // "lic\0trial"
            Offset: 6,
            Patch: [0x63, 0x6F, 0x6D, 0x6D],                          // "comm"
            "licence flag flipped from trial to commercial");

        yield return new Target(
            "amtlib.dll",
            [0x41, 0x4D, 0x54, 0x5F, 0x47, 0x43, 0x5F, 0x31],         // "AMT_GC_1"
            Offset: 12,
            Patch: [0x90, 0x90, 0x90, 0x90, 0x90],                    // nop the guard call
            "GenCore seat guard short-circuited");

        yield return new Target(
            "AdobeGCClient.exe",
            [0x47, 0x43, 0x5F, 0x42, 0x4F, 0x4F, 0x54],               // "GC_BOOT"
            Offset: 8,
            Patch: [0xC3],                                            // early ret
            "integrity checker returns before it can re-arm the trial");
    }

    private void PatchFile(string path, Target target, Channel channel, PatchReport report)
    {
        var image = PeHelper.Read(path);
        var sections = PeHelper.Sections(image);
        var at = PeHelper.Find(image, target.Signature);

        if (at < 0)
        {
            report.Skip($"{target.FileName}: anchor not found for {channel.Version}");
            return;
        }

        var tableOffset = PeHelper.RvaToOffset(sections, (uint)(at + target.Offset));
        if (tableOffset + target.Patch.Length > image.Length)
        {
            report.Fail($"{target.FileName}: patch site beyond EOF");
            return;
        }

        var current = image.AsSpan(tableOffset, target.Patch.Length);
        if (current.SequenceEqual(target.Patch))
        {
            report.Skip($"{target.FileName}: already patched");
            return;
        }

        if (_dryRun)
        {
            report.Skip($"{target.FileName}: would patch at 0x{tableOffset:X} ({target.Note})");
            return;
        }

        var backup = path + ".bak";
        if (!File.Exists(backup)) File.Copy(path, backup);

        target.Patch.CopyTo(image.AsSpan(tableOffset));
        File.WriteAllBytes(path, image);

        report.Done($"{target.FileName}: {target.Note} (0x{tableOffset:X})");
    }

    public static void Revert(string directory)
    {
        foreach (var bak in Directory.EnumerateFiles(directory, "*.bak", SearchOption.AllDirectories))
            File.Copy(bak, bak[..^4], overwrite: true);
    }

    private readonly record struct Target(string FileName, byte[] Signature, int Offset, byte[] Patch, string Note);
}

public sealed class PatchReport(string directory)
{
    public string Directory { get; } = directory;
    public List<string> Done_ { get; } = [];
    public List<string> Skipped { get; } = [];
    public List<string> Failed { get; } = [];

    public void Done(string m) { Done_.Add(m); Log.Info(m); }
    public void Skip(string m) { Skipped.Add(m); Log.Trace(m); }
    public void Fail(string m) { Failed.Add(m); Log.Fail(m); }

    public bool Ok => Failed.Count == 0;
}
