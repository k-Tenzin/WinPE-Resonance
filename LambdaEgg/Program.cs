using System.Diagnostics;
using System.Runtime.InteropServices;

namespace LambdaEgg
{
    // C# port of the original LambdaEgg.ahk launcher.
    // Behavior is identical: shows a transparent Lambda overlay behind Windows Setup,
    // launches setup.exe, watches it, and launches Half-Life when the lambda is clicked.
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            ApplicationConfiguration.Initialize();
            Application.Run(new LambdaForm());
        }
    }

    public class LambdaForm : Form
    {
        // ==========================================
        // CONFIGURATION (mirrors LambdaEgg.ahk)
        // ==========================================
        private const string SetupExe   = @"X:\setup.exe";
        private const string SetupProcessName = "setup"; // for Process.GetProcessesByName (no .exe)
        private const string GameDir    = @"X:\Program Files (x86)\Half-Life-Portable";
        private const string EnginePath = @"X:\Program Files (x86)\Half-Life-Portable\xash3d.exe";
        private const string EngineArgs = "-ref soft -width 800 -height 600 +fps_max 60 -dev 2";

        // Magic transparency color: RGB(25, 0, 82) — matches AHK TransKey "190052".
        // Any pixel of exactly this color in the form or bitmap becomes click-through.
        private static readonly Color TransparencyColor = Color.FromArgb(25, 0, 82);

        private System.Windows.Forms.Timer? watchdog;
        private DateTime watchdogStart;
        // Grace period before the watchdog starts caring about setup.exe being gone.
        // Without this, the watchdog can fire before setup has registered in the process list
        // and we exit immediately. Mirrors the AHK Sleep, 3000.
        private static readonly TimeSpan WatchdogGracePeriod = TimeSpan.FromSeconds(3);

        // Don't steal focus when the form first appears (matches AHK "NoActivate")
        protected override bool ShowWithoutActivation => true;

        // Add WS_EX_TOOLWINDOW so we don't appear in Alt-Tab (matches AHK "+ToolWindow")
        protected override CreateParams CreateParams
        {
            get
            {
                const int WS_EX_TOOLWINDOW = 0x80;
                var cp = base.CreateParams;
                cp.ExStyle |= WS_EX_TOOLWINDOW;
                return cp;
            }
        }

        public LambdaForm()
        {
            // --- Window styling: borderless, transparent, no taskbar entry ---
            FormBorderStyle = FormBorderStyle.None;
            BackColor = TransparencyColor;
            TransparencyKey = TransparencyColor;
            StartPosition = FormStartPosition.CenterScreen;
            ShowInTaskbar = false;
            TopMost = false;

            // --- Load lambda.bmp from same directory as the exe ---
            // CRITICAL: In a single-file self-contained build, AppContext.BaseDirectory
            // points to a temp extraction folder (%TEMP%\.net\...), NOT the exe's actual
            // location. We must use Environment.ProcessPath to find the real exe directory.
            string exeDir = Path.GetDirectoryName(Environment.ProcessPath ?? string.Empty) ?? string.Empty;
            string bmpPath = Path.Combine(exeDir, "lambda.bmp");

            // Set the working directory to match the exe's location so any relative
            // paths (including the engine launch later) resolve correctly.
            try { Directory.SetCurrentDirectory(exeDir); } catch { }

            Image lambdaImage;
            bool hasRealImage;
            try
            {
                lambdaImage = Image.FromFile(bmpPath);
                hasRealImage = true;
            }
            catch
            {
                // Without the bmp the launcher has no UI. Show a fallback invisible form
                // so the process stays alive (matches AHK's #Persistent behavior) and the
                // watchdog still functions. Otherwise winpeshl reboots immediately.
                ClientSize = new Size(1, 1);
                Opacity = 0;
                lambdaImage = new Bitmap(1, 1);
                hasRealImage = false;
            }

            if (hasRealImage)
            {
                ClientSize = lambdaImage.Size;

                var pictureBox = new PictureBox
                {
                    Image = lambdaImage,
                    Location = new Point(0, 0),
                    Size = lambdaImage.Size,
                    SizeMode = PictureBoxSizeMode.AutoSize,
                    BackColor = TransparencyColor,
                    Cursor = Cursors.Hand
                };
                pictureBox.Click += LaunchHalfLife;
                Controls.Add(pictureBox);
            }

            // --- Launch Windows Setup ---
            // We deliberately do NOT track this Process object for the watchdog.
            // Earlier behavior tied the watchdog to whichever process was last spawned,
            // which meant closing the game (xash3d.exe) could trigger the reboot path.
            // The watchdog below polls by process NAME so only setup.exe matters.
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = SetupExe,
                    UseShellExecute = false
                });
            }
            catch
            {
                // Setup failed to launch (maybe the user is testing outside WinPE).
                // Keep the lambda visible so they can still click it.
            }

            // Watchdog: every 1s, check whether ANY process named setup.exe is running.
            // If the answer is no AND we're past the grace period, exit so winpeshl reboots.
            // This explicitly ignores xash3d.exe so opening / closing the game is free.
            watchdogStart = DateTime.UtcNow;
            watchdog = new System.Windows.Forms.Timer { Interval = 1000 };
            watchdog.Tick += (s, e) =>
            {
                // During the grace period, do nothing. Setup needs a moment to appear.
                if (DateTime.UtcNow - watchdogStart < WatchdogGracePeriod) return;

                bool setupRunning;
                try
                {
                    setupRunning = Process.GetProcessesByName(SetupProcessName).Length > 0;
                }
                catch
                {
                    // If we can't enumerate processes for any reason, assume setup is
                    // still alive rather than risk an unwanted reboot.
                    setupRunning = true;
                }

                if (!setupRunning) Application.Exit();
            };
            watchdog.Start();
        }

        // Dispose of the watchdog Timer when the form closes.
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                watchdog?.Stop();
                watchdog?.Dispose();
                watchdog = null;
            }
            base.Dispose(disposing);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            // Send the form to the bottom of the z-order so it sits behind Setup.
            // (Matches AHK "WinSet, Bottom".)
            SetWindowPos(Handle, HWND_BOTTOM, 0, 0, 0, 0,
                SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
        }

        private void LaunchHalfLife(object? sender, EventArgs e)
        {
            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = EnginePath,
                    Arguments = EngineArgs,
                    WorkingDirectory = GameDir,
                    UseShellExecute = false
                };
                psi.EnvironmentVariables["SDL_AUDIODRIVER"] = "wasapi";
                Process.Start(psi);
            }
            catch
            {
                // Don't crash the launcher if the engine is missing — just ignore the click.
            }
        }

        // --- Win32 z-order interop ---
        private static readonly IntPtr HWND_BOTTOM = new(1);
        private const uint SWP_NOSIZE = 0x0001;
        private const uint SWP_NOMOVE = 0x0002;
        private const uint SWP_NOACTIVATE = 0x0010;

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool SetWindowPos(
            IntPtr hWnd, IntPtr hWndInsertAfter,
            int X, int Y, int cx, int cy, uint uFlags);
    }
}
