
using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace JoanHunter.Memory
{
    public sealed class ProcessMemoryReader : IDisposable
    {
        // Read-only permissions
        private const uint PROCESS_VM_READ = 0x0010;
        private const uint PROCESS_QUERY_INFORMATION = 0x0400;

        private SafeProcessHandle? _handle;

        public int ProcessId { get; }

        private ProcessMemoryReader(
            int processId,
            SafeProcessHandle handle)
        {
            ProcessId = processId;
            _handle = handle;
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern SafeProcessHandle OpenProcess(
            uint dwDesiredAccess,
            bool bInheritHandle,
            int dwProcessId);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool ReadProcessMemory(
            SafeProcessHandle hProcess,
            IntPtr lpBaseAddress,
            [Out] byte[] lpBuffer,
            UIntPtr nSize,
            out UIntPtr lpNumberOfBytesRead);

        public static bool TryAttach(
            int processId,
            out ProcessMemoryReader? reader,
            out string error)
        {
            reader = null;
            error = string.Empty;

            if (processId <= 0)
            {
                error = "Invalid process ID.";
                return false;
            }

            if (!Environment.Is64BitProcess)
            {
                error = "JoanHunter must run as a 64-bit process.";
                return false;
            }

            SafeProcessHandle handle = OpenProcess(
                PROCESS_VM_READ | PROCESS_QUERY_INFORMATION,
                false,
                processId);

            if (handle.IsInvalid)
            {
                int errorCode = Marshal.GetLastWin32Error();
                handle.Dispose();

                error = new Win32Exception(errorCode).Message;
                return false;
            }

            reader = new ProcessMemoryReader(processId, handle);
            return true;
        }

        public bool TryReadBytes(
            ulong address,
            int length,
            out byte[] data,
            out string error)
        {
            data = Array.Empty<byte>();
            error = string.Empty;

            if (length <= 0)
            {
                error = "Read length must be greater than zero.";
                return false;
            }

            if (address > long.MaxValue)
            {
                error = "Address is outside the supported range.";
                return false;
            }

            SafeProcessHandle? handle = _handle;

            if (handle == null || handle.IsClosed || handle.IsInvalid)
            {
                error = "Process handle is not available.";
                return false;
            }

            byte[] buffer = new byte[length];

            bool success = ReadProcessMemory(
                handle,
                new IntPtr((long)address),
                buffer,
                new UIntPtr((uint)length),
                out UIntPtr bytesRead);

            if (!success)
            {
                int errorCode = Marshal.GetLastWin32Error();
                error = new Win32Exception(errorCode).Message;
                return false;
            }

            if (bytesRead.ToUInt64() != (ulong)length)
            {
                error = "Could not read the requested number of bytes.";
                return false;
            }

            data = buffer;
            return true;
        }

        public void Dispose()
        {
            _handle?.Dispose();
            _handle = null;
        }
    }
}