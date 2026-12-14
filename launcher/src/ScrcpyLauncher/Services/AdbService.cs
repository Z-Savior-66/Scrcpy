using System.Diagnostics;
using System.Text;
using ScrcpyLauncher.Models;

namespace ScrcpyLauncher.Services;

public sealed class AdbService
{
    private static readonly TimeSpan CommandTimeout = TimeSpan.FromSeconds(10);

    private readonly Func<string?> _adbPath;

    public AdbService(Func<string?> adbPath) => _adbPath = adbPath;

    public async Task StartServerAsync(CancellationToken ct = default)
    {
        var adb = _adbPath();
        if (adb == null) return;

        using var process = Process.Start(CreateStartInfo(adb, "start-server"));
        if (process != null)
        {
            await process.WaitForExitAsync(ct);
        }
    }

    public async Task<IReadOnlyList<DeviceInfo>> ListDevicesAsync(CancellationToken ct = default)
    {
        var adb = _adbPath() ?? throw new InvalidOperationException("未找到 adb");

        var psi = CreateStartInfo(adb, "devices", "-l");
        using var process = Process.Start(psi) ?? throw new InvalidOperationException("无法启动 adb");

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(CommandTimeout);

        try
        {
            var stdout = await process.StandardOutput.ReadToEndAsync(timeout.Token);
            await process.WaitForExitAsync(timeout.Token);
            return Parse(stdout);
        }
        finally
        {
            if (!process.HasExited)
            {
                try { process.Kill(entireProcessTree: true); } catch { }
            }
        }
    }

    public static IReadOnlyList<DeviceInfo> Parse(string output)
    {
        var devices = new List<DeviceInfo>();

        foreach (var raw in output.Split('\n'))
        {
            var line = raw.Trim();
            if (line.Length == 0
                || line.StartsWith("List of devices", StringComparison.OrdinalIgnoreCase)
                || line.StartsWith('*')
                || line.StartsWith("adb ", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length < 2) continue;

            var device = new DeviceInfo(parts[0]) { State = parts[1] };

            for (var i = 2; i < parts.Length; i++)
            {
                var pair = parts[i].Split(':', 2);
                if (pair.Length != 2) continue;

                var value = pair[1].Replace('_', ' ');
                switch (pair[0])
                {
                    case "model": device.Model = value; break;
                    case "product": device.Product = value; break;
                    case "device": device.Codename = value; break;
                }
            }

            devices.Add(device);
        }

        return devices;
    }

    private static ProcessStartInfo CreateStartInfo(string adb, params string[] args)
    {
        var psi = new ProcessStartInfo(adb)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
        };
        foreach (var arg in args)
        {
            psi.ArgumentList.Add(arg);
        }
        return psi;
    }
}
