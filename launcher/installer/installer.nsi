Unicode true
SetCompressor /SOLID lzma

!include "MUI2.nsh"
!include "FileFunc.nsh"

!define APP_NAME "Scrcpy Launcher"
!define APP_EXE "ScrcpyLauncher.exe"
!define APP_VERSION "1.0.0"
!define APP_PUBLISHER "Scrcpy Launcher"
!define UNINST_KEY "Software\Microsoft\Windows\CurrentVersion\Uninstall\ScrcpyLauncher"

Name "${APP_NAME}"
OutFile "..\build\dist\ScrcpyLauncher-Setup-${APP_VERSION}.exe"
InstallDir "$LOCALAPPDATA\Programs\ScrcpyLauncher"
InstallDirRegKey HKCU "Software\ScrcpyLauncher" "InstallDir"
RequestExecutionLevel user
BrandingText "${APP_NAME}"

VIProductVersion "1.0.0.0"
VIAddVersionKey /LANG=2052 "ProductName" "${APP_NAME}"
VIAddVersionKey /LANG=2052 "FileDescription" "${APP_NAME} 安装程序"
VIAddVersionKey /LANG=2052 "FileVersion" "${APP_VERSION}"
VIAddVersionKey /LANG=2052 "ProductVersion" "${APP_VERSION}"
VIAddVersionKey /LANG=2052 "LegalCopyright" "Apache License 2.0"

!define MUI_ABORTWARNING
!define MUI_WELCOMEPAGE_TITLE "安装 ${APP_NAME}"
!define MUI_WELCOMEPAGE_TEXT "此向导将安装 ${APP_NAME} ${APP_VERSION}，附带 scrcpy 与 adb。$\r$\n$\r$\n点击“下一步”继续。"

!insertmacro MUI_PAGE_WELCOME
!insertmacro MUI_PAGE_LICENSE "LicenseData.txt"
!insertmacro MUI_PAGE_DIRECTORY
!insertmacro MUI_PAGE_INSTFILES
!insertmacro MUI_PAGE_FINISH

!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES

!insertmacro MUI_LANGUAGE "SimpChinese"
!insertmacro MUI_LANGUAGE "English"

Function .onInit
  ; 关闭已运行的旧版本及其 scrcpy 会话，保证文件可覆盖
  nsExec::Exec 'taskkill /F /IM ${APP_EXE}'
  Pop $0
  nsExec::Exec 'taskkill /F /IM scrcpy.exe'
  Pop $0
  IfFileExists "$INSTDIR\scrcpy\adb.exe" 0 skip_kill_adb
    nsExec::Exec '"$INSTDIR\scrcpy\adb.exe" kill-server'
    Pop $0
  skip_kill_adb:
FunctionEnd

Section "Scrcpy Launcher" SecMain
  SectionIn RO

  SetOutPath "$INSTDIR"
  File /r "..\build\dist\app\*.*"

  SetOutPath "$INSTDIR\scrcpy"
  File /r "..\build\dist\scrcpy\*.*"

  SetOutPath "$INSTDIR"
  WriteUninstaller "$INSTDIR\Uninstall.exe"
  WriteRegStr HKCU "Software\ScrcpyLauncher" "InstallDir" "$INSTDIR"

  CreateDirectory "$SMPROGRAMS\Scrcpy Launcher"
  CreateShortcut "$SMPROGRAMS\Scrcpy Launcher\Scrcpy Launcher.lnk" "$INSTDIR\${APP_EXE}"

  WriteRegStr HKCU "${UNINST_KEY}" "DisplayName" "${APP_NAME}"
  WriteRegStr HKCU "${UNINST_KEY}" "DisplayVersion" "${APP_VERSION}"
  WriteRegStr HKCU "${UNINST_KEY}" "DisplayIcon" "$INSTDIR\${APP_EXE}"
  WriteRegStr HKCU "${UNINST_KEY}" "Publisher" "${APP_PUBLISHER}"
  WriteRegStr HKCU "${UNINST_KEY}" "InstallLocation" "$INSTDIR"
  WriteRegStr HKCU "${UNINST_KEY}" "UninstallString" '"$INSTDIR\Uninstall.exe"'
  WriteRegDWORD HKCU "${UNINST_KEY}" "NoModify" 1
  WriteRegDWORD HKCU "${UNINST_KEY}" "NoRepair" 1

  ${GetSize} "$INSTDIR" "/S=0K" $0 $1 $2
  IntFmt $0 "0x%08X" $0
  WriteRegDWORD HKCU "${UNINST_KEY}" "EstimatedSize" "$0"
SectionEnd

Section "桌面快捷方式" SecDesktop
  CreateShortcut "$DESKTOP\Scrcpy Launcher.lnk" "$INSTDIR\${APP_EXE}"
SectionEnd

Section "Uninstall"
  nsExec::Exec 'taskkill /F /IM ${APP_EXE}'
  Pop $0
  nsExec::Exec 'taskkill /F /IM scrcpy.exe'
  Pop $0
  IfFileExists "$INSTDIR\scrcpy\adb.exe" 0 uninstall_skip_kill_adb
    nsExec::Exec '"$INSTDIR\scrcpy\adb.exe" kill-server'
    Pop $0
  uninstall_skip_kill_adb:

  Delete "$SMPROGRAMS\Scrcpy Launcher\Scrcpy Launcher.lnk"
  RMDir "$SMPROGRAMS\Scrcpy Launcher"
  Delete "$DESKTOP\Scrcpy Launcher.lnk"

  RMDir /r "$INSTDIR"
  DeleteRegKey HKCU "${UNINST_KEY}"
  DeleteRegKey HKCU "Software\ScrcpyLauncher"

  IfSilent uninstall_done
  MessageBox MB_YESNO|MB_ICONQUESTION "是否同时删除配置数据？$\r$\n$APPDATA\ScrcpyLauncher" IDNO uninstall_done
  RMDir /r "$APPDATA\ScrcpyLauncher"

  uninstall_done:
SectionEnd
