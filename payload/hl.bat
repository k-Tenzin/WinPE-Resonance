@echo off

:: Create the save folder to prevent write-crashes in the read-only RAM disk
if not exist "X:\Games\Half-Life-Portable\valve\save" mkdir "X:\Games\Half-Life-Portable\valve\save"

cd /d "X:\Games\Half-Life-Portable"
xash3d.exe -width 800 -height 600 +fps_max 60
wpeutil reboot