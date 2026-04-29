using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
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

        public Form1()
        {
            InitializeComponent();
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            pictureBox1.BackColor = Color.Transparent;
        }

        private void Form1_Load(object sender, EventArgs e) => AutoDetectHalfLife();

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

        private void btnCancel_Click(object sender, EventArgs e) => Application.Exit();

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
                    SetStatus("Mounting WIM...", 25);
                    SetMarquee(true);
                    RunCLI("dism.exe", $"/Mount-Image /ImageFile:\"{Path.Combine(isoExtractDir, @"sources\boot.wim")}\" /Index:1 /MountDir:\"{mountDir}\"");
                    SetMarquee(false);

                    // --- Step 3: Inject engine binaries ---
                    SetStatus("Injecting Engine...", 45);
                    string gameDir = Path.Combine(mountDir, @"Program Files\Half-Life");
                    Directory.CreateDirectory(gameDir);
                    RunCLI(Path.Combine(toolsDir, "7z.exe"), $"x \"{Path.Combine(toolsDir, "engine.zip")}\" -o\"{gameDir}\" -y");

                    // --- Step 4: Overlay user's valve assets ---
                    SetStatus("Injecting Valve Assets...", 60);
                    RunCLI("xcopy.exe", $"\"{Path.Combine(hlDir, "valve")}\\*\" \"{Path.Combine(gameDir, "valve")}\\\" /E /I /H /Y");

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
                MessageBox.Show("Injection Complete! Your bootable Half-Life ISO is ready.", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Something went wrong during injection:\n\n{ex.Message}", "Fatal Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                // Always clean up temp files and reset the UI
                if (Directory.Exists(baseTemp)) try { Directory.Delete(baseTemp, true); } catch { }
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
