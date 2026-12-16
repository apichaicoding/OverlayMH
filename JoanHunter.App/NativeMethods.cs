using System.Runtime.InteropServices;

namespace JoanHunter.App;

internal static class NativeMethods
{
    private const string DllName = "JoanHunter.Native.dll";

    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
    internal static extern int JoanHunter_Start();

    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
    internal static extern void JoanHunter_Stop();

    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
    internal static extern int JoanHunter_GetStatus();

    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
    internal static extern uint JoanHunter_GetVersion();
}