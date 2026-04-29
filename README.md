# WinPE-Resonance: Half-Life Injection Tool

[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](https://opensource.org/licenses/MIT)
[![Platform: Windows](https://img.shields.io/badge/Platform-Windows-blue.svg)](https://www.microsoft.com/windows)
[![Admin: Required](https://img.shields.io/badge/Rights-Administrator-red.svg)](#requirements)

<p align="center">
  <img src="https://github.com/k-Tenzin/WinPE-Resonance/blob/main/ResonanceInjector/ResonanceInjector/images/hl_windows.png" width="300"/>
</p>

Weekend project that hides a fully playable, CPU-rendered port of *Half-Life 1* directly inside the Windows setup screen (WinPE). 

I got the idea while messing around with `autounattend.xml` injections for custom Windows ISOs. The tool drops a discreet Lambda logo behind the standard Windows Setup interface. Click it, and it suspends the installer to launch you into Black Mesa straight from the RAM disk.

## What You Need
* **A copy of Half-Life 1 on Steam.** * **Important:** You must use the PRE-25th Anniversary version. *(Right-click Half-Life in Steam > Properties > Betas > Beta Participation > select `steam_legacy - Pre-25th Anniversary Build`).*


## Technologies used and credits 


* **[Xash3D FWGS](https://github.com/FWGS/xash3d-fwgs)** for the open-source GoldSrc engine clone.
* **[Mesa3D (pal1000)](https://github.com/pal1000/mesa-dist-win)** for the CPU-based OpenGL wrapper (`opengl32.dll`), allowing the game to render without native GPU drivers.
* **[FWGS HLSDK-Portable](https://github.com/FWGS/hlsdk-portable)** & the **PCGamingWiki Community** for the 64-bit engine DLLs and logic libraries.
* **AutoHotkey**, **7-Zip**, and Microsoft's **oscdimg** for powering the injection pipeline.

## Legal Disclaimer
**There are zero copyrighted Valve assets in this repo.** This project only distributes open-source engine wrappers and my own custom scripts. The injector strictly requires you to own the game and pulls the assets locally from your own PC.