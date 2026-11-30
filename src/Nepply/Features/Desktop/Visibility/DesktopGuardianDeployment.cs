using System.Diagnostics;
using System.IO;
using System.Reflection;

namespace Nepply.Services;

/// <summary>Deploys only the bundled unpackaged guardian; never accepts executable paths from settings.</summary>
internal static class DesktopGuardianDeployment
{
    // NativeAOT guardian is ~1-3 MiB; allow generous headroom for debug/instrumented QA builds while rejecting bloat.
    internal const long MaximumGuardianBytes = 32L * 1024 * 1024;

    internal static Task<IDesktopGuardianSession> StartAsync(CancellationToken cancellation) => Task.Run(async () =>
    {
        if (ProcessPackageIdentity.IsPackaged)
            throw new InvalidOperationException("Packaged editions use window visibility and do not deploy the external Desktop guardian.");
        string source = Path.Combine(AppContext.BaseDirectory, "guardian", "Nepply.DesktopGuardian.exe");
        // Serialize deployment with the previous helper's entire recovery lifetime.
        // Do not hold a thread-affine mutex across await.
        using (DesktopGuardianFence.Acquire(TimeSpan.FromSeconds(15)))
        {
            cancellation.ThrowIfCancellationRequested();
            string expected = typeof(DesktopGuardianDeployment).Assembly.GetCustomAttribute<AssemblyFileVersionAttribute>()?.Version ?? "";
            ValidateExecutable(source, expected);
        }
        return (IDesktopGuardianSession)await DesktopGuardianConnection.StartAsync(source, cancellation, DesktopVisibilityLease.JournalPath).ConfigureAwait(false);
    }, cancellation);

    internal static void ValidateExecutable(string path, string expectedFileVersion)
    {
        ValidateAncestors(path);
        var file = new FileInfo(path);
        if (!file.Exists || file.Length is <= 0 or > MaximumGuardianBytes || (file.Attributes & FileAttributes.Directory) != 0)
            throw new IOException("Desktop guardian payload is missing or invalid.");
        if (string.IsNullOrWhiteSpace(expectedFileVersion) || FileVersionInfo.GetVersionInfo(path).FileVersion != expectedFileVersion)
            throw new IOException("Desktop guardian version does not match this application.");
    }

    internal static void ValidateAncestors(string path)
    {
        for (string? current = Path.GetFullPath(path); current is not null; current = Path.GetDirectoryName(current))
            if ((File.Exists(current) || Directory.Exists(current)) && (File.GetAttributes(current) & FileAttributes.ReparsePoint) != 0)
                throw new IOException("Desktop guardian paths must not contain links.");
    }
}
