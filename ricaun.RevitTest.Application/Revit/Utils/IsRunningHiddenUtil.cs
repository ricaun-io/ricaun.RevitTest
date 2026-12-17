using System;
using System.Diagnostics;
using System.Threading.Tasks;

namespace ricaun.RevitTest.Application.Revit.Utils;

internal class IsRunningHiddenUtil
{
    public static void Initialize()
    {
        var hostId = Environment.GetEnvironmentVariable("RICAUN_REVITTEST_HOST_PID");
        if (int.TryParse(hostId, out int hostPid) && hostPid > 0)
        {
            KillCurrentProcessWhenHostExit(hostPid);
            UpdateMainWindow();
        }
    }

    private static void UpdateMainWindow()
    {
        var main = UIFramework.MainWindow.getMainWnd();
        if (main.IsRunningHidden) main.ShowInTaskbar = false;
    }

    private static void KillCurrentProcessWhenHostExit(int hostPid)
    {
        Task.Factory.StartNew(() =>
        {
            try
            {
                using (Process process = Process.GetProcessById(hostPid))
                {
                    process.WaitForExit();
                }
            }
            catch (ArgumentException)
            {
                // Host process does not exist.
            }
            Process.GetCurrentProcess().Kill();
        }, TaskCreationOptions.LongRunning);
    }
}
