using System;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;

namespace SarahsToolkit
{
    public partial class App : Application
    {
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr FindWindow(string lpClassName, string lpWindowName);

        [DllImport("user32.dll")]
        private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        [DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr hWnd);

        private const int SW_SHOW = 5;

        private static Mutex _instanceMutex;
        private static EventWaitHandle _wakeEvent;

        public static EventWaitHandle WakeEvent => _wakeEvent;

        private void SetupCrashLogging()
        {
            string logPath;
            try
            {
                string dir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "SarahsToolkit");
                Directory.CreateDirectory(dir);
                logPath = Path.Combine(dir, "crash.log");
            }
            catch { return; }

            void WriteCrash(string source, Exception ex)
            {
                try
                {
                    string version = Assembly.GetExecutingAssembly()
                        .GetName().Version?.ToString() ?? "?";
                    File.AppendAllText(logPath,
                        $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] v{version} [{source}]" +
                        Environment.NewLine + (ex?.ToString() ?? "(no exception)") +
                        Environment.NewLine + Environment.NewLine);
                }
                catch { }
            }

            DispatcherUnhandledException += (s, e) =>
            {
                WriteCrash("ui", e.Exception);
                e.Handled = true;
            };
            AppDomain.CurrentDomain.UnhandledException += (s, e) =>
                WriteCrash("fatal", e.ExceptionObject as Exception);
            TaskScheduler.UnobservedTaskException += (s, e) =>
            {
                WriteCrash("task", e.Exception);
                e.SetObserved();
            };
        }

        protected override void OnStartup(StartupEventArgs e)
        {
            SetupCrashLogging();

            bool created = false;
            try { _instanceMutex = new Mutex(true, @"Local\Sarah.SarahsToolkit.SingleInstance", out created); }
            catch { created = true; }
            if (!created)
            {
                try
                {
                    using (var wake = EventWaitHandle.OpenExisting(@"Local\Sarah.SarahsToolkit.Wake"))
                        wake.Set();
                }
                catch { }
                try
                {
                    IntPtr hwnd = FindWindow(null, "Sarah's Toolkit");
                    if (hwnd != IntPtr.Zero)
                    {
                        ShowWindow(hwnd, SW_SHOW);
                        SetForegroundWindow(hwnd);
                    }
                }
                catch { }
                Shutdown();
                return;
            }
            try { _wakeEvent = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\Sarah.SarahsToolkit.Wake"); }
            catch { _wakeEvent = null; }

            base.OnStartup(e);

            SplashWindow splash = null;
            try
            {
                splash = new SplashWindow();
                splash.Show();
            }
            catch
            {
                splash = null;
            }
            bool startupDone = false;
            bool animationDone = false;
            var splashTimer = new System.Windows.Threading.DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(8)
            };
            void TryCloseSplash()
            {
                if (splash == null || !startupDone || !animationDone) return;
                splashTimer.Stop();
                try { splash.Close(); } catch { }
            }
            splashTimer.Tick += (s, _) =>
            {
                splashTimer.Stop();
                try { splash?.Close(); } catch { }
            };
            splashTimer.Start();
            if (splash != null)
                splash.AnimationFinished += (s, _) => { animationDone = true; TryCloseSplash(); };

            Dispatcher.BeginInvoke(new Action(() =>
            {
                try
                {
                    var main = new MainWindow();
                    main.StartupComplete += (s, _) => { startupDone = true; TryCloseSplash(); };
                    MainWindow = main;
                    main.Show();
                }
                catch
                {
                    Shutdown();
                }
            }), System.Windows.Threading.DispatcherPriority.Background);
        }
    }
}
