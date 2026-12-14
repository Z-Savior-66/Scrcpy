using System.ComponentModel;

namespace ScrcpyLauncher.Models;

public sealed class DeviceInfo : INotifyPropertyChanged
{
    private string _model = "";
    private string _product = "";
    private string _codename = "";
    private string _state = "";

    public DeviceInfo(string serial) => Serial = serial;

    public string Serial { get; }

    public string Model
    {
        get => _model;
        set => Set(ref _model, value, nameof(Model), nameof(DisplayName));
    }

    public string Product
    {
        get => _product;
        set => Set(ref _product, value, nameof(Product));
    }

    public string Codename
    {
        get => _codename;
        set => Set(ref _codename, value, nameof(Codename));
    }

    public string State
    {
        get => _state;
        set => Set(ref _state, value, nameof(State), nameof(IsReady), nameof(StateLabel));
    }

    public bool IsReady => State == "device";

    public string DisplayName => string.IsNullOrWhiteSpace(Model) ? Serial : Model;

    public string StateLabel => State switch
    {
        "device" => "已连接",
        "unauthorized" => "未授权",
        "offline" => "离线",
        "recovery" => "恢复模式",
        "sideload" => "侧载模式",
        _ => State,
    };

    public event PropertyChangedEventHandler? PropertyChanged;

    private void Set(ref string field, string value, string propertyName, params string[] extraProperties)
    {
        if (field == value) return;
        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        foreach (var name in extraProperties)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }
    }
}
