; Glide installer. Per user, so it never asks for an administrator. Build it with installer/build.sh.
Unicode true
!include "MUI2.nsh"
!include "LogicLib.nsh"
!include "x64.nsh"
!include "FileFunc.nsh"

Name "Glide"
OutFile "..\release\Glide_${VERSION}_setup.exe"
InstallDir "$LOCALAPPDATA\Programs\Glide"
InstallDirRegKey HKCU "Software\Glide" "Folder"
RequestExecutionLevel user
SetCompressor /SOLID lzma
ManifestDPIAware true
BrandingText "Glide ${VERSION}"

VIProductVersion "${VERSION}.0"
VIAddVersionKey "ProductName" "Glide"
VIAddVersionKey "FileDescription" "Glide installer"
VIAddVersionKey "FileVersion" "${VERSION}"
VIAddVersionKey "ProductVersion" "${VERSION}"
VIAddVersionKey "LegalCopyright" "MIT licence"

!define UNINSTALL "Software\Microsoft\Windows\CurrentVersion\Uninstall\Glide"
!define RUN "Software\Microsoft\Windows\CurrentVersion\Run"

!define MUI_ICON "..\assets\glide.ico"
!define MUI_UNICON "..\assets\glide.ico"
!define MUI_WELCOMEFINISHPAGE_BITMAP "side.bmp"
!define MUI_UNWELCOMEFINISHPAGE_BITMAP "side.bmp"
!define MUI_HEADERIMAGE
!define MUI_HEADERIMAGE_RIGHT
!define MUI_HEADERIMAGE_BITMAP "top.bmp"
!define MUI_ABORTWARNING

!define MUI_WELCOMEPAGE_TITLE "Glide"
!define MUI_WELCOMEPAGE_TEXT "A mouse cursor that glides, in liquid glass, metal, ink or clay.$\r$\n$\r$\nIt installs just for you and needs no administrator. Your normal cursor comes back whenever Glide is off.$\r$\n$\r$\nIf Glide is running, it will be closed first."
!insertmacro MUI_PAGE_WELCOME
!insertmacro MUI_PAGE_COMPONENTS
!insertmacro MUI_PAGE_INSTFILES
!define MUI_FINISHPAGE_TITLE "Ready to glide"
!define MUI_FINISHPAGE_TEXT "Glide lives near the clock. Click its icon to open the panel."
!define MUI_FINISHPAGE_RUN "$INSTDIR\Glide.exe"
!define MUI_FINISHPAGE_RUN_TEXT "Start Glide now"
!insertmacro MUI_PAGE_FINISH

!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_LANGUAGE "English"

; Asks a running Glide and its panel to close, and waits until their files can be replaced.
!macro CLOSE un
Function ${un}CloseGlide
  StrCpy $1 0
  again:
    FindWindow $0 "GlideCursor"
    IntCmp $0 0 panel
    SendMessage $0 ${WM_CLOSE} 0 0 /TIMEOUT=2000
  panel:
    ; the app window first: closing the panel leaves that one open
    FindWindow $0 "GlideWindow"
    IntCmp $0 0 0 +2 +2
    FindWindow $0 "" "Glide panel"
    IntCmp $0 0 files
    SendMessage $0 ${WM_CLOSE} 0 0 /TIMEOUT=2000
  files:
    Sleep 300
    StrCpy $2 0
    ${IfNot} ${FileExists} "$INSTDIR\Glide.exe"
      Return
    ${EndIf}
    ClearErrors
    FileOpen $3 "$INSTDIR\Glide.exe" a
    ${If} ${Errors}
      StrCpy $2 1
    ${Else}
      FileClose $3
    ${EndIf}
    ClearErrors
    ${If} ${FileExists} "$INSTDIR\GlidePanel.exe"
      FileOpen $3 "$INSTDIR\GlidePanel.exe" a
      ${If} ${Errors}
        StrCpy $2 1
      ${Else}
        FileClose $3
      ${EndIf}
    ${EndIf}
    ${If} $2 = 0
      Return
    ${EndIf}
    IntOp $1 $1 + 1
    IntCmp $1 20 0 again 0
    IfSilent give_up
    MessageBox MB_RETRYCANCEL|MB_ICONEXCLAMATION "Glide is still running. Right-click its icon near the clock, choose Quit, then try again." IDRETRY retry
  give_up:
    SetErrorLevel 1
    Abort
  retry:
    StrCpy $1 0
    Goto again
FunctionEnd
!macroend
!insertmacro CLOSE ""
!insertmacro CLOSE "un."

Function .onInit
  ${IfNot} ${RunningX64}
    MessageBox MB_ICONSTOP "Glide needs 64-bit Windows 10 or 11."
    Abort
  ${EndIf}
FunctionEnd

Section "Glide" Main
  SectionIn RO
  Call CloseGlide
  SetOutPath "$INSTDIR"
  File "..\target\release\Glide.exe"
  File "..\target\release\GlidePanel.exe"
  File "WebView2Loader.dll"
  File /oname=LICENSE.txt "..\LICENSE"
  File "/oname=Font licence.txt" "..\assets\Onest-OFL.txt"
  WriteUninstaller "$INSTDIR\Uninstall.exe"
  CreateShortcut "$SMPROGRAMS\Glide.lnk" "$INSTDIR\Glide.exe"
  ; Windows keeps showing the icon of an older version until it is told to look again (SHCNE_ASSOCCHANGED)
  System::Call 'shell32::SHChangeNotify(i 0x08000000, i 0, p 0, p 0)'
  WriteRegStr HKCU "Software\Glide" "Folder" "$INSTDIR"
  WriteRegStr HKCU "${UNINSTALL}" "DisplayName" "Glide"
  WriteRegStr HKCU "${UNINSTALL}" "DisplayVersion" "${VERSION}"
  WriteRegStr HKCU "${UNINSTALL}" "DisplayIcon" "$INSTDIR\Glide.exe"
  WriteRegStr HKCU "${UNINSTALL}" "Publisher" "Glide"
  WriteRegStr HKCU "${UNINSTALL}" "InstallLocation" "$INSTDIR"
  WriteRegStr HKCU "${UNINSTALL}" "UninstallString" '"$INSTDIR\Uninstall.exe"'
  WriteRegStr HKCU "${UNINSTALL}" "QuietUninstallString" '"$INSTDIR\Uninstall.exe" /S'
  WriteRegDWORD HKCU "${UNINSTALL}" "NoModify" 1
  WriteRegDWORD HKCU "${UNINSTALL}" "NoRepair" 1
  SectionGetSize ${Main} $0
  WriteRegDWORD HKCU "${UNINSTALL}" "EstimatedSize" $0
SectionEnd

Section "Start with Windows" Startup
  ; Une installation silencieuse conserve le choix existant.
  IfSilent +2
  WriteRegStr HKCU "${RUN}" "Glide" '"$INSTDIR\Glide.exe" --quiet'
SectionEnd

LangString MainText ${LANG_ENGLISH} "The cursor and its panel."
LangString StartupText ${LANG_ENGLISH} "Your cursor is ready when you sign in. You can change this later in the panel."
!insertmacro MUI_FUNCTION_DESCRIPTION_BEGIN
  !insertmacro MUI_DESCRIPTION_TEXT ${Main} $(MainText)
  !insertmacro MUI_DESCRIPTION_TEXT ${Startup} $(StartupText)
!insertmacro MUI_FUNCTION_DESCRIPTION_END

Section "Uninstall"
  Call un.CloseGlide
  ; only the files this installer made, never the whole folder
  Delete "$INSTDIR\Glide.exe"
  Delete "$INSTDIR\GlidePanel.exe"
  Delete "$INSTDIR\WebView2Loader.dll"
  Delete "$INSTDIR\LICENSE.txt"
  Delete "$INSTDIR\Font licence.txt"
  Delete "$INSTDIR\Uninstall.exe"
  RMDir "$INSTDIR"
  Delete "$SMPROGRAMS\Glide.lnk"
  Delete "$APPDATA\Glide\settings.txt"
  RMDir "$APPDATA\Glide"
  RMDir /r "$LOCALAPPDATA\Glide\webview"
  RMDir /r "$LOCALAPPDATA\Glide\update"
  RMDir "$LOCALAPPDATA\Glide"
  DeleteRegValue HKCU "${RUN}" "Glide"
  DeleteRegKey HKCU "${UNINSTALL}"
  DeleteRegKey HKCU "Software\Glide"
SectionEnd
