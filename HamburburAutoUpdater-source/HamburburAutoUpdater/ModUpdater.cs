using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using BepInEx;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace HamburburAutoUpdater;

internal enum InstallOutcome
{
    Failed,
    Installed,
    Deferred,
}

internal static class ModUpdater
{
    private const long MinimumAssemblySize = 1024 * 1024;

    internal static string ReadInstalledVersion()
    {
        try
        {
            Assembly hamburburAssembly = typeof(hamburbur.Plugin).Assembly;
            Type     constantsType     = hamburburAssembly.GetType("hamburbur.Constants");

            FieldInfo versionField = constantsType?.GetField("PluginVersion",
                    BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy);

            if (versionField?.GetRawConstantValue() is string version && version.Length > 0)
                return version;
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"[{Constants.Name}] Could not read the installed version: {exception.Message}");
        }

        return null;
    }

    internal static string GetInstalledAssemblyPath()
    {
        try
        {
            string location = typeof(hamburbur.Plugin).Assembly.Location;

            if (!string.IsNullOrEmpty(location) && File.Exists(location))
                return location;
        }
        catch (Exception)
        {
        }

        string fallback = Path.Combine(Paths.PluginPath, Constants.ReleaseAssetName);

        return File.Exists(fallback) ? fallback : null;
    }

    internal static Version ParseVersion(string rawVersion)
    {
        if (string.IsNullOrWhiteSpace(rawVersion))
            return null;

        string text = rawVersion.Trim();

        if (text.StartsWith("v", StringComparison.OrdinalIgnoreCase))
            text = text.Substring(1);

        int suffixStart = text.IndexOfAny(['-', '+', ' ']);

        if (suffixStart >= 0)
            text = text.Substring(0, suffixStart);

        string[] parts   = text.Split('.');
        int[]    numbers = new int[3];

        for (int index = 0; index < numbers.Length && index < parts.Length; index++)
            if (!int.TryParse(parts[index], out numbers[index]))
                return null;

        return new Version(numbers[0], numbers[1], numbers[2]);
    }

    internal static GitHubAsset FindAsset(GitHubRelease release)
    {
        if (release?.assets == null)
            return null;

        foreach (GitHubAsset asset in release.assets)
            if (string.Equals(asset.name, Constants.ReleaseAssetName, StringComparison.OrdinalIgnoreCase))
                return asset;

        foreach (GitHubAsset asset in release.assets)
            if (asset.name != null && asset.name.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
                return asset;

        return null;
    }

    internal static string GetCacheDirectory()
    {
        string gameRoot = string.IsNullOrEmpty(Paths.GameRootPath) ? Paths.PluginPath : Paths.GameRootPath;

        return Path.Combine(Path.Combine(gameRoot, "hamburbur"), "UpdateCache");
    }

    internal static string ComputeFileHash(string path)
    {
        using SHA256 sha256 = SHA256.Create();
        using FileStream stream = File.OpenRead(path);

        byte[] hash = sha256.ComputeHash(stream);

        StringBuilder builder = new(hash.Length * 2);

        foreach (byte value in hash)
            builder.Append(value.ToString("x2"));

        return builder.ToString();
    }

    internal static bool MatchesDigest(string path, string digest)
    {
        if (string.IsNullOrEmpty(digest))
            return false;

        string expected = digest.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase)
                                  ? digest.Substring("sha256:".Length)
                                  : digest;

        return string.Equals(ComputeFileHash(path), expected, StringComparison.OrdinalIgnoreCase);
    }

    internal static bool LooksLikeAssembly(string path, out string error)
    {
        error = null;

        try
        {
            FileInfo info = new(path);

            if (!info.Exists || info.Length < MinimumAssemblySize)
            {
                error = "The downloaded file is too small.";

                return false;
            }

            using FileStream stream = File.OpenRead(path);

            int first = stream.ReadByte();
            int second = stream.ReadByte();

            if (first != 'M' || second != 'Z')
            {
                error = "The downloaded file is not a Windows assembly.";

                return false;
            }

            return true;
        }
        catch (Exception exception)
        {
            error = exception.Message;

            return false;
        }
    }

    internal static InstallOutcome TryInstall(string sourcePath, string targetPath, out string message)
    {
        try
        {
            string directory = Path.GetDirectoryName(targetPath);

            if (!string.IsNullOrEmpty(directory))
                Directory.CreateDirectory(directory);

            File.Copy(sourcePath, targetPath, true);

            message = "hamburbur is updated. Restart the game to load the new version.";

            return InstallOutcome.Installed;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
        }

        if (Application.platform != RuntimePlatform.WindowsPlayer)
        {
            message = $"hamburbur is saved to {sourcePath}. Copy it over {targetPath} by hand.";

            return InstallOutcome.Failed;
        }

        try
        {
            string scriptPath = WriteDeferredInstallScript(sourcePath, targetPath);

            Process.Start(new ProcessStartInfo("cmd.exe", "/c \"" + scriptPath + "\"")
            {
                    CreateNoWindow  = true,
                    UseShellExecute  = false,
                    WindowStyle      = ProcessWindowStyle.Hidden,
                    WorkingDirectory = Path.GetDirectoryName(scriptPath),
            });

            message = "hamburbur update is ready. It installs when you close the game.";

            return InstallOutcome.Deferred;
        }
        catch (Exception exception)
        {
            Debug.LogError($"[{Constants.Name}] Could not start the update script: {exception}");

            message = $"Could not replace hamburbur.dll. Copy {sourcePath} over {targetPath} by hand.";

            return InstallOutcome.Failed;
        }
    }

    private static string WriteDeferredInstallScript(string sourcePath, string targetPath)
    {
        string directory = GetCacheDirectory();
        Directory.CreateDirectory(directory);

        string scriptPath = Path.Combine(directory, "apply-update.cmd");

        string script =
                "@echo off\r\n" +
                ":wait\r\n" +
                $"tasklist /fi \"imagename eq {Constants.GameProcessName}\" 2>nul | find /i \"{Constants.GameProcessName}\" >nul\r\n" +
                "if not errorlevel 1 (\r\n" +
                "  ping -n 3 127.0.0.1 >nul\r\n" +
                "  goto wait\r\n" +
                ")\r\n" +
                $"copy /y \"{sourcePath}\" \"{targetPath}\" >nul 2>&1\r\n" +
                "if errorlevel 1 goto done\r\n" +
                $"del \"{sourcePath}\" >nul 2>&1\r\n" +
                ":done\r\n" +
                "(goto) 2>nul & del \"%~f0\"\r\n";

        File.WriteAllText(scriptPath, script, Encoding.ASCII);

        return scriptPath;
    }

    internal static void DeleteCachedDownload(string path)
    {
        try
        {
            if (File.Exists(path))
                File.Delete(path);
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"[{Constants.Name}] Could not delete {path}: {exception.Message}");
        }
    }
}
