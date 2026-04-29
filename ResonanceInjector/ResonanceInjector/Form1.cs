using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;

namespace ResonanceInjector
{
    public partial class Form1 : Form
    {
        public Form1()
        {
            InitializeComponent();

            // lock the window size so it stays looking clean
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            // try to find half-life automatically when the app opens
            AutoDetectHalfLife();
        }

        private void AutoDetectHalfLife()
        {
            try
            {
                // peek into the registry to find where steam is installed
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam"))
                {
                    if (key != null)
                    {
                        string steamPath = key.GetValue("SteamPath") as string;
                        if (!string.IsNullOrEmpty(steamPath))
                        {
                            // fix weird forward slashes from the registry
                            steamPath = steamPath.Replace('/', '\\');

                            string hlPath = Path.Combine(steamPath, @"steamapps\common\Half-Life");

                            // check if the folder exists and has hw.dll (the old build)
                            if (Directory.Exists(hlPath) && File.Exists(Path.Combine(hlPath, "hw.dll")))
                            {
                                txtHlDir.Text = hlPath;
                            }
                            else
                            {
                                // warn them but let the app open anyway
                                MessageBox.Show("Could not automatically detect the older build of Half-Life.\n\nPlease ensure the game is installed via Steam and set to the 'steam_legacy' beta branch.", "Half-Life Not Found", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            }
                        }
                    }
                }
            }
            catch
            {
                // silently fail if registry reading messes up, they can just browse manually
            }
        }

        private void btnBrowseHl_Click(object sender, EventArgs e)
        {
            using (FolderBrowserDialog fbd = new FolderBrowserDialog())
            {
                fbd.Description = "Select your Steam Half-Life folder";
                if (fbd.ShowDialog() == DialogResult.OK)
                {
                    // make sure it actually has a valve folder inside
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
                    // gently warn them if it doesn't look like a standard windows 10/11 iso
                    string fileName = Path.GetFileName(ofd.FileName).ToLower();
                    if (!fileName.Contains("win") && !fileName.Contains("10") && !fileName.Contains("11"))
                    {
                        var result = MessageBox.Show("This file doesn't look like a standard Windows 10/11 ISO. Are you sure you want to proceed?", "Verify ISO", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                        if (result == DialogResult.No) return;
                    }

                    txtWindowsIso.Text = ofd.FileName;

                    // automatically generate the export path based on the iso they picked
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

                // use the auto-generated path as the default if it exists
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
            // close the program
            Application.Exit();
        }

        private void lnkGithub_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            // open github in the default browser
            Process.Start(new ProcessStartInfo("https://github.com/k-Tenzin/WinPE-Resonance") { UseShellExecute = true });
        }

        private async void btnInject_Click(object sender, EventArgs e)
        {
            // basic safety check
            if (string.IsNullOrEmpty(txtHlDir.Text) || string.IsNullOrEmpty(txtWindowsIso.Text) || string.IsNullOrEmpty(txtExportLoc.Text))
            {
                MessageBox.Show("Please fill out all three paths before injecting.", "Missing Information", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // lock the UI so they don't click it twice
            btnInject.Enabled = false;
            btnInject.Text = "Extracting ISO... Please wait.";

            string baseTemp = Path.Combine(Path.GetTempPath(), "ResonanceBuild");
            string isoExtractDir = Path.Combine(baseTemp, "ISO_Files");
            string mountDir = Path.Combine(baseTemp, "Mount");
            string toolsDir = Path.Combine(baseTemp, "Tools");

            try
            {
                // run the heavy lifting in a background thread so the app doesn't freeze
                await Task.Run(() =>
                {
                    // clean up any old failed builds
                    if (Directory.Exists(baseTemp)) Directory.Delete(baseTemp, true);
                    Directory.CreateDirectory(isoExtractDir);
                    Directory.CreateDirectory(mountDir);
                    Directory.CreateDirectory(toolsDir);

                    // extract our embedded tools to the temp folder
                    ExtractResource("ResonanceInjector.7z.exe", Path.Combine(toolsDir, "7z.exe"));
                    ExtractResource("ResonanceInjector.7z.dll", Path.Combine(toolsDir, "7z.dll"));
                    ExtractResource("ResonanceInjector.oscdimg.exe", Path.Combine(toolsDir, "oscdimg.exe"));

                    // extract the windows iso using 7-zip
                    RunCLI(Path.Combine(toolsDir, "7z.exe"), $"x \"{txtWindowsIso.Text}\" -o\"{isoExtractDir}\" -y");

                    // update UI safely from the background thread
                    this.Invoke(new Action(() => btnInject.Text = "Mounting WIM... (Requires Admin)"));

                    // mount the windows pre-installation environment (boot.wim)
                    string wimPath = Path.Combine(isoExtractDir, @"sources\boot.wim");
                    RunCLI("dism.exe", $"/Mount-Image /ImageFile:\"{wimPath}\" /Index:1 /MountDir:\"{mountDir}\"");

                    // inject the payload
                    this.Invoke(new Action(() => btnInject.Text = "Injecting Half-Life Assets..."));

                    string destGamesDir = Path.Combine(mountDir, @"Program Files\Half-Life");
                    Directory.CreateDirectory(destGamesDir);

                    // move the valve folder into the WinPE image
                    RunCLI("xcopy.exe", $"\"{txtHlDir.Text}\\*\" \"{destGamesDir}\\\" /E /I /H /Y");

                    // unmount and save the WIM
                    this.Invoke(new Action(() => btnInject.Text = "Saving Image..."));
                    RunCLI("dism.exe", $"/Unmount-Image /MountDir:\"{mountDir}\" /Commit");

                    // repackage the new bootable iso
                    this.Invoke(new Action(() => btnInject.Text = "Compiling new ISO..."));

                    // oscdimg parameters for a standard UEFI/BIOS bootable Windows ISO
                    string bootData = $"-m -o -u2 -udfver102 -bootdata:2#p0,e,b\"{isoExtractDir}\\boot\\etfsboot.com\"#pEF,e,b\"{isoExtractDir}\\efi\\microsoft\\boot\\efisys.bin\"";
                    RunCLI(Path.Combine(toolsDir, "oscdimg.exe"), $"{bootData} \"{isoExtractDir}\" \"{txtExportLoc.Text}\"");

                    // clean up temp files to save space
                    Directory.Delete(baseTemp, true);
                });

                MessageBox.Show("Injection Complete! Your bootable Half-Life ISO is ready.", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Something went wrong during injection:\n\n{ex.Message}", "Fatal Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                // unlock the UI
                btnInject.Enabled = true;
                btnInject.Text = "Inject";
            }
        }

        // pulls the tools out of your app's backpack
        private void ExtractResource(string resourceName, string outPath)
        {
            using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(resourceName))
            {
                if (stream == null) throw new Exception($"Could not find embedded file: {resourceName}. Did you set the Build Action to Embedded Resource?");
                using (FileStream fileStream = new FileStream(outPath, FileMode.Create))
                {
                    stream.CopyTo(fileStream);
                }
            }
        }

        // runs the black terminal windows invisibly in the background
        private void RunCLI(string exePath, string arguments)
        {
            ProcessStartInfo psi = new ProcessStartInfo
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
                process.WaitForExit();
                if (process.ExitCode != 0)
                {
                    string error = process.StandardError.ReadToEnd();
                    throw new Exception($"CLI Tool failed ({Path.GetFileName(exePath)}).\nError: {error}");
                }
            }
        }
    }
}