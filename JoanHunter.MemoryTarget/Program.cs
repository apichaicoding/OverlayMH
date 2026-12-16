
using System;
using System.Runtime.InteropServices;

namespace JoanHunter.MemoryTarget
{
    internal class Program
    {
        private static void Main()
        {
            const int testValue = 123456789;

            IntPtr memoryAddress = Marshal.AllocHGlobal(sizeof(int));

            try
            {
                Marshal.WriteInt32(memoryAddress, testValue);

                Console.WriteLine("================================");
                Console.WriteLine("   JoanHunter Memory Target");
                Console.WriteLine("================================");

                Console.WriteLine($"Process ID : {Environment.ProcessId}");
                Console.WriteLine($"Test Value : {testValue}");
                Console.WriteLine(
                    $"Memory Address : 0x{memoryAddress.ToInt64():X}");

                Console.WriteLine();
                Console.WriteLine("Memory is ready.");
                Console.WriteLine("Keep this window open while testing.");
                Console.WriteLine("Press ENTER to exit.");

                Console.ReadLine();
            }
            finally
            {
                Marshal.FreeHGlobal(memoryAddress);
            }
        }
    }
}