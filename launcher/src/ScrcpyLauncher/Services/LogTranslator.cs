using System.Text.RegularExpressions;

namespace ScrcpyLauncher.Services;

/// <summary>
/// 将 scrcpy 与 Android 服务端的英文运行日志转换为中文，未知条目保留原文。
/// </summary>
public static class LogTranslator
{
    private static readonly Regex Prefix = new(
        @"^(?<server>\[server\]\s*)?(?<level>VERBOSE|DEBUG|INFO|WARN|ERROR|CRITICAL):\s?(?<message>.*)$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex AdbDeviceLine = new(
        @"^(?<head>\s*(?:-->|   )\s*\((?:usb|tcpip)\)\s+\S+\s+)(?<state>device|unauthorized|offline|recovery|sideload)(?<tail>\s+.*)?$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Dictionary<string, string> Levels = new(StringComparer.OrdinalIgnoreCase)
    {
        ["INFO"] = "信息",
        ["WARN"] = "警告",
        ["ERROR"] = "错误",
        ["DEBUG"] = "调试",
        ["VERBOSE"] = "详细",
        ["CRITICAL"] = "严重",
    };

    private static readonly (Regex Pattern, string Translation)[] Rules =
    {
        R(@"^Device: \[(.+?)\] (.+?) \(Android (.+?)\)$", "设备：[$1] $2（Android $3）"),
        R(@"^Device: \[(.+?)\]$", "设备：[$1]"),
        R(@"^Processing Android apps\.\.\. \(this may take some time\)$", "正在处理 Android 应用……（可能需要一些时间）"),
        R(@"^Applying video encoder constraints$", "正在应用视频编码器约束"),
        R(@"^Retrying with -m(\d+)\.\.\.$", "正在以 -m$1 重试……"),
        R(@"^Cleaning up$", "正在清理"),
        R(@"^Disabling ""show touches""$", "正在关闭“显示触摸”"),
        R(@"^Restoring ""stay awake""$", "正在恢复“保持唤醒”"),
        R(@"^Restoring ""screen off timeout""$", "正在恢复“自动息屏时间”"),
        R(@"^Restoring ""display IME policy""$", "正在恢复“显示输入法策略”"),
        R(@"^Power off screen$", "正在关闭屏幕电源"),
        R(@"^Restoring display power$", "正在恢复显示电源"),
        R(@"^Forcing display off$", "正在强制关闭显示"),
        R(@"^Device clipboard set$", "已设置设备剪贴板"),
        R(@"^Device display turned on$", "设备显示已开启"),
        R(@"^Device display turned off$", "设备显示已关闭"),
        R(@"^Device rotation requested: (.+)$", "已请求旋转设备：$1"),
        R(@"^Starting app ""(.+?)"" \[(.+?)\] on display (\d+)\.\.\.$", "正在显示 $3 上启动应用“$1”[$2]……"),
        R(@"^Using camera '(.+?)'$", "正在使用相机“$1”"),
        R(@"^New display: (\d+)x(\d+)/(\d+) \(id=(\d+)\)$", "新显示：$1x$2/$3（id=$4）"),
        R(@"^Video capture reset$", "视频捕获已重置"),
        R(@"^Video encoder stopped$", "视频编码器已停止"),
        R(@"^Audio encoder stopped$", "音频编码器已停止"),
        R(@"^Audio recorder stopped$", "音频录制器已停止"),
        R(@"^Controller stopped$", "控制器已停止"),
        R(@"^Device message sender stopped$", "设备消息发送器已停止"),
        R(@"^Debouncer thread stopped$", "防抖线程已停止"),

        R(@"^Audio disabled: it is not supported before Android 11$", "音频已禁用：Android 11 之前的系统不支持"),
        R(@"^Audio disabled: audio playback capture source not supported before (.+)$", "音频已禁用：$1 之前的系统不支持播放捕获"),
        R(@"^Camera mirroring is not supported before Android 12$", "Android 12 之前的系统不支持相机镜像"),
        R(@"^New virtual display is not supported before Android 10$", "Android 10 之前的系统不支持新建虚拟显示"),
        R(@"^Display IME policy is not supported before Android 10$", "Android 10 之前的系统不支持显示输入法策略"),
        R(@"^DISPLAY_IME_POLICY_HIDE is not supported before Android 12$", "Android 12 之前的系统不支持隐藏输入法"),
        R(@"^Display doesn't have FLAG_SUPPORTS_PROTECTED_BUFFERS flag, mirroring can be restricted$", "显示不支持受保护缓冲区，镜像可能受限"),
        R(@"^Display (\d+) not found$", "未找到显示 $1"),
        R(@"^Could not get system context: (.+)$", "无法获取系统上下文：$1"),
        R(@"^Could not create AudioRecord$", "无法创建 AudioRecord"),
        R(@"^Failed to start audio capture$", "启动音频捕获失败"),
        R(@"^Failed to start audio capture, retrying\.\.\.$", "启动音频捕获失败，正在重试……"),
        R(@"^Audio capture error$", "音频捕获错误"),
        R(@"^Audio encoding error$", "音频编码错误"),
        R(@"^Audio socket send timeout$", "音频套接字发送超时"),
        R(@"^Audio recording error$", "音频录制错误"),
        R(@"^Could not capture audio playback$", "无法捕获音频播放"),
        R(@"^Control protocol error$", "控制协议错误"),
        R(@"^Could not create video encoder '(.+)'$", "无法创建视频编码器“$1”"),
        R(@"^Could not create default video encoder for (.+)$", "无法为 $1 创建默认视频编码器"),
        R(@"^Could not create audio encoder '(.+)'$", "无法创建音频编码器“$1”"),
        R(@"^Could not create default audio encoder for (.+)$", "无法为 $1 创建默认音频编码器"),
        R(@"^Video encoding error$", "视频编码错误"),
        R(@"^Cannot create launch intent for app (.+)$", "无法为应用 $1 创建启动 Intent"),
        R(@"^Cannot set UID$", "无法设置 UID"),
        R(@"^Could not unlink server$", "无法卸载服务器"),
        R(@"^Failed to close uhid: (.+)$", "关闭 UHID 失败：$1"),
        R(@"^Exception on thread (.+)$", "线程异常：$1"),
        R(@"^Device message dropped: (.+)$", "设备消息被丢弃：$1"),

        R(@"^ADB device found:$", "已找到 ADB 设备："),
        R(@"^USB device found:$", "已找到 USB 设备："),
        R(@"^Connected to (.+)$", "已连接到 $1"),
        R(@"^Connecting to (.+)\.\.\.$", "正在连接 $1……"),
        R(@"^Could not connect to (.+)$", "无法连接到 $1"),
        R(@"^Device IP not found$", "未找到设备 IP"),
        R(@"^Could not restart adbd in TCP/IP mode$", "无法以 TCP/IP 模式重启 adbd"),
        R(@"^Connection attempt stopped$", "连接尝试已停止"),
        R(@"^Device already connected via TCP/IP: (.+)$", "设备已通过 TCP/IP 连接：$1"),
        R(@"^Switching device (.+) to TCP/IP\.\.\.$", "正在将设备 $1 切换为 TCP/IP……"),
        R(@"^Enabling TCP/IP mode on port (\d+)\.\.\.$", "正在端口 $1 上启用 TCP/IP 模式……"),
        R(@"^TCP/IP mode enabled on port (\d+)$", "已在端口 $1 启用 TCP/IP 模式"),
        R(@"^TCP/IP mode already enabled on port (\d+)$", "TCP/IP 模式已在端口 $1 启用"),
        R(@"^Waiting for TCP/IP mode enabled\.\.\.$", "正在等待启用 TCP/IP 模式……"),
        R(@"^TCP/IP mode waiting interrupted$", "等待 TCP/IP 模式已中断"),
        R(@"^Killing adb server(?: \(if any\))?\.\.\.$", "正在结束 adb server……"),
        R(@"^Killing the server\.\.\.$", "正在结束服务器……"),
        R(@"^Server debugger listening(.+?)\.\.\.$", "服务器调试器正在监听$1……"),
        R(@"^Using ANDROID_SERIAL: (.+)$", "使用 ANDROID_SERIAL：$1"),
        R(@"^Pushing (.+)\.\.\.$", "正在推送 $1……"),
        R(@"^Installing (.+)\.\.\.$", "正在安装 $1……"),
        R(@"^(.+) successfully pushed to (.+)$", "$1 已成功推送到 $2"),
        R(@"^(.+) successfully installed$", "$1 已成功安装"),
        R(@"^Renderer: (.+)$", "渲染器：$1"),
        R(@"^OpenGL version: (.+)$", "OpenGL 版本：$1"),
        R(@"^Texture: (\d+)x(\d+)$", "纹理：$1x$2"),
        R(@"^Texture \(([^)]+)\): (\d+)x(\d+)$", "纹理（$1）：$2x$3"),
        R(@"^Video decoding: (.+)$", "视频解码：$1"),
        R(@"^Hardware decoding unavailable; using software decoding$", "硬件解码不可用，正在使用软件解码"),
        R(@"^Hardware decoder (.+) unavailable$", "硬件解码器 $1 不可用"),
        R(@"^FPS counter started$", "帧率计数器已启动"),
        R(@"^FPS counter stopped$", "帧率计数器已停止"),
        R(@"^Display screen paused$", "显示画面已暂停"),
        R(@"^Display screen unpaused$", "显示画面已恢复"),
        R(@"^Display screen re-paused$", "显示画面已重新暂停"),
        R(@"^Initial display orientation set to (.+)$", "初始显示方向已设为 $1"),
        R(@"^Display orientation set to (.+)$", "显示方向已设为 $1"),
        R(@"^Device clipboard copied$", "设备剪贴板已复制"),
        R(@"^Time limit reached$", "已达到时间限制"),
        R(@"^Recording started to (.+) file: (.+)$", "已开始录制 $1 文件：$2"),
        R(@"^Recording complete to (.+) file: (.+)$", "录制完成，$1 文件：$2"),
        R(@"^Recording failed to (.+)$", "录制失败：$1"),
        R(@"^Record orientation set to (.+)$", "录制方向已设为 $1"),
        R(@"^No audio playback, no recording: audio disabled$", "未播放或录制音频：音频已禁用"),
        R(@"^No video playback, no recording, no V4L2 sink: video disabled$", "未播放或录制视频：视频已禁用"),
        R(@"^No video mirroring, SDK mouse disabled$", "未镜像视频：SDK 鼠标已禁用"),
        R(@"^Gamepad added: \[(\d+)\] (.+)$", "已添加手柄：[$1] $2"),
        R(@"^Gamepad removed: \[(\d+)\]$", "已移除手柄：[$1]"),

        R(@"^Could not find any ADB device$", "未找到任何 ADB 设备"),
        R(@"^Could not find any ADB device over USB:$", "未找到通过 USB 连接的 ADB 设备："),
        R(@"^Could not find any ADB device over TCP/IP:$", "未找到通过 TCP/IP 连接的 ADB 设备："),
        R(@"^Could not find ADB device (.+):$", "未找到 ADB 设备 $1："),
        R(@"^Device is unauthorized:$", "设备未授权："),
        R(@"^A popup should open on the device to request authorization\.$", "设备上应会弹出授权提示，请允许 USB 调试。"),
        R(@"^Check the FAQ: (.+)$", "请查看常见问题：$1"),
        R(@"^\(make 'adb' accessible from your PATH or define its full.*\)$", "（请将 adb 加入 PATH，或在 ADB 环境变量中配置其完整路径）"),
        R(@"^You may install 'adb' by ""(.+?)""$", "可通过“$1”安装 adb"),
        R(@"^Failed to execute$", "执行失败"),
        R(@"^Failed to execute: (.+)$", "执行失败：$1"),
        R(@"^Command not found: (.+)$", "找不到命令：$1"),
        R(@"^Could not list ADB devices$", "无法列出 ADB 设备"),
        R(@"^Could not retrieve device information$", "无法获取设备信息"),
        R(@"^Could not determine SDK version$", "无法确定 Android SDK 版本"),
        R(@"^Could not start adb server$", "无法启动 adb server"),
        R(@"^Could not call adb executable, adb server not killed$", "无法调用 adb，adb server 未结束"),
        R(@"^Device could not be connected \(state=(.+?)\)$", "无法连接设备（状态：$1）"),
        R(@"^Server connection failed$", "服务器连接失败"),
        R(@"^Server exited unexpectedly$", "服务器意外退出"),
        R(@"^Server returned with value (.+)$", "服务器退出，返回值 $1"),
        R(@"^Device disconnected$", "设备已断开"),
        R(@"^Demuxer error$", "解复用器错误"),
        R(@"^Controller error$", "控制器错误"),
        R(@"^Decoder error$", "解码器错误"),
        R(@"^Recorder error$", "录制器错误"),
        R(@"^AOA open error$", "AOA 打开错误"),
        R(@"^Could not initialize SDL: (.+)$", "无法初始化 SDL：$1"),
        R(@"^Could not initialize SDL video: (.+)$", "无法初始化 SDL 视频：$1"),
        R(@"^Could not initialize SDL audio: (.+)$", "无法初始化 SDL 音频：$1"),
        R(@"^Could not initialize SDL joystick: (.+)$", "无法初始化 SDL 摇杆：$1"),
        R(@"^Could not initialize SDL gamepad: (.+)$", "无法初始化 SDL 手柄：$1"),
        R(@"^Could not create window: (.+)$", "无法创建窗口：$1"),
        R(@"^Could not create renderer: (.+)$", "无法创建渲染器：$1"),
        R(@"^Could not create texture from surface: (.+)$", "无法从画面创建纹理：$1"),
        R(@"^Could not switch fullscreen mode: (.+)$", "无法切换全屏模式：$1"),
        R(@"^Could not enable text input: (.+)$", "无法启用文本输入：$1"),
        R(@"^Could not set window icon: (.+)$", "无法设置窗口图标：$1"),
        R(@"^Could not load icon$", "无法加载图标"),
        R(@"^Could not open audio device: (.+)$", "无法打开音频设备：$1"),
        R(@"^Audio stream error: (.+)$", "音频流错误：$1"),
        R(@"^Invalid video size: (.+)$", "无效的视频尺寸：$1"),
        R(@"^Size too large: (.+)$", "画面尺寸过大：$1"),
        R(@"^Could not read frame$", "无法读取视频帧"),
        R(@"^Could not update the texture$", "无法更新纹理"),
        R(@"^Frame update failed$", "画面更新失败"),
        R(@"^Resume frame update failed$", "恢复画面更新失败"),
        R(@"^Failed to push (.+) to (.+)$", "无法将 $1 推送到 $2"),
        R(@"^Failed to install (.+)$", "无法安装 $1"),
        R(@"^Could not close video socket$", "无法关闭视频套接字"),
        R(@"^Could not close audio socket$", "无法关闭音频套接字"),
        R(@"^Could not close control socket$", "无法关闭控制套接字"),
        R(@"^Could not close server socket$", "无法关闭服务器套接字"),
        R(@"^Could not forward port (.+)$", "无法转发端口 $1"),
        R(@"^Could not forward any port in range (.+)$", "无法在 $1 范围内转发端口"),
        R(@"^Could not listen on port (.+)$", "无法监听端口 $1"),
        R(@"^Could not listen on any port in range (.+)$", "无法在 $1 范围内监听端口"),
        R(@"^Could not open AOA device: (.+)$", "无法打开 AOA 设备：$1"),
        R(@"^Hardware decoding unavailable$", "硬件解码不可用"),
        R(@"^No decoder for hardware device type: (.+)$", "没有适用于 $1 的解码器"),
        R(@"^Decoder '(.+?)': hardware decoding unavailable, using software decoding$", "解码器“$1”：硬件解码不可用，改用软件解码"),
        R(@"^Decoder '(.+?)': hardware decoding unavailable$", "解码器“$1”：硬件解码不可用"),
        R(@"^Decoder '(.+?)': could not open codec$", "解码器“$1”：无法打开编解码器"),
        R(@"^Decoder '(.+?)': could not set codec parameters$", "解码器“$1”：无法设置编解码参数"),
        R(@"^Decoder '(.+?)': could not send video packet: (.+)$", "解码器“$1”：无法发送视频包：$2"),
        R(@"^Decoder '(.+?)', could not receive video frame: (.+)$", "解码器“$1”：无法接收视频帧：$2"),
        R(@"^Decoding \((.+?)\) failed$", "解码（$1）失败"),
        R(@"^Could not start decoder \((.+?)\) thread$", "无法启动解码线程（$1）"),
        R(@"^Could not start controller thread$", "无法启动控制线程"),
        R(@"^Could not start receiver thread$", "无法启动接收线程"),
        R(@"^Could not start recorder thread$", "无法启动录制线程"),
        R(@"^Could not start buffering thread$", "无法启动缓冲线程"),
        R(@"^Could not create server thread$", "无法创建服务器线程"),
        R(@"^Could not set audio output buffer$", "无法设置音频输出缓冲"),
        R(@"^Could not open output device: (.+)$", "无法打开输出设备：$1"),
        R(@"^Could not enable screensaver$", "无法启用屏幕保护"),
        R(@"^Failed to open output file: (.+)$", "无法打开输出文件：$1"),
        R(@"^Could not find muxer$", "找不到封装器"),
        R(@"^Recording stopped before headers were processed$", "录制在写入文件头之前停止"),
    };

    public static string Translate(string line)
    {
        if (string.IsNullOrEmpty(line)) return line;

        var match = Prefix.Match(line);
        if (!match.Success)
        {
            return line == "Press Enter to continue..." ? "按 Enter 继续……" : line;
        }

        var message = TranslateAdbDeviceLine(match.Groups["message"].Value);
        foreach (var (pattern, translation) in Rules)
        {
            if (!pattern.IsMatch(message)) continue;
            message = pattern.Replace(message, translation);
            break;
        }

        var server = match.Groups["server"].Success ? "[服务端] " : "";
        var rawLevel = match.Groups["level"].Value;
        var level = Levels.GetValueOrDefault(rawLevel, rawLevel.ToUpperInvariant());
        return $"{server}{level}：{message}";
    }

    private static string TranslateAdbDeviceLine(string message)
    {
        return AdbDeviceLine.Replace(message, match =>
        {
            var state = match.Groups["state"].Value switch
            {
                "device" => "已连接",
                "unauthorized" => "未授权",
                "offline" => "离线",
                "recovery" => "恢复模式",
                "sideload" => "侧载模式",
                _ => match.Groups["state"].Value,
            };
            return match.Groups["head"].Value + state + match.Groups["tail"].Value;
        });
    }

    private static (Regex Pattern, string Translation) R(string pattern, string translation) =>
        (new Regex(pattern, RegexOptions.Compiled | RegexOptions.CultureInvariant), translation);
}
