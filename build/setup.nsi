; The installer: one press, no administrator rights, only for the person who runs it
Unicode true
!ifdef FAST
  SetCompressor zlib
!else
  SetCompressor /SOLID /FINAL lzma
  SetCompressorDictSize 64
!endif
!include MUI2.nsh
!include LogicLib.nsh
!include WinVer.nsh
!include x64.nsh
!include FileFunc.nsh
!define KEY "Software\Microsoft\Windows\CurrentVersion\Uninstall\HeyClaudeByRad"
!define RUNS "Software\Microsoft\Windows\CurrentVersion"
Name "Hey Claude"
OutFile "${OUT}"
InstallDir "$LOCALAPPDATA\Programs\Hey Claude"
RequestExecutionLevel user
ManifestDPIAware true
ManifestSupportedOS all
BrandingText "Made by Rad. Not made by Anthropic."
VIProductVersion ${VER}.0
VIAddVersionKey ProductName "Hey Claude"
VIAddVersionKey FileDescription "Hey Claude Setup"
VIAddVersionKey CompanyName "Rad"
VIAddVersionKey LegalCopyright "Made by Rad. Not made by Anthropic."
VIAddVersionKey FileVersion "${VER}"
VIAddVersionKey ProductVersion "${VER}"
!define MUI_ICON "..\app\icon.ico"
!define MUI_UNICON "..\app\icon.ico"
!define MUI_WELCOMEFINISHPAGE_BITMAP "side.bmp"
!define MUI_UNWELCOMEFINISHPAGE_BITMAP "side.bmp"
!define MUI_WELCOMEPAGE_TITLE "Hey Claude"
!define MUI_WELCOMEPAGE_TEXT 'Say $\"Hey Claude$\" and talk to Claude from anywhere on your PC.$\r$\n$\r$\nYou need the Claude app on this PC, signed in to your own account.$\r$\n$\r$\nIt listens for $\"Hey Claude$\" on this PC only, and it works the Claude app for you. Nothing starts listening until you press the big button.$\r$\n$\r$\nPress Install to start.'
!insertmacro MUI_PAGE_WELCOME
!insertmacro MUI_PAGE_INSTFILES
!define MUI_FINISHPAGE_TITLE "All set"
!define MUI_FINISHPAGE_TEXT "Hey Claude is in your Start menu and on your desktop."
!define MUI_FINISHPAGE_RUN "$INSTDIR\Hey Claude.exe"
!define MUI_FINISHPAGE_RUN_TEXT "Open Hey Claude"
!insertmacro MUI_PAGE_FINISH
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_LANGUAGE "English"

!macro CLOSE un
Function ${un}CloseIt ; ask a running copy to finish: it hangs up and puts Claude's window back first
  ${IfNot} ${FileExists} "$INSTDIR\Hey Claude.exe"
    Return
  ${EndIf}
  DetailPrint "Closing Hey Claude"
  FileOpen $2 "$TEMP\hey-claude-setup.txt" w   ; so that its helper does not start it again if it has to be ended by force
  FileWrite $2 "busy"
  FileClose $2
  ExecWait '"$INSTDIR\Hey Claude.exe" --quit'
  StrCpy $0 0
  ${Do}
    ClearErrors
    FileOpen $1 "$INSTDIR\Hey Claude.exe" a
    ${IfNot} ${Errors}
      FileClose $1
      ${ExitDo}
    ${EndIf}
    Sleep 400
    IntOp $0 $0 + 1
    ${If} $0 > 25
      nsExec::Exec 'taskkill /F /IM "Hey Claude.exe"'
      Sleep 1000
      ${ExitDo}
    ${EndIf}
  ${Loop}
  nsExec::Exec 'taskkill /F /IM "HeyClaudeMeter.exe"'   ; the meter ends together with the app; this is only for one that did not
FunctionEnd
!macroend
!insertmacro CLOSE ""
!insertmacro CLOSE "un."

Function .onInit
  ${IfNot} ${RunningX64}
    MessageBox MB_ICONSTOP "Hey Claude needs a 64-bit version of Windows 10 or 11." /SD IDOK
    Abort
  ${EndIf}
  ${IfNot} ${AtLeastWin10}
    MessageBox MB_ICONSTOP "Hey Claude needs Windows 10 or 11." /SD IDOK
    Abort
  ${EndIf}
FunctionEnd

Section
  SetShellVarContext current
  Call CloseIt
  RMDir /r "$INSTDIR\resources"
  SetOutPath "$INSTDIR"
  File /r "${SRC}\*.*"
  WriteUninstaller "$INSTDIR\Uninstall Hey Claude.exe"
  CreateShortcut "$SMPROGRAMS\Hey Claude.lnk" "$INSTDIR\Hey Claude.exe"
  CreateShortcut "$DESKTOP\Hey Claude.lnk" "$INSTDIR\Hey Claude.exe"
  WriteRegStr HKCU "${KEY}" DisplayName "Hey Claude"
  WriteRegStr HKCU "${KEY}" DisplayVersion "${VER}"
  WriteRegStr HKCU "${KEY}" Publisher "Rad"
  WriteRegStr HKCU "${KEY}" DisplayIcon "$INSTDIR\Hey Claude.exe"
  WriteRegStr HKCU "${KEY}" InstallLocation "$INSTDIR"
  WriteRegStr HKCU "${KEY}" UninstallString '"$INSTDIR\Uninstall Hey Claude.exe"'
  WriteRegStr HKCU "${KEY}" QuietUninstallString '"$INSTDIR\Uninstall Hey Claude.exe" /S'
  WriteRegDWORD HKCU "${KEY}" NoModify 1
  WriteRegDWORD HKCU "${KEY}" NoRepair 1
  ${GetSize} "$INSTDIR" "/S=0K" $0 $1 $2
  WriteRegDWORD HKCU "${KEY}" EstimatedSize $0
  Delete "$TEMP\hey-claude-setup.txt"
SectionEnd

Section Uninstall
  SetShellVarContext current
  Call un.CloseIt
  Delete "$SMPROGRAMS\Hey Claude.lnk"
  Delete "$DESKTOP\Hey Claude.lnk"
  DeleteRegValue HKCU "${RUNS}\Run" "ca.rad.heyclaude"
  DeleteRegValue HKCU "${RUNS}\Explorer\StartupApproved\Run" "ca.rad.heyclaude"
  DeleteRegKey HKCU "${KEY}"
  RMDir /r "$APPDATA\Hey Claude"
  SetOutPath "$TEMP"
  RMDir /r "$INSTDIR"
  Delete "$TEMP\hey-claude-setup.txt"
SectionEnd
