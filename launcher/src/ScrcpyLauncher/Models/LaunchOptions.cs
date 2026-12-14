namespace ScrcpyLauncher.Models;

public sealed class LaunchOptions
{
    public int? MaxSize { get; set; }
    public string? VideoBitRate { get; set; }
    public int? MaxFps { get; set; }
    public bool NoAudio { get; set; }
    public bool StayAwake { get; set; }
    public bool Fullscreen { get; set; }
    public bool AlwaysOnTop { get; set; }
}
