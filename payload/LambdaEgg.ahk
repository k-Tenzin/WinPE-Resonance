#NoEnv
#SingleInstance Force
#Persistent ; keep on so closing game doesnt auto reboot
SetWorkingDir %A_ScriptDir%

; ==========================================
; CONFIGURATION
; ==========================================
TransKey := "190052" ; RGB: 25, 0, 82
GameDir  := "X:\Program Files (x86)\Half-Life-Portable"
SaveDir  := GameDir . "\valve\save"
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

Run, X:\setup.exe
return

; ==========================================
; THE TRIGGER EVENT
; ==========================================
LaunchHL:
Run, %Engine% %Params%, %GameDir%
return