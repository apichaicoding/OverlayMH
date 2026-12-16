
using System;
using System.IO;
using System.Windows;
using System.Windows.Threading;

namespace JoanHunter.App
{
    public partial class App : Application
    {
        private bool _nativeStarted;

        private const uint ExpectedNativeVersion = 0x00010000;

        public App()
        {
            DispatcherUnhandledException +=
                App_DispatcherUnhandledException;

            AppDomain.CurrentDomain.UnhandledException +=
                CurrentDomain_UnhandledException;
        }

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            try
            {
                uint version = NativeMethods.JoanHunter_GetVersion();

                if (version != ExpectedNativeVersion)
                {
                    throw new InvalidOperationException(
                        $"Native API version mismatch. " +
                        $"Expected: 0x{ExpectedNativeVersion:X8}, " +
                        $"Actual: 0x{version:X8}");
                }

                int result = NativeMethods.JoanHunter_Start();

                if (result != 1)
                {
                    throw new InvalidOperationException(
                        "JoanHunter Native runtime failed to start.");
                }

                _nativeStarted = true;

                int status = NativeMethods.JoanHunter_GetStatus();

                if (status != 1)
                {
                    throw new InvalidOperationException(
                        $"Unexpected Native runtime status: {status}");
                }
            }
            catch (Exception ex)
            {
                WriteErrorLog(ex);

                MessageBox.Show(
                    ex.ToString(),
                    "JoanHunter Native Startup Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);

                Shutdown(-1);
            }
        }

        protected override void OnExit(ExitEventArgs e)
        {
            if (_nativeStarted)
            {
                try
                {
                    NativeMethods.JoanHunter_Stop();
                    _nativeStarted = false;
                }
                catch (Exception ex)
                {
                    WriteErrorLog(ex);
                }
            }

            base.OnExit(e);
        }

        private void App_DispatcherUnhandledException(
            object sender,
            DispatcherUnhandledExceptionEventArgs e)
        {
            WriteErrorLog(e.Exception);

            MessageBox.Show(
                e.Exception.ToString(),
                "JoanHunter Startup Error",
                MessageBoxButton.OK,
                MessageBoxImage.Error);

            e.Handled = true;
            Shutdown();
        }

        private void CurrentDomain_UnhandledException(
            object sender,
            UnhandledExceptionEventArgs e)
        {
            if (e.ExceptionObject is Exception exception)
                WriteErrorLog(exception);
        }

        private static void WriteErrorLog(Exception exception)
        {
            try
            {
                string path = Path.Combine(
                    AppContext.BaseDirectory,
                    "startup-error.txt");

                File.AppendAllText(
                    path,
                    $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}]\n" +
                    exception + "\n\n");
            }
            catch
            {
                // Ignore logging errors.
            }
        }
    }
}
