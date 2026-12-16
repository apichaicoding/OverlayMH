
using System;
using System.Diagnostics;

namespace JoanHunter.Memory
{
    public sealed record ProcessModuleInfo(
        string ModuleName,
        ulong BaseAddress,
        int ModuleSize
    );

    public static class ProcessModuleReader
    {
        public static bool TryGetMainModule(
            int processId,
            out ProcessModuleInfo? info,
            out string error)
        {
            info = null;
            error = string.Empty;

            try
            {
                using Process process =
                    Process.GetProcessById(processId);

                if (process.HasExited)
                {
                    error = "Target process has exited.";
                    return false;
                }

                ProcessModule? module =
                    process.MainModule;

                if (module == null)
                {
                    error = "Main module is unavailable.";
                    return false;
                }

                info = new ProcessModuleInfo(
                    module.ModuleName ?? "Unknown",
                    unchecked((ulong)module.BaseAddress.ToInt64()),
                    module.ModuleMemorySize
                );

                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }
    }
}