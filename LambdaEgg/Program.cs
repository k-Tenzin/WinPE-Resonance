using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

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
        private const string GameDir    = @"X:\Program Files (x86)\Half-Life-Portable";
        private const string EnginePath = @"X:\Program Files (x86)\Half-Life-Portable\xash3d.exe";
        private const string EngineArgs = "-ref soft -width 800 -height 600 +fps_max 60";

        // Magic transparency color: RGB(25, 0, 82) — matches AHK TransKey "190052".
        // Any pixel of exactly this color in the form or bitmap becomes click-through.
        private static readonly Color TransparencyColor = Color.FromArgb(25, 0, 82);

        private Process? setupProcess;
        private System.Windows.Forms.Timer? watchdog;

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
            // AppContext.BaseDirectory points to the directory containing the exe,
            // even in single-file deployments.
            string bmpPath = Path.Combine(AppContext.BaseDirectory, "lambda.bmp");
            Image lambdaImage;
            try
            {
                lambdaImage = Image.FromFile(bmpPath);
            }
            catch
            {
                // If the bmp is missing, there's nothing useful to show — bail out silently.
                BeginInvoke(new Action(Close));
                return;
            }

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

            // --- Launch Windows Setup and start watching it ---
            try
            {
                setupProcess = Process.Start(new ProcessStartInfo
                {
                    FileName = SetupExe,
                    UseShellExecute = false
                });

                if (setupProcess != null)
                {
                    setupProcess.EnableRaisingEvents = true;
                    setupProcess.Exited += OnSetupExited;
                }
            }
            catch
            {
                // Setup failed to launch (maybe the user is testing outside WinPE).
                // Keep the lambda visible so they can still click it.
            }

            // Backup polling watchdog in case the Exited event misfires
            // (rare, but matches the original AHK 1-second polling exactly).
            watchdog = new System.Windows.Forms.Timer { Interval = 1000 };
            watchdog.Tick += (s, e) =>
            {
                if (setupProcess != null && setupProcess.HasExited)
                    Application.Exit();
            };
            watchdog.Start();
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            // Send the form to the bottom of the z-order so it sits behind Setup.
            // (Matches AHK "WinSet, Bottom".)
            SetWindowPos(Handle, HWND_BOTTOM, 0, 0, 0, 0,
                SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
        }

        private void OnSetupExited(object? sender, EventArgs e)
        {
            // Process.Exited fires on a thread pool thread — marshal back to UI
            if (IsHandleCreated)
                BeginInvoke(new Action(Application.Exit));
            else
                Application.Exit();
        }

        private void LaunchHalfLife(object? sender, EventArgs e)
        {
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = EnginePath,
                    Arguments = EngineArgs,
                    WorkingDirectory = GameDir,
                    UseShellExecute = false
                });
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
