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

        private void Form1_Load(object sender, EventArgs e)
        {
            AutoDetectHalfLife();
        }

        // try to find half-life automatically when the app opens
        private void AutoDetectHalfLife()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam"))
                {
                    if (key != null)
                    {
                        string steamPath = key.GetValue("SteamPath") as string;
                        if (!string.IsNullOrEmpty(steamPath))
                        {
                            steamPath = steamPath.Replace('/', '\\');

                            string hlPath = Path.Combine(steamPath, @"steamapps\common\Half-Life");

                            if (Directory.Exists(hlPath) && File.Exists(Path.Combine(hlPath, "hw.dll")))
                            {
                                txtHlDir.Text = hlPath;
                            }
                            else
                            {
                                MessageBox.Show("Could not automatically detect the older build of Half-Life.\n\nPlease ensure the game is installed via Steam and set to the 'steam_legacy' beta branch.", "Half-Life Not Found", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            }
                        }
                    }
                }
            }
            catch
            {
                // silently fail if registry reading messes up
            }
        }

        private void btnBrowseHl_Click(object sender, EventArgs e)
        {
            using (FolderBrowserDialog fbd = new FolderBrowserDialog())
            {
                fbd.Description = "Select your Steam Half-Life folder";
                if (fbd.ShowDialog() == DialogResult.OK)
                {
                    if (Directory.Exists(Path.Combine(fbd.SelectedPath, "valve")))
                    {
                        txtHlDir.Text = fbd.SelectedPath;
                    }
                    else
                    {
                        MessageBox.Show("This does not appear to be a valid Half-Life directory.\n\nCould not find the 'valve' asset folder.", "Invalid Game Directory", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }

        private void btnBrowseIso_Click(object sender, EventArgs e)
        {
            using (OpenFileDialog ofd = new OpenFileDialog())
            {
                ofd.Title = "Select Windows ISO";
                ofd.Filter = "Windows ISO Files (*.iso)|*.iso";
                if (ofd.ShowDialog() == DialogResult.OK)
                {
                    string fileName = Path.GetFileName(ofd.FileName).ToLower();
                    if (!fileName.Contains("win") && !fileName.Contains("10") && !fileName.Contains("11"))
                    {
                        var result = MessageBox.Show("This file doesn't look like a standard Windows 10/11 ISO. Are you sure you want to proceed?", "Verify ISO", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                        if (result == DialogResult.No) return;
                    }

                    txtWindowsIso.Text = ofd.FileName;

                    string isoDirectory = Path.GetDirectoryName(ofd.FileName);
                    string isoNameOnly = Path.GetFileNameWithoutExtension(ofd.FileName);
                    string exportPath = Path.Combine(isoDirectory, isoNameOnly + "-HL.iso");

                    txtExportLoc.Text = exportPath;
                }
            }
        }

        private void btnBrowseExport_Click(object sender, EventArgs e)
        {
            using (SaveFileDialog sfd = new SaveFileDialog())
            {
                sfd.Title = "Select where to save the injected ISO";
                sfd.Filter = "ISO Files (*.iso)|*.iso";

                if (!string.IsNullOrEmpty(txtExportLoc.Text))
                {
                    sfd.InitialDirectory = Path.GetDirectoryName(txtExportLoc.Text);
                    sfd.FileName = Path.GetFileName(txtExportLoc.Text);
                }
                else
                {
                    sfd.FileName = "Windows-HL.iso";
                }

                if (sfd.ShowDialog() == DialogResult.OK)
                {
                    txtExportLoc.Text = sfd.FileName;
                }
            }
        }

        private void btnCancel_Click(object sender, EventArgs e)
        {
            Application.Exit();
        }

        private void lnkGithub_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            Process.Start(new ProcessStartInfo("https://github.com/k-Tenzin/WinPE-Resonance") { UseShellExecute = true });
        }

        // FIX: helper to update button text safely from any thread
        private void SetStatus(string text) =>
            this.Invoke(new Action(() => btnInject.Text = text));

        private async void btnInject_Click(object sender, EventArgs e)
        {
            // basic safety check
            if (string.IsNullOrEmpty(txtHlDir.Text) || string.IsNullOrEmpty(txtWindowsIso.Text) || string.IsNullOrEmpty(txtExportLoc.Text))
            {
                MessageBox.Show("Please fill out all three paths before injecting.", "Missing Information", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // FIX: capture UI values on the UI thread before entering the background task
            string hlDir = txtHlDir.Text;
            string windowsIso = txtWindowsIso.Text;
            string exportLoc = txtExportLoc.Text;

            // lock the UI
            btnInject.Enabled = false;
            btnInject.Text = "Extracting ISO... Please wait.";

            string baseTemp = Path.Combine(Path.GetTempPath(), "ResonanceBuild");
            string isoExtractDir = Path.Combine(baseTemp, "ISO_Files");
            string mountDir = Path.Combine(baseTemp, "Mount");
            string toolsDir = Path.Combine(baseTemp, "Tools");

            try
            {
                await Task.Run(() =>
                {
                    if (Directory.Exists(baseTemp)) Directory.Delete(baseTemp, true);
                    Directory.CreateDirectory(isoExtractDir);
                    Directory.CreateDirectory(mountDir);
                    Directory.CreateDirectory(toolsDir);

                    // extract our embedded tools
                    ExtractResource("ResonanceInjector.7z.exe", Path.Combine(toolsDir, "7z.exe"));
                    ExtractResource("ResonanceInjector.7z.dll", Path.Combine(toolsDir, "7z.dll"));
                    ExtractResource("ResonanceInjector.oscdimg.exe", Path.Combine(toolsDir, "oscdimg.exe"));

                    // FIX: use captured local variables instead of accessing TextBoxes on background thread
                    RunCLI(Path.Combine(toolsDir, "7z.exe"), $"x \"{windowsIso}\" -o\"{isoExtractDir}\" -y");

                    SetStatus("Mounting WIM... (Requires Admin)");

                    string wimPath = Path.Combine(isoExtractDir, @"sources\boot.wim");
                    RunCLI("dism.exe", $"/Mount-Image /ImageFile:\"{wimPath}\" /Index:1 /MountDir:\"{mountDir}\"");

                    SetStatus("Injecting Half-Life Assets...");

                    string destGamesDir = Path.Combine(mountDir, @"Program Files\Half-Life");
                    Directory.CreateDirectory(destGamesDir);

                    RunCLI("xcopy.exe", $"\"{hlDir}\\*\" \"{destGamesDir}\\\" /E /I /H /Y");

                    SetStatus("Saving Image...");
                    RunCLI("dism.exe", $"/Unmount-Image /MountDir:\"{mountDir}\" /Commit");

                    SetStatus("Compiling new ISO...");

                    string bootData = $"-m -o -u2 -udfver102 -bootdata:2#p0,e,b\"{isoExtractDir}\\boot\\etfsboot.com\"#pEF,e,b\"{isoExtractDir}\\efi\\microsoft\\boot\\efisys.bin\"";
                    RunCLI(Path.Combine(toolsDir, "oscdimg.exe"), $"{bootData} \"{isoExtractDir}\" \"{exportLoc}\"");
                });

                MessageBox.Show("Injection Complete! Your bootable Half-Life ISO is ready.", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Something went wrong during injection:\n\n{ex.Message}", "Fatal Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                // FIX: temp cleanup moved to finally so it always runs, even on failure
                if (Directory.Exists(baseTemp))
                {
                    try { Directory.Delete(baseTemp, true); } catch { /* best-effort cleanup */ }
                }

                btnInject.Enabled = true;
                btnInject.Text = "Inject";
            }
        }

        // pulls the tools out of the embedded resources
        private void ExtractResource(string resourceName, string outPath)
        {
            // FIX: flattened nested usings with C# 8+ using declarations
            using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(resourceName)
                ?? throw new Exception($"Could not find embedded file: {resourceName}.");
            using var fileStream = new FileStream(outPath, FileMode.Create);
            stream.CopyTo(fileStream);
        }

        // runs the command line interface tools invisibly
        private void RunCLI(string exePath, string arguments)
        {
            var psi = new ProcessStartInfo
            {
                FileName = exePath,
                Arguments = arguments,
                CreateNoWindow = true,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };

            using (Process process = Process.Start(psi))
            {
                // FIX: drain stderr BEFORE WaitForExit to prevent deadlock on full buffer
                string error = process.StandardError.ReadToEnd();
                process.WaitForExit();

                if (process.ExitCode != 0)
                    throw new Exception($"CLI Tool failed ({Path.GetFileName(exePath)}).\nError: {error}");
            }
        }

        // toggles the image upon clicking the picture box multiple times
        private void pictureBox1_Click(object sender, EventArgs e)
        {
            // FIX: capture DateTime.Now once to avoid two slightly different timestamps
            var now = DateTime.Now;
            clickCount = (now - lastClickTime).TotalSeconds <= 1.0 ? clickCount + 1 : 1;
            lastClickTime = now;

            if (clickCount >= 5)
            {
                clickCount = 0;
                isAnimationActive = !isAnimationActive;

                // FIX: dispose old image before replacing to avoid GDI resource leak
                var old = pictureBox1.Image;

                if (isAnimationActive)
                {
                    // Pull the GIF directly from the embedded .resx resources!
                    pictureBox1.Image = Properties.Resources.touhou_cirno;
                }
                else
                {
                    pictureBox1.Image = (Image)Properties.Resources.hl_lambda;
                }

                old?.Dispose();
            }
        }
    }
}