using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace ScreenDraw;

static partial class AppUpdates
{
    const string InstallerSuffix = ".updater.exe";
    const string ReadyArg = "--update-ready=";
    const string HelperArg = "--update-helper=";
    static readonly string InstallErrorPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ScreenDraw", "update-error.txt");

    public static string? GetInstallError()
    {
        try { return File.ReadAllText(InstallErrorPath); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return null; }
    }

    static void SaveInstallError(Exception error)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(InstallErrorPath)!);
            File.WriteAllText(InstallErrorPath, error.Message);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }

    static string ExecutablePath()
    {
        string? path = Environment.ProcessPath;
        if (path == null || !Path.GetFileName(path).Equals("ScreenDraw.exe", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Run the published ScreenDraw.exe to install an update.");
        return path;
    }

    public static void LaunchInstaller(string package)
    {
        string exe = ExecutablePath();
        if (!string.Equals(exe + ".download", package, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Unexpected update path.");
        string helper = exe + InstallerSuffix;
        File.Copy(exe, helper, overwrite: true);
        try { using var installer = Start(helper, "--install-update", Environment.ProcessId.ToString()); }
        catch { DeleteIfPresent(helper); throw; }
    }

    public static bool TryInstall(string[] args)
    {
        if (args.Length != 2 || args[0] != "--install-update") return false;
        string? self = Environment.ProcessPath;
        if (self == null || !self.EndsWith("ScreenDraw.exe" + InstallerSuffix, StringComparison.OrdinalIgnoreCase) ||
            !int.TryParse(args[1], out int parentId))
            return true;

        string target = self[..^InstallerSuffix.Length];
        string package = target + ".download";
        string id = Guid.NewGuid().ToString("N");
        string backup = target + "." + id + ".bak";
        bool replaced = false;
        try
        {
            using var parent = FindProcess(parentId);
            if (parent != null && !parent.WaitForExit(20000))
                throw new IOException("The previous ScreenDraw instance did not exit.");
            using var ready = new EventWaitHandle(false, EventResetMode.ManualReset, EventName(id));
            File.Replace(package, target, backup, ignoreMetadataErrors: true);
            replaced = true;
            using var updated = Start(target, ReadyArg + id, HelperArg + Environment.ProcessId);
            if (!ready.WaitOne(TimeSpan.FromSeconds(15)))
            {
                if (!updated.HasExited) { updated.Kill(); updated.WaitForExit(); }
                throw new IOException("The updated application did not finish starting.");
            }
            DeleteIfPresent(backup);
            DeleteIfPresent(InstallErrorPath);
        }
        catch (Exception ex)
        {
            CrashLog.Write("Update installation failed", ex);
            SaveInstallError(ex);
            try
            {
                if (replaced) File.Replace(backup, target, null, ignoreMetadataErrors: true);
                using var restored = Start(target, HelperArg + Environment.ProcessId);
            }
            catch (Exception recovery) { CrashLog.Write("Update recovery failed", recovery); }
        }
        finally { DeleteIfPresent(package); }
        return true;
    }

    public static void SignalReady(string[] args)
    {
        var signal = args.FirstOrDefault(arg => arg.StartsWith(ReadyArg, StringComparison.Ordinal));
        if (signal != null && Guid.TryParseExact(signal[ReadyArg.Length..], "N", out var id)
            && EventWaitHandle.TryOpenExisting(EventName(id.ToString("N")), out var ready))
        {
            using (ready) ready.Set();
        }

        var helper = args.FirstOrDefault(arg => arg.StartsWith(HelperArg, StringComparison.Ordinal));
        if (helper != null && int.TryParse(helper[HelperArg.Length..], out int helperId))
        {
            string path = ExecutablePath() + InstallerSuffix;
            _ = Task.Run(() =>
            {
                using var process = FindProcess(helperId);
                if (process == null || process.WaitForExit(30000)) DeleteIfPresent(path);
            });
        }
    }

    static string EventName(string id) => @"Local\ScreenDraw.Update." + id;

    static Process? FindProcess(int id)
    {
        try { return Process.GetProcessById(id); }
        catch (ArgumentException) { return null; }
    }

    static Process Start(string path, params string[] args)
    {
        var info = new ProcessStartInfo(path) { UseShellExecute = false };
        foreach (var arg in args) info.ArgumentList.Add(arg);
        return Process.Start(info) ?? throw new IOException("Could not start ScreenDraw.");
    }

    public static void DeleteIfPresent(string path)
    {
        if (path.Length == 0) return;
        try { File.Delete(path); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }
}
