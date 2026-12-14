using System.Globalization;
using ScrcpyLauncher.Models;

namespace ScrcpyLauncher.Services;

public static class ScrcpyArgumentBuilder
{
    public static List<string> Build(string serial, LaunchOptions options)
    {
        var args = new List<string> { "-s", serial };

        if (options.MaxSize is > 0)
        {
            args.Add("--max-size");
            args.Add(options.MaxSize.Value.ToString(CultureInfo.InvariantCulture));
        }

        if (!string.IsNullOrWhiteSpace(options.VideoBitRate))
        {
            args.Add("--video-bit-rate");
            args.Add(options.VideoBitRate.Trim());
        }

        if (options.MaxFps is > 0)
        {
            args.Add("--max-fps");
            args.Add(options.MaxFps.Value.ToString(CultureInfo.InvariantCulture));
        }

        if (options.NoAudio) args.Add("--no-audio");
        if (options.StayAwake) args.Add("--stay-awake");
        if (options.Fullscreen) args.Add("--fullscreen");
        if (options.AlwaysOnTop) args.Add("--always-on-top");

        return args;
    }
}
