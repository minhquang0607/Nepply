using System.Diagnostics;
using System.IO;
using Nepply.Services;

internal static class DesktopGuardianDeploymentTests
{
    internal static void Run(string output, Action<string, bool> check)
    {
        string root = Path.Combine(output, "guardian-payload-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        string realExe = Environment.ProcessPath!;
        string realVersion = FileVersionInfo.GetVersionInfo(realExe).FileVersion!;
        string validCopy = Path.Combine(root, "Nepply.DesktopGuardian.exe");
        File.Copy(realExe, validCopy, true);

        bool accepted = false;
        try { DesktopGuardianDeployment.ValidateExecutable(validCopy, realVersion); accepted = true; }
        catch (IOException) { }
        check("Guardian deployment accepts regular executable with matching file version", accepted);

        bool rejectedMismatch = false;
        try { DesktopGuardianDeployment.ValidateExecutable(validCopy, "0.0.0.999"); }
        catch (IOException) { rejectedMismatch = true; }
        check("Guardian deployment rejects mismatched file version", rejectedMismatch);

        bool rejectedMissing = false;
        try { DesktopGuardianDeployment.ValidateExecutable(Path.Combine(root, "missing.exe"), realVersion); }
        catch (IOException) { rejectedMissing = true; }
        check("Guardian deployment rejects missing executable", rejectedMissing);

        string emptyFile = Path.Combine(root, "empty.exe");
        File.WriteAllBytes(emptyFile, []);
        bool rejectedEmpty = false;
        try { DesktopGuardianDeployment.ValidateExecutable(emptyFile, realVersion); }
        catch (IOException) { rejectedEmpty = true; }
        check("Guardian deployment rejects empty executable", rejectedEmpty);
    }
}
