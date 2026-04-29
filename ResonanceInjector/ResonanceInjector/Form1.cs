using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;

namespace ResonanceInjector
{
    public partial class Form1 : Form
    {
        private bool isAnimationActive = false;
        private int clickCount = 0;
        private DateTime lastClickTime = DateTime.MinValue;

        // Marker file written into the WIM at Windows\ResonanceInjector.receipt
        // when an ISO has been successfully injected. Used to detect re-injection.
        // The contents are a tiny version+timestamp stamp—humans can also read it.
        private const string ReceiptFileName = "ResonanceInjector.receipt";
        private const string ReceiptVersion  = "1";

        // Tracks whether an injection is currently running so we can warn before closing the form
        private bool isInjecting = false;

        // --- Win32 taskbar flash interop ---
        // FlashWindowEx is the standard "hey, look at me" notification used by Discord, Slack, etc.
        // We use FLASHW_TIMERNOFG which keeps flashing until the user focuses the window.
        [StructLayout(LayoutKind.Sequential)]
        private struct FLASHWINFO
        {
            public uint cbSize;
            public IntPtr hwnd;
            public uint dwFlags;
            public uint uCount;
            public uint dwTimeout;
        }

        [DllImport("user32.dll")]
        private static extern bool FlashWindowEx(ref FLASHWINFO pwfi);

        private const uint FLASHW_STOP        = 0;
        private const uint FLASHW_CAPTION     = 0x00000001;
        private const uint FLASHW_TRAY        = 0x00000002;
        private const uint FLASHW_ALL         = FLASHW_CAPTION | FLASHW_TRAY;
        private const uint FLASHW_TIMERNOFG   = 0x0000000C;

        // Pulses the title bar + taskbar icon until the user focuses the window.
        private void FlashTaskbar()
        {
            var fi = new FLASHWINFO
            {
                cbSize    = (uint)Marshal.SizeOf<FLASHWINFO>(),
                hwnd      = this.Handle,
                dwFlags   = FLASHW_ALL | FLASHW_TIMERNOFG,
                uCount    = uint.MaxValue,
                dwTimeout = 0
            };
            FlashWindowEx(ref fi);
        }

        public Form1()
        {
            InitializeComponent();
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            pictureBox1.BackColor = Color.Transparent;
            this.FormClosing += Form1_FormClosing;
        }

        // Warns the user if they try to close the form during an active injection.
        // Aborting mid-flight can leave a dangling DISM mount that requires manual cleanup.
        private void Form1_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (!isInjecting) return;

            var result = MessageBox.Show(
                "An injection is currently in progress.\n\n" +
                "Closing now may leave a dangling DISM mount and orphaned files in your temp folder. " +
                "To recover, you may need to run the following from an elevated Command Prompt:\n\n" +
                "    dism.exe /Cleanup-Mountpoints\n\n" +
                "Are you sure you want to close?",
                "Injection in Progress",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning);

            if (result == DialogResult.No) e.Cancel = true;
        }

        // Formats a byte count as a human-readable size (e.g. "5.2 GB")
        private static string FormatSize(long bytes)
        {
            string[] units = { "B", "KB", "MB", "GB", "TB" };
            double size = bytes;
            int unit = 0;
            while (size >= 1024 && unit < units.Length - 1)
            {
                size /= 1024;
                unit++;
            }
            return $"{size:0.##} {units[unit]}";
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            AutoDetectHalfLife();
            CheckStaleBuild();
        }

        // Detects a leftover %TEMP%\ResonanceBuild folder from a previous crashed run
        // and offers to clean it up (including any dangling DISM mount).
        private async void CheckStaleBuild()
        {
            string baseTemp = Path.Combine(Path.GetTempPath(), "ResonanceBuild");
            if (!Directory.Exists(baseTemp)) return;

            var result = MessageBox.Show(
                "Leftover files from a previous injection run were found in your temp folder. " +
                "This usually means a previous run was interrupted before it could clean up.\n\n" +
                "Would you like to clean it up now? This will:\n" +
                "   • Unmount any dangling DISM image\n" +
                "   • Run 'dism.exe /Cleanup-Mountpoints' to clear orphaned mounts\n" +
                "   • Delete the leftover temp folder\n\n" +
                $"Path: {baseTemp}",
                "Previous Run Detected",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (result != DialogResult.Yes) return;

            btnInject.Enabled = false;
            btnInject.Text = "Cleaning up...";
            progressBar.Style = ProgressBarStyle.Marquee;

            try
            {
                await Task.Run(() =>
                {
                    string mountDir = Path.Combine(baseTemp, "Mount");

                    // Best-effort unmount of any stale mount at that path
                    if (Directory.Exists(mountDir))
                    {
                        try { RunCLI("dism.exe", $"/Unmount-Image /MountDir:\"{mountDir}\" /Discard"); } catch { }
                    }

                    // Clean any orphaned mountpoints DISM is still tracking internally
                    try { RunCLI("dism.exe", "/Cleanup-Mountpoints"); } catch { }

                    // Finally, delete the leftover folder
                    try { Directory.Delete(baseTemp, true); } catch { }
                });

                if (Directory.Exists(baseTemp))
                {
                    MessageBox.Show(
                        "Cleanup partially completed, but the temp folder could not be fully deleted. " +
                        "You may need to delete it manually:\n\n" + baseTemp,
                        "Partial Cleanup", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
                else
                {
                    MessageBox.Show("Cleanup complete.", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Cleanup encountered an issue:\n\n{ex.Message}\n\n" +
                    "You may need to manually run 'dism.exe /Cleanup-Mountpoints' from an elevated Command Prompt.",
                    "Cleanup Failed", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            finally
            {
                progressBar.Style = ProgressBarStyle.Continuous;
                progressBar.Value = 0;
                btnInject.Enabled = true;
                btnInject.Text = "Inject";
            }
        }

        private void AutoDetectHalfLife()
        {
            try
            {
                using var key = Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam");
                if (key?.GetValue("SteamPath") is string steamPath)
                {
                    string hlPath = Path.Combine(steamPath.Replace('/', '\\'), @"steamapps\common\Half-Life");

                    // Confirms legacy branch is installed to avoid incompatible current-branch files
                    if (Directory.Exists(hlPath) && File.Exists(Path.Combine(hlPath, "hw.dll")))
                    {
                        txtHlDir.Text = hlPath;
                    }
                    else
                    {
                        MessageBox.Show(
                            "Could not automatically detect the older build of Half-Life.\n\nPlease ensure the game is installed via Steam and set to the 'steam_legacy' beta branch.",
                            "Half-Life Not Found", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    }
                }
            }
            catch { }
        }

        private void btnBrowseHl_Click(object sender, EventArgs e)
        {
            using var fbd = new FolderBrowserDialog { Description = "Select your Steam Half-Life folder" };
            if (fbd.ShowDialog() == DialogResult.OK)
            {
                // Validate valve subfolder exists before accepting the path
                if (!Directory.Exists(Path.Combine(fbd.SelectedPath, "valve")))
                {
                    MessageBox.Show(
                        "This does not appear to be a valid Half-Life directory.\n\nCould not find the 'valve' asset folder.",
                        "Invalid Game Directory", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }
                txtHlDir.Text = fbd.SelectedPath;
            }
        }

        private void btnBrowseIso_Click(object sender, EventArgs e)
        {
            using var ofd = new OpenFileDialog { Filter = "ISO Files (*.iso)|*.iso" };
            if (ofd.ShowDialog() == DialogResult.OK)
            {
                // Cheap filename heuristic: if the file looks like one of OUR previously
                // produced outputs, the user almost certainly meant to pick the original.
                // This is just a hint — the deep receipt check at inject time is what
                // actually enforces correctness.
                string fileName = Path.GetFileNameWithoutExtension(ofd.FileName);
                if (fileName.EndsWith("-HL", StringComparison.OrdinalIgnoreCase))
                {
                    MessageBox.Show(
                        "This file looks like an ISO that has already been processed by ResonanceInjector " +
                        "(the filename ends in '-HL'). You should select the ORIGINAL Windows ISO as the source, " +
                        "not a previously injected one.",
                        "Already Injected?", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                txtWindowsIso.Text = ofd.FileName;
                txtExportLoc.Text = Path.Combine(
                    Path.GetDirectoryName(ofd.FileName),
                    Path.GetFileNameWithoutExtension(ofd.FileName) + "-HL.iso");
            }
        }

        private void btnBrowseExport_Click(object sender, EventArgs e)
        {
            using var sfd = new SaveFileDialog { Filter = "ISO Files (*.iso)|*.iso" };

            // Pre-populate with auto-generated path for better UX
            if (!string.IsNullOrEmpty(txtExportLoc.Text))
            {
                sfd.InitialDirectory = Path.GetDirectoryName(txtExportLoc.Text);
                sfd.FileName = Path.GetFileName(txtExportLoc.Text);
            }
            else
            {
                sfd.FileName = "Windows-HL.iso";
            }

            if (sfd.ShowDialog() == DialogResult.OK) txtExportLoc.Text = sfd.FileName;
        }

        // Use Close() instead of Application.Exit() so the FormClosing handler
        // can warn if an injection is in progress.
        private void btnCancel_Click(object sender, EventArgs e) => this.Close();

        private void lnkGithub_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            Process.Start(new ProcessStartInfo("https://github.com/k-Tenzin/WinPE-Resonance") { UseShellExecute = true });
        }

        // Updates the button label and steps the progress bar forward
        private void SetStatus(string text, int progress) => this.Invoke(new Action(() =>
        {
            btnInject.Text = text;
            progressBar.Value = Math.Clamp(progress, progressBar.Minimum, progressBar.Maximum);
        }));

        // Switches the progress bar between a marquee spinner and a normal stepped bar.
        // Use marquee=true for long DISM operations where we have no byte-level feedback.
        private void SetMarquee(bool marquee) => this.Invoke(new Action(() =>
        {
            progressBar.Style = marquee ? ProgressBarStyle.Marquee : ProgressBarStyle.Continuous;
        }));

        private async void btnInject_Click(object sender, EventArgs e)
        {
            // Safety guard: ensure all three paths are filled before starting heavy disk operations
            if (string.IsNullOrEmpty(txtHlDir.Text) || string.IsNullOrEmpty(txtWindowsIso.Text) || string.IsNullOrEmpty(txtExportLoc.Text))
            {
                MessageBox.Show("Please fill out all three paths before injecting.", "Missing Information", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Capture UI values on the UI thread before entering the background task
            string hlDir = txtHlDir.Text;
            string windowsIso = txtWindowsIso.Text;
            string exportLoc = txtExportLoc.Text;

            // --- Disk space pre-flight ---
            // Estimates: ~1.5x ISO needed in temp (extracted ISO + WIM staging + tools),
            //            ~1.0x ISO for the output file. If both are on the same drive, sum them.
            long isoSize;
            try { isoSize = new FileInfo(windowsIso).Length; }
            catch (Exception ex)
            {
                MessageBox.Show($"Could not read source ISO:\n\n{ex.Message}", "File Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            long requiredTemp   = (long)(isoSize * 1.5);
            long requiredOutput = (long)(isoSize * 1.0);

            string tempRoot   = Path.GetPathRoot(Path.GetTempPath()) ?? "C:\\";
            string outputRoot = Path.GetPathRoot(Path.GetFullPath(exportLoc)) ?? tempRoot;
            bool sameDrive    = string.Equals(tempRoot, outputRoot, StringComparison.OrdinalIgnoreCase);

            try
            {
                long tempFree = new DriveInfo(tempRoot).AvailableFreeSpace;
                long needed   = sameDrive ? requiredTemp + requiredOutput : requiredTemp;
                if (tempFree < needed)
                {
                    MessageBox.Show(
                        $"Not enough free space on drive {tempRoot}.\n\n" +
                        $"Required: ~{FormatSize(needed)}\n" +
                        $"Available: {FormatSize(tempFree)}\n\n" +
                        $"Please free up space and try again.",
                        "Insufficient Disk Space", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                if (!sameDrive)
                {
                    long outputFree = new DriveInfo(outputRoot).AvailableFreeSpace;
                    if (outputFree < requiredOutput)
                    {
                        MessageBox.Show(
                            $"Not enough free space on drive {outputRoot} for the output ISO.\n\n" +
                            $"Required: ~{FormatSize(requiredOutput)}\n" +
                            $"Available: {FormatSize(outputFree)}",
                            "Insufficient Disk Space", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        return;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Could not check disk space:\n\n{ex.Message}", "Disk Check Failed", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                // Don't block — let the user proceed at their own risk
            }

            // --- Confirmation dialog ---
            string confirm =
                $"This will create a NEW bootable Windows ISO with Half-Life embedded. Your original ISO will not be modified.\n\n" +
                $"Source ISO:        {FormatSize(isoSize)}\n" +
                $"Output ISO:        ~{FormatSize(isoSize)}\n" +
                $"Temp space needed: ~{FormatSize(requiredTemp)}\n" +
                $"Estimated time:    3 to 10 minutes\n\n" +
                $"⚠ Do NOT close this window or shut down your PC during injection.\n" +
                $"Interrupting the process can leave Windows DISM in an inconsistent state " +
                $"that requires manual cleanup.\n\n" +
                $"Continue?";

            if (MessageBox.Show(confirm, "Confirm Injection", MessageBoxButtons.YesNo, MessageBoxIcon.Information) != DialogResult.Yes)
                return;

            // --- Output overwrite warning ---
            // If the destination ISO already exists, give the user a chance to back out
            // before we spend 5+ minutes building a replacement.
            if (File.Exists(exportLoc))
            {
                long existingSize = 0;
                try { existingSize = new FileInfo(exportLoc).Length; } catch { }
                string overwriteMsg =
                    $"An ISO already exists at the export location:\n\n" +
                    $"   {exportLoc}\n" +
                    (existingSize > 0 ? $"   ({FormatSize(existingSize)})\n\n" : "\n") +
                    $"Continuing will OVERWRITE this file when the new ISO is built.\n\n" +
                    $"Do you want to continue?";

                if (MessageBox.Show(overwriteMsg, "File Will Be Overwritten", MessageBoxButtons.OKCancel, MessageBoxIcon.Warning) != DialogResult.OK)
                    return;
            }

            isInjecting = true;
            btnInject.Enabled = false;
            btnInject.Text = "Starting...";
            progressBar.Value = 0;
            progressBar.Style = ProgressBarStyle.Continuous;

            string baseTemp = Path.Combine(Path.GetTempPath(), "ResonanceBuild");
            string isoExtractDir = Path.Combine(baseTemp, "ISO_Files");
            string mountDir = Path.Combine(baseTemp, "Mount");
            string toolsDir = Path.Combine(baseTemp, "Tools");

            try
            {
                await Task.Run(() =>
                {
                    // --- Prep ---
                    if (Directory.Exists(baseTemp)) Directory.Delete(baseTemp, true);
                    Directory.CreateDirectory(isoExtractDir);
                    Directory.CreateDirectory(mountDir);
                    Directory.CreateDirectory(toolsDir);

                    ExtractResource("ResonanceInjector.7z.exe", Path.Combine(toolsDir, "7z.exe"));
                    ExtractResource("ResonanceInjector.7z.dll", Path.Combine(toolsDir, "7z.dll"));
                    ExtractResource("ResonanceInjector.oscdimg.exe", Path.Combine(toolsDir, "oscdimg.exe"));
                    ExtractResource("ResonanceInjector.engine.zip", Path.Combine(toolsDir, "engine.zip"));

                    // --- Step 1: Extract ISO ---
                    SetStatus("Extracting ISO...", 10);
                    RunCLI(Path.Combine(toolsDir, "7z.exe"), $"x \"{windowsIso}\" -o\"{isoExtractDir}\" -y");

                    // --- Step 2: Mount WIM (DISM gives no progress output, use marquee) ---
                    // Index 2 is "Microsoft Windows Setup" — the image that actually runs when
                    // you boot a Windows install ISO. Index 1 is "Microsoft Windows PE", which
                    // is the recovery environment and isn't loaded during normal setup.
                    SetStatus("Mounting WIM...", 25);
                    SetMarquee(true);
                    string bootWim = Path.Combine(isoExtractDir, @"sources\boot.wim");
                    // Clear the read-only attribute that 7z preserves from the source ISO
                    // (ISOs are read-only by nature, so extracted files often inherit that flag).
                    try { RunCLI("attrib.exe", $"-R \"{bootWim}\""); } catch { }
                    RunCLI("dism.exe", $"/Mount-Image /ImageFile:\"{bootWim}\" /Index:2 /MountDir:\"{mountDir}\"");
                    SetMarquee(false);

                    // --- Step 3: Inject engine binaries ---
                    // NOTE: This path must match GameDir in LambdaEgg.ahk (X:\Program Files (x86)\Half-Life-Portable)
                    // engine.zip already contains a top-level Half-Life-Portable\ folder, so we extract
                    // into the PARENT directory to avoid double-nesting (Half-Life-Portable\Half-Life-Portable\...)
                    SetStatus("Injecting Engine...", 45);
                    string parentDir = Path.Combine(mountDir, @"Program Files (x86)");
                    string gameDir = Path.Combine(parentDir, "Half-Life-Portable");
                    Directory.CreateDirectory(parentDir);
                    RunCLI(Path.Combine(toolsDir, "7z.exe"), $"x \"{Path.Combine(toolsDir, "engine.zip")}\" -o\"{parentDir}\" -y");

                    // --- Step 4: Overlay user's valve assets ---
                    SetStatus("Injecting Valve Assets...", 60);
                    RunCLI("xcopy.exe", $"\"{Path.Combine(hlDir, "valve")}\\*\" \"{Path.Combine(gameDir, "valve")}\\\" /E /I /H /Y");

                    // --- Step 4.5: Install WinPE shell hook ---
                    // winpeshl.ini lives in System32; LambdaEgg.exe + lambda.bmp live in Windows
                    // (per %SYSTEMROOT%\LambdaEgg.exe in the ini and the relative bmp path in the script).
                    SetStatus("Installing Boot Shell...", 70);
                    string windowsDir = Path.Combine(mountDir, "Windows");
                    string system32Dir = Path.Combine(windowsDir, "System32");
                    Directory.CreateDirectory(system32Dir);
                    ExtractResource("ResonanceInjector.winpeshl.ini",  Path.Combine(system32Dir, "winpeshl.ini"));
                    ExtractResource("ResonanceInjector.LambdaEgg.exe", Path.Combine(windowsDir,  "LambdaEgg.exe"));
                    ExtractResource("ResonanceInjector.lambda.bmp",   Path.Combine(windowsDir,  "lambda.bmp"));

                    // --- Step 4.6: Drop the receipt marker ---
                    // Tiny text file that proves this WIM has been processed by ResonanceInjector.
                    // The deep-check at inject time looks for this file inside boot.wim to
                    // detect already-injected source ISOs even when the filename has been changed.
                    // We also write the receipt as a human-readable disclaimer—if a curious
                    // user opens the WIM and finds it, they should know exactly what happened
                    // and where it came from.
                    DateTime now = DateTime.Now;
                    string receiptText = string.Join("\r\n", new[]
                    {
                        "========================================================================",
                        "                    RESONANCE INJECTOR — RECEIPT FILE",
                        "========================================================================",
                        "",
                        "DISCLAIMER:",
                        "This Windows ISO has been MODIFIED by an injection tool. The original",
                        "image is no longer in its factory state. Half-Life 1 (Xash3D engine)",
                        "and a custom WinPE shell hook have been embedded into the boot WIM.",
                        "",
                        "This is NOT an official Microsoft Windows installation media. Do not",
                        "redistribute this image as if it were one. The original Windows ISO",
                        "that this was built from has not been altered.",
                        "",
                        "------------------------------------------------------------------------",
                        "INJECTION DETAILS",
                        "------------------------------------------------------------------------",
                        $"Tool:           ResonanceInjector",
                        $"Receipt format: v{ReceiptVersion}",
                        $"Created (local): {now:yyyy-MM-dd HH:mm:ss zzz}",
                        $"Created (UTC):   {now.ToUniversalTime():yyyy-MM-dd HH:mm:ss} UTC",
                        $"ISO 8601 UTC:    {now.ToUniversalTime():O}",
                        "",
                        "------------------------------------------------------------------------",
                        "PROJECT",
                        "------------------------------------------------------------------------",
                        "Source code, documentation, and issue tracker:",
                        "   https://github.com/k-Tenzin/WinPE-Resonance",
                        "",
                        "------------------------------------------------------------------------",
                        "TECHNOLOGIES USED",
                        "------------------------------------------------------------------------",
                        "  • Xash3D FWGS    — Open-source Half-Life engine reimplementation",
                        "                     https://github.com/FWGS/xash3d-fwgs",
                        "  • 7-Zip          — ISO and archive extraction",
                        "                     https://www.7-zip.org/",
                        "  • oscdimg        — Microsoft's bootable ISO authoring tool",
                        "                     (Windows ADK)",
                        "  • DISM           — Microsoft's WIM mounting / servicing tool",
                        "                     (Windows built-in)",
                        "",
                        "========================================================================",
                        "                                                  A tool created by k-Tenzin",
                        ""
                    });
                    File.WriteAllText(Path.Combine(windowsDir, ReceiptFileName), receiptText);

                    // --- Step 5: Commit and unmount WIM (DISM again, use marquee) ---
                    SetStatus("Saving Image...", 75);
                    SetMarquee(true);
                    RunCLI("dism.exe", $"/Unmount-Image /MountDir:\"{mountDir}\" /Commit");
                    SetMarquee(false);

                    // --- Step 6: Rebuild bootable ISO ---
                    SetStatus("Building ISO...", 90);
                    string bootData = $"-m -o -u2 -udfver102 -bootdata:2#p0,e,b\"{isoExtractDir}\\boot\\etfsboot.com\"#pEF,e,b\"{isoExtractDir}\\efi\\microsoft\\boot\\efisys.bin\"";
                    RunCLI(Path.Combine(toolsDir, "oscdimg.exe"), $"{bootData} \"{isoExtractDir}\" \"{exportLoc}\"");
                });

                // Fill bar to 100 on success before showing the dialog
                progressBar.Value = 100;

                // --- Completion notification ---
                // Play the system Exclamation sound (the standard "task done" chime).
                try { System.Media.SystemSounds.Exclamation.Play(); } catch { }

                // If the user has minimized the window, restore it first so the
                // success dialog actually has a parent to anchor to on screen.
                if (this.WindowState == FormWindowState.Minimized)
                    this.WindowState = FormWindowState.Normal;

                // Pulse the taskbar icon. Stops automatically once the user focuses the window.
                FlashTaskbar();

                // Show the success dialog with a TopMost owner so it surfaces above
                // whatever app the user has switched to during the long build.
                using var topMostOwner = new Form { TopMost = true, ShowInTaskbar = false };
                MessageBox.Show(topMostOwner,
                    "Injection Complete! Your bootable Half-Life ISO is ready.",
                    "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Something went wrong during injection:\n\n{ex.Message}", "Fatal Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                // Always clean up temp files and reset the UI
                if (Directory.Exists(baseTemp)) try { Directory.Delete(baseTemp, true); } catch { }
                isInjecting = false;
                this.Invoke(new Action(() =>
                {
                    progressBar.Value = 0;
                    progressBar.Style = ProgressBarStyle.Continuous;
                    btnInject.Enabled = true;
                    btnInject.Text = "Inject";
                }));
            }
        }

        private void ExtractResource(string name, string path)
        {
            using var s = Assembly.GetExecutingAssembly().GetManifestResourceStream(name)
                ?? throw new Exception($"Could not find embedded resource: {name}.");
            using var fs = new FileStream(path, FileMode.Create);
            s.CopyTo(fs);
        }

        private void RunCLI(string exe, string args)
        {
            var psi = new ProcessStartInfo
            {
                FileName = exe,
                Arguments = args,
                CreateNoWindow = true,
                UseShellExecute = false,
                RedirectStandardError = true
            };
            using var p = Process.Start(psi);
            string err = p.StandardError.ReadToEnd(); // Drain buffer before WaitForExit to prevent pipe deadlock
            p.WaitForExit();
            if (p.ExitCode != 0) throw new Exception($"CLI Tool failed ({Path.GetFileName(exe)}).\nError: {err}");
        }

        private void pictureBox1_Click(object sender, EventArgs e)
        {
            var now = DateTime.Now;
            clickCount = (now - lastClickTime).TotalSeconds <= 1.0 ? clickCount + 1 : 1;
            lastClickTime = now;
            if (clickCount >= 5)
            {
                clickCount = 0;
                isAnimationActive = !isAnimationActive;
                var old = pictureBox1.Image;
                pictureBox1.Image = isAnimationActive
                    ? Properties.Resources.touhou_cirno
                    : (Image)Properties.Resources.hl_lambda;
                old?.Dispose();
            }
        }
    }
}
