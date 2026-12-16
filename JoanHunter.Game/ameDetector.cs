
using System;
using System.Diagnostics;

namespace JoanHunter.Game
{
    public sealed class GameDetector
    {
        private const string TargetProcessName =
            "MonsterHunterWorld";

        public GameProcessInfo? FindGame()
        {
            Process[] processes;

            try
            {
                processes = Process.GetProcessesByName(
                    TargetProcessName);
            }
            catch
            {
                return null;
            }

            foreach (Process process in processes)
            {
                using (process)
                {
                    try
                    {
                        if (!process.HasExited)
                        {
                            return new GameProcessInfo(
                                process.Id,
                                process.ProcessName);
                        }
                    }
                    catch (InvalidOperationException)
                    {
                        // Process may have exited during detection.
                    }
                    catch (System.ComponentModel.Win32Exception)
                    {
                        // Process information is unavailable.
                    }
                }
            }

            return null;
        }
    }

    public sealed record GameProcessInfo(
        int ProcessId,
        string ProcessName);
}
