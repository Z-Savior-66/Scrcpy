# Scrcpy Launcher

scrcpy 的 Windows 图形启动器：设备发现、常用参数配置、会话启动与日志展示。安装包内置 scrcpy 与 adb，装完即用。

## 功能

- 自动发现 adb 设备，实时刷新连接状态与设备延迟
- 浅色工作台界面：深青设备栏、参数面板与可折叠日志
- 常用参数：最大尺寸、视频码率、帧率（内置自动/流畅/均衡/高清预设）、关闭音频、保持常亮、全屏、窗口置顶
- 启动/停止 scrcpy 会话，运行日志实时显示并翻译为中文，退出码语义化提示
- 关闭 scrcpy 窗口时走正常退出流程，保留服务端清理逻辑
- 默认使用随安装包附带的 scrcpy 与 adb，无需手动配置路径

## 构建

依赖：

- .NET SDK 10：`D:\KFGJ\dotnet`
- NSIS 3.13：`D:\KFGJ\Tauri\tools\NSIS`
- scrcpy Windows 发行包：默认读取 `D:\KFGJ\cache\downloads\scrcpy-win64-v5.1.zip`

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1
```

产物：

- `build\dist\ScrcpyLauncher-Setup-1.0.0.exe`：安装包
- `build\dist\app`：GUI 文件
- `build\dist\scrcpy`：内置的 scrcpy 发行包

## 开发运行

```powershell
D:\KFGJ\dotnet\dotnet.exe run --project src\ScrcpyLauncher
```

安装后默认使用程序目录下的 `scrcpy\scrcpy.exe` 与 `scrcpy\adb.exe`。开发模式下会优先查找调试输出目录中的 `scrcpy` 文件夹，未找到时回退到 `PATH` 或 `ADB` 环境变量。

## 说明

- 安装范围为当前用户，无需管理员权限，默认安装到 `%LOCALAPPDATA%\Programs\ScrcpyLauncher`
- 内置 scrcpy 遵循 Apache License 2.0，许可证随安装包分发
- 安装包未签名，首次运行可能出现 SmartScreen 提示
