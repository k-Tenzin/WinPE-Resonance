#NoEnv
#SingleInstance Force
SetWorkingDir %A_ScriptDir%

; ==========================================
; CONFIGURATION
; ==========================================
TransKey := "190052"

; ==========================================
; SETUP THE GUI
; ==========================================
Gui, -Caption +ToolWindow
Gui, Color, %TransKey%
Gui, Add, Picture, x0 y0 gLaunchHL, lambda.bmp
Gui, Show, Center NoActivate, LambdaEgg
WinSet, TransColor, %TransKey%, LambdaEgg
WinSet, Bottom,, LambdaEgg


Run, X:\setup.exe
return

; ==========================================
; TRIGGER EVENT
; ==========================================
LaunchHL:
Process, Close, setup.exe
Run, cmd.exe /c "%A_ScriptDir%\hl.bat"

ExitApp