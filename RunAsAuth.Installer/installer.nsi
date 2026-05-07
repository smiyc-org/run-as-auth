; RunAsAuth NSIS Installer
; Silent-capable, SYSTEM-context safe (Intune Win32 deployment)
; Usage: RunAsAuthSetup.exe /S /TenantId=<id> /ClientId=<id>
; Uninstall: RunAsAuthSetup.exe /uninstall /S

!define PRODUCT_NAME    "RunAsAuth"
!define PRODUCT_VERSION "1.0.0"
!define INSTALL_DIR     "$PROGRAMFILES64\RunAsAuth"
!define DATA_DIR        "$COMMONAPPDATA\RunAsAuth"
!define LOG_DIR         "$COMMONAPPDATA\RunAsAuth\logs"
!define SERVICE_NAME    "RunAsAuthService"
!define SERVICE_EXE     "$PROGRAMFILES64\RunAsAuth\RunAsAuthService.exe"
!define UNINSTALL_REG   "Software\Microsoft\Windows\CurrentVersion\Uninstall\RunAsAuth"

; Always silent — no UI in Intune SYSTEM context
SilentInstall silent
SilentUnInstall silent

Name "${PRODUCT_NAME} ${PRODUCT_VERSION}"
OutFile "RunAsAuthSetup.exe"
InstallDir "${INSTALL_DIR}"
RequestExecutionLevel admin

; Build publish output directories
!define SERVICE_SRC   "..\RunAsAuth.Service\bin\Release\net8.0-windows\win-x64\publish\"
!define AUTHUI_SRC    "..\RunAsAuth.AuthUI\bin\Release\net8.0-windows\win-x64\publish\"
!define CONSOLE_SRC   "..\RunAsAuth.AdminConsole\bin\Release\net8.0-windows\win-x64\publish\"

; -------------------------
; Parse command-line args
; -------------------------
Function .onInit
    ; Check for /uninstall switch
    ${GetParameters} $R0
    ${GetOptions} $R0 "/uninstall" $R1
    IfErrors +2 0
        ExecWait '"$INSTDIR\uninstall.exe" /S'
        Quit

    ; Read /TenantId and /ClientId
    ${GetOptions} $R0 "/TenantId=" $0
    ${GetOptions} $R0 "/ClientId=" $1
    StrCpy $2 $0   ; TenantId
    StrCpy $3 $1   ; ClientId
FunctionEnd

; -------------------------
; Install section
; -------------------------
Section "Install"
    SetOutPath "${INSTALL_DIR}"

    ; Stop and remove existing service if present
    ExecWait 'sc stop ${SERVICE_NAME}' $R0
    Sleep 1500
    ExecWait 'sc delete ${SERVICE_NAME}' $R0

    ; Copy service files
    File /r "${SERVICE_SRC}*"

    ; Copy AuthUI files
    SetOutPath "${INSTALL_DIR}"
    File /r "${AUTHUI_SRC}*"

    ; Copy AdminConsole to its own subdirectory
    SetOutPath "${INSTALL_DIR}\AdminConsole"
    File /r "${CONSOLE_SRC}*"

    ; Create data and log directories
    CreateDirectory "${DATA_DIR}"
    CreateDirectory "${LOG_DIR}"

    ; Write settings.json (TenantId + ClientId from installer args)
    FileOpen $9 "${DATA_DIR}\settings.json" w
    FileWrite $9 '{$\n'
    FileWrite $9 '  "tenant_id": "$2",$\n'
    FileWrite $9 '  "client_id": "$3",$\n'
    FileWrite $9 '  "auth_timeout_seconds": 120,$\n'
    FileWrite $9 '  "no_session_action": "allow"$\n'
    FileWrite $9 '}$\n'
    FileClose $9

    ; Write empty config.json
    FileOpen $9 "${DATA_DIR}\config.json" w
    FileWrite $9 '{"version":"1.0","protected_apps":[]}$\n'
    FileClose $9

    ; Set ACLs: SYSTEM + local Admins = Full Control; Users = No Access
    ExecWait 'icacls "${DATA_DIR}" /inheritance:r /grant:r "SYSTEM:(OI)(CI)F" /grant:r "Administrators:(OI)(CI)F"'
    ExecWait 'icacls "${DATA_DIR}\settings.json" /inheritance:r /grant:r "SYSTEM:F" /grant:r "Administrators:F"'
    ExecWait 'icacls "${DATA_DIR}\config.json" /inheritance:r /grant:r "SYSTEM:F" /grant:r "Administrators:F"'

    ; Install and start the Windows Service
    ExecWait 'sc create ${SERVICE_NAME} binPath= "${SERVICE_EXE}" start= auto DisplayName= "RunAsAuth Identity Verification Service"'
    ExecWait 'sc description ${SERVICE_NAME} "Intercepts protected application launches and requires Entra ID re-authentication."'
    ; Service failure recovery: restart after 5s on first/second failure
    ExecWait 'sc failure ${SERVICE_NAME} reset= 86400 actions= restart/5000/restart/10000/none/0'
    ExecWait 'sc start ${SERVICE_NAME}'

    ; Create Admin Console shortcut in Start Menu (admins only by NTFS)
    CreateDirectory "$SMPROGRAMS\RunAsAuth"
    CreateShortcut "$SMPROGRAMS\RunAsAuth\RunAsAuth Admin Console.lnk" \
        "${INSTALL_DIR}\AdminConsole\RunAsAuth.AdminConsole.exe"

    ; Register uninstaller
    WriteUninstaller "${INSTALL_DIR}\uninstall.exe"
    WriteRegStr HKLM "${UNINSTALL_REG}" "DisplayName" "${PRODUCT_NAME}"
    WriteRegStr HKLM "${UNINSTALL_REG}" "DisplayVersion" "${PRODUCT_VERSION}"
    WriteRegStr HKLM "${UNINSTALL_REG}" "Publisher" "SMIYC Technology"
    WriteRegStr HKLM "${UNINSTALL_REG}" "UninstallString" "${INSTALL_DIR}\uninstall.exe /S"
    WriteRegStr HKLM "${UNINSTALL_REG}" "InstallLocation" "${INSTALL_DIR}"

    ; Write install log
    FileOpen $9 "${DATA_DIR}\install.log" w
    FileWrite $9 "RunAsAuth ${PRODUCT_VERSION} installed successfully.$\n"
    FileClose $9
SectionEnd

; -------------------------
; Uninstall section
; -------------------------
Section "Uninstall"
    ; Stop and remove service
    ExecWait 'sc stop ${SERVICE_NAME}'
    Sleep 2000
    ExecWait 'sc delete ${SERVICE_NAME}'

    ; Remove files
    RMDir /r "${INSTALL_DIR}"

    ; Remove Start Menu shortcut
    Delete "$SMPROGRAMS\RunAsAuth\RunAsAuth Admin Console.lnk"
    RMDir "$SMPROGRAMS\RunAsAuth"

    ; Remove uninstall registry key (leave data dir for audit logs)
    DeleteRegKey HKLM "${UNINSTALL_REG}"
SectionEnd
