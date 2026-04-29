# WinPE-Resonance: Half-Life Injection Tool

[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](https://opensource.org/licenses/MIT)
[![Platform: Windows](https://img.shields.io/badge/Platform-Windows-blue.svg)](https://www.microsoft.com/windows)
[![Admin: Required](https://img.shields.io/badge/Rights-Administrator-red.svg)](#requirements)
[![AV: False Positives](https://img.shields.io/badge/Antivirus-False%20Positives-orange.svg)](#antivirus--smartscreen-notice)

<p align="left">
  <img src="https://github.com/k-Tenzin/WinPE-Resonance/blob/main/ResonanceInjector/ResonanceInjector/images/hl_windows.png" width="300"/>
</p>

Weekend project created that hides a fully playable, CPU-rendered port of *Half-Life 1* directly inside the Windows setup screen (WinPE). 

I got the idea while messing around with `autounattend.xml` injections for custom Windows ISOs. The tool drops a discreet Lambda logo behind the standard Windows Setup interface. Click it, and it launches Half-Life.

## What You Need
* **A copy of Half-Life 1 on Steam.** **Important:** You must use the PRE-25th Anniversary version. *(Right-click Half-Life in Steam → Properties → Betas → Beta Participation → select `steam_legacy - Pre-25th Anniversary Build`).*
* **A Windows 10 or 11 ISO** to inject into. Microsoft's official Media Creation Tool or any standard install ISO will work.
* **Administrator rights** — the injector uses DISM to mount and modify boot images.
* **~30 GB free disk space** during the build (extracted ISO + WIM staging + output).

## How To Use

1. Launch `ResonanceInjector.exe` (you'll get a UAC prompt — click Yes).
2. The Half-Life directory auto-detects from your Steam install. If it doesn't, click `...` and point it at your Half-Life folder.
3. Click `...` next to **Windows image** and pick your Windows ISO. The export path auto-fills with `<your-iso-name>-HL.iso`.
4. (Optional) Click `...` next to **Export location** to change where the output ISO will be saved.
5. Click **Inject**. Confirm the dialog and wait 3–10 minutes. You'll hear a chime and the taskbar will pulse when it's done.
6. Burn the resulting `*-HL.iso` to a USB drive (Rufus works well) and boot from it. The Lambda logo appears behind the Windows Setup screen — click it to play.

## Antivirus / SmartScreen Notice

**Heads up:** Windows Defender, SmartScreen, and other antivirus tools will likely flag this tool when you download or run it. **This is a known false positive** — not malware. Here's what's happening and why:

The injector packages several legitimate command-line utilities inside its binary so it can run as a single, self-contained `.exe`. From a heuristic AV's perspective, that profile (an executable that drops other executables to disk and runs them with admin rights) looks identical to a malware dropper, even though the behavior here is benign.

### What's bundled and why

| Tool | What it does |
|---|---|
| `7z.exe` / `7z.dll` | Extracts the source Windows ISO and the Half-Life engine archive |
| `oscdimg.exe` | Microsoft's official ISO-building tool. Repackages the modified files into a new bootable ISO |
| `engine.zip` | The open-source [Xash3D FWGS](https://github.com/FWGS/xash3d-fwgs) engine binaries |
| `LambdaEgg.exe` | Small self-contained .NET launcher that draws the Lambda overlay during Windows Setup |

### Verifying the build yourself

If you don't trust the prebuilt release, the most reliable option is to **clone this repo and build it yourself in Visual Studio**. The full source for the injector is in `ResonanceInjector/`, the WinPE shell launcher is in `LambdaEgg/`, and the WinPE-side payload assets are in `payload/`.

For the prebuilt releases, every release on the [Releases page](https://github.com/k-Tenzin/WinPE-Resonance/releases) includes:
- A SHA-256 hash for the binary (in the release notes)
- A link to a fresh [VirusTotal](https://www.virustotal.com) scan

Verify the hash before running. In PowerShell:
```powershell
Get-FileHash .\ResonanceInjector.exe -Algorithm SHA256
```

Compare the output against the hash listed on the GitHub release page — if they match exactly, the file is intact and unmodified.

### If your AV quarantines it

1. Open your AV's quarantine / protection history
2. Restore the file and add an exception for it
3. (Optional) Submit the binary as a false positive to your AV vendor — [Microsoft's portal is here](https://www.microsoft.com/en-us/wdsi/filesubmission). The more reports a clean binary gets, the faster vendors whitelist it.

For SmartScreen's "Windows protected your PC" dialog, click **More info** → **Run anyway**.


## Technologies used and credits

* **[Xash3D FWGS](https://github.com/FWGS/xash3d-fwgs)** for the open-source GoldSrc engine clone.
* **[Mesa3D (pal1000)](https://github.com/pal1000/mesa-dist-win)** for the CPU-based OpenGL wrapper (`opengl32.dll`), allowing the game to render without native GPU drivers.
* **[FWGS HLSDK-Portable](https://github.com/FWGS/hlsdk-portable)** & the **PCGamingWiki Community** for the 64-bit engine DLLs and logic libraries.
* **7-Zip** and Microsoft's **oscdimg** for powering the injection pipeline.

## Legal Disclaimer
**There are zero copyrighted Valve assets in this repo.** This project only distributes open-source engine wrappers and my own custom scripts. The injector strictly requires you to own the game and pulls the assets locally from your own PC.