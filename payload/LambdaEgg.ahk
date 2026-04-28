#NoEnv
#SingleInstance Force
#Persistent 
SetWorkingDir %A_ScriptDir%

; ==========================================
; CONFIGURATION
; ==========================================
TransKey := "190052" ; RGB: 25, 0, 82
GameDir  := "X:\Program Files (x86)\Half-Life-Portable"
Engine   := GameDir . "\xash3d.exe"
Params   := "-ref soft -width 800 -height 600 +fps_max 60"

; ==========================================
; SETUP THE GUI
; ==========================================
Gui, -Caption +ToolWindow
Gui, Color, %TransKey%
Gui, Add, Picture, x0 y0 gLaunchHL, lambda.bmp
Gui, Show, Center NoActivate, LambdaEgg
WinSet, TransColor, %TransKey%, LambdaEgg
WinSet, Bottom,, LambdaEgg

; Launch setup and capture its Unique ID (PID)
Run, X:\setup.exe, , , SetupPID

; Start a "Watchdog" timer that checks every 1000ms (1 second)
SetTimer, MonitorSetup, 1000
return

; verify if the setup is still running, if not, exit the script
MonitorSetup:
Process, Exist, %SetupPID%
if (ErrorLevel = 0) 
{
    ExitApp
}
return

; ==========================================
; THE TRIGGER EVENT
; ==========================================
LaunchHL:
Run, %Engine% %Params%, %GameDir%
return