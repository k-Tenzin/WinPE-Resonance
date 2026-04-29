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

; Launch setup. We DON'T rely on the PID returned here for the watchdog,
; because closing the game (xash3d.exe) was previously triggering the
; reboot path. Instead we watch by process NAME so only setup.exe matters.
Run, X:\setup.exe

; Give setup a moment to actually appear in the process list before we
; start the watchdog. Otherwise the watchdog could fire on the very
; first tick (before setup has registered) and exit immediately.
Sleep, 3000

; Start a "Watchdog" timer that checks every 1000ms (1 second)
SetTimer, MonitorSetup, 1000
return

; Watchdog: only exits if setup.exe is no longer running.
; Xash3d.exe (the game) opening / closing is irrelevant here.
MonitorSetup:
Process, Exist, setup.exe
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
