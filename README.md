# WinPE-Resonance

**WinPE-Resonance** is a specialized deployment tool designed to inject a fully playable, CPU-rendered instance of *Half-Life 1* directly into the Windows Preinstallation Environment (WinPE).

This project was just a spontaneous inspiration from a weekend project injecting an `autounattend.xml` into a Windows image file. A discreet lambda logo is placed behind the standard Windows Setup interface, and when clicked, it suspends the installer and launches HL1 directly from the RAM disk.

## Required Files
* **PRE-25th Anniversary version of Half-Life 1.** > *Note: You can grab these specific files on Steam by right-clicking Half-Life > Properties > Betas > Beta Participation, and selecting `steam_legacy - Pre-25th Anniversary Build`.*

## Technical Architecture
To ensure compatibility with the sterile, driverless environment of Windows PE, the project utilizes several key community technologies:

* **Engine:** [Xash3D FWGS](https://github.com/FWGS/xash3d-fwgs) — A multi-platform, open-source GoldSrc engine clone.
* **Graphics:** [Mesa3D (pal1000)](https://github.com/pal1000/mesa-dist-win) — Provides an `opengl32.dll` software wrapper, allowing the game to render via the CPU without native GPU drivers.
* **Logic:** [FWGS HLSDK-Portable](https://github.com/FWGS/hlsdk-portable) — Clean, 64-bit compatible game logic libraries.
* **Vanilla Assets:** Credits to the **PCGamingWiki Community** for maintaining the archive of vanilla 64-bit engine DLLs used to ensure 1:1 original game stability.

## How it Works (The Injector)
The "Resonance Injector" (currently in development) automates the pipeline required to build the ISO:
1. **Validation:** Verifies the user's local *Half-Life* installation to ensure legal ownership.
2. **Mounting:** Uses DISM (Deployment Image Servicing and Management) to mount the Windows `boot.wim`.
3. **Injection:** Merges the Xash3D engine, Mesa3D wrapper, and user-provided game data into the WinPE RAM disk.
4. **Hijacking:** Modifies `winpeshl.ini` to intercept the boot sequence and launch our custom "Lambda Trigger."
5. **Sealing:** Rebuilds the bootable ISO using `oscdimg`.

## Credits & Acknowledgments
This project would not be possible without the hard work of the GoldSrc and WinPE modding communities:
* **Valve Corporation:** For creating *Half-Life*.
* **FWGS Team:** For the incredible Xash3D FWGS engine.
* **pal1000:** For the Mesa3D Windows distributions.
* **AlphaYellow / PCGamingWiki:** For engine library preservation.

## Legal Disclaimer
**WinPE-Resonance does not distribute any copyrighted Valve assets.** This repository contains only open-source engine wrappers and scripts. To successfully use the injector, users **must** provide their own legally purchased copy of *Half-Life* (Steam version). This project is for educational and hobbyist purposes only.