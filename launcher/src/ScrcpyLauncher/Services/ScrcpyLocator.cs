using System.IO;

namespace ScrcpyLauncher.Services;

public static class ScrcpyLocator
{
    public static string? FindScrcpy()
    {
        var bundled = Path.Combine(AppContext.BaseDirectory, "scrcpy", "scrcpy.exe");
        if (File.Exists(bundled)) return bundled;

        return FindInPath("scrcpy.exe");
    }

    public static string? FindAdb(string? scrcpyPath)
    {
        if (!string.IsNullOrWhiteSpace(scrcpyPath))
        {
            var dir = Path.GetDirectoryName(scrcpyPath);
            if (!string.IsNullOrEmpty(dir))
            {
                var sibling = Path.Combine(dir, "adb.exe");
                if (File.Exists(sibling)) return sibling;
            }
        }

        var fromEnv = Environment.GetEnvironmentVariable("ADB");
        if (IsFile(fromEnv)) return fromEnv;

        return FindInPath("adb.exe");
    }

    private static bool IsFile(string? path) =>
        !string.IsNullOrWhiteSpace(path) && File.Exists(path);

    private static string? FindInPath(string fileName)
    {
        var path = Environment.GetEnvironmentVariable("PATH") ?? "";
        foreach (var dir in path.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
        {
            try
            {
                var full = Path.Combine(dir.Trim('"'), fileName);
                if (File.Exists(full)) return full;
            }
            catch
            {
                // 忽略非法 PATH 项
            }
        }
        return null;
    }
}
