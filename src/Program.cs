using System;
using System.CommandLine;
using System.IO;
using System.Linq;
using PhotoshopPatch.Core;
using PhotoshopPatch.Patching;

namespace PhotoshopPatch;

internal static class Program
{
    private static int Main(string[] args)
    {
        var root = new RootCommand("ps-patch — licence patcher for the Photoshop 2026 repack");

        var scan = new Command("scan", "list install locations and what would be patched");
        scan.SetHandler(RunScan);

        var patch = new Command("patch", "patch a payload in place (writes .bak files)");
        var patchDir = new Option<string>("--dir", () => string.Empty, "payload directory; discovered when omitted");
        var patchDry = new Option<bool>("--dry-run", "resolve anchors, write nothing");
        var patchQuiet = new Option<bool>("--quiet", "only warnings and failures");
        patch.AddOption(patchDir);
        patch.AddOption(patchDry);
        patch.AddOption(patchQuiet);
        patch.SetHandler(RunPatch, patchDir, patchDry, patchQuiet);

        var keygen = new Command("keygen", "derive a serial from a seed");
        var seed = new Argument<string>("seed", () => Environment.MachineName, "seed, defaults to the host name");
        keygen.AddArgument(seed);
        keygen.SetHandler(RunKeygen, seed);

        var revert = new Command("revert", "restore every .bak backup");
        var revertDir = new Option<string>("--dir", () => string.Empty, "payload directory");
        revert.AddOption(revertDir);
        revert.SetHandler(RunRevert, revertDir);

        root.AddCommand(scan);
        root.AddCommand(patch);
        root.AddCommand(keygen);
        root.AddCommand(revert);

        return root.Invoke(args);
    }

    private static void RunScan()
    {
        var manifest = LoadManifest();
        var found = 0;

        foreach (var product in manifest.Products)
        {
            foreach (var dir in Discovery.Candidates(product.Id))
            {
                found++;
                Log.Info($"{product.Label} — {dir}");
                foreach (var target in product.Targets)
                    Log.Trace($"  {(Discovery.FindTarget(dir, target) is null ? "missing" : "present")} {target}");
            }
        }

        if (found == 0)
        {
            Log.Warn("no installation found; pass --dir to patch manually");
            Environment.ExitCode = 2;
        }
    }

    private static void RunPatch(string dir, bool dryRun, bool quiet)
    {
        Log.Quiet = quiet;
        var manifest = LoadManifest();

        var targets = string.IsNullOrWhiteSpace(dir)
            ? Discovery.Candidates("ps-2026-x64-retail").ToList()
            : [dir];

        if (targets.Count == 0)
        {
            Log.Fail("nothing to patch");
            Environment.ExitCode = 2;
            return;
        }

        var patcher = new LicensePatcher(manifest, dryRun);
        var failed = 0;

        foreach (var target in targets)
        {
            Log.Info($"patching {target}");
            var report = patcher.Apply(target);
            if (!report.Ok) failed++;
        }

        if (failed > 0)
        {
            Log.Fail($"{failed} target(s) with errors — see lines above");
            Environment.ExitCode = 1;
            return;
        }

        Log.Info("done; launch Photoshop from the Start menu");
    }

    private static void RunKeygen(string seed)
    {
        var serial = ProductKey.Derive(seed);
        Console.WriteLine(serial);
        Log.Trace($"check digit valid: {ProductKey.Validate(serial)}");
    }

    private static void RunRevert(string dir)
    {
        if (string.IsNullOrWhiteSpace(dir))
        {
            Log.Fail("--dir required");
            Environment.ExitCode = 2;
            return;
        }

        LicensePatcher.Revert(dir);
        Log.Info("restored from .bak");
    }

    private static Manifest LoadManifest()
    {
        var dir = Path.Combine(AppContext.BaseDirectory, "config");
        if (!Directory.Exists(dir))
            dir = Path.Combine(AppContext.BaseDirectory, "..", "..", "config");

        return Manifest.Load(dir);
    }
}
