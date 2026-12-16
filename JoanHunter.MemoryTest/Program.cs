
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;

using JoanHunter.Game;
using JoanHunter.Memory;

namespace JoanHunter.MemoryTest
{
    internal class Program
    {
        private static void Main()
        {
            Console.WriteLine("================================");
            Console.WriteLine(" JoanHunter Quest Data Test");
            Console.WriteLine("================================");

            var sessionManager = new MhwGameSession();

            Console.WriteLine();
            Console.WriteLine("Connecting to Monster Hunter: World...");

            if (!sessionManager.TryConnect(
                out MhwGameSessionInfo? session,
                out string error) || session == null)
            {
                Console.WriteLine("CONNECTION FAILED");
                Console.WriteLine(error);
                return;
            }

            Console.WriteLine("CONNECTION SUCCESS");
            Console.WriteLine($"PID         : {session.ProcessId}");
            Console.WriteLine($"Base        : 0x{session.ModuleBaseAddress:X}");
            Console.WriteLine($"Module Size : {session.ModuleSize:N0}");

            if (!ProcessMemoryReader.TryAttach(
                session.ProcessId,
                out ProcessMemoryReader? memory,
                out error) || memory == null)
            {
                Console.WriteLine("ATTACH FAILED");
                Console.WriteLine(error);
                return;
            }

            using (memory)
            {

                Console.WriteLine();
                Console.WriteLine("================================");
                Console.WriteLine(" POINTER CHAIN DIAGNOSTIC");
                Console.WriteLine("================================");

                ulong sessionRoot =
                    session.ModuleBaseAddress + 0x051C46B8;

                Console.WriteLine(
                    $"Module Base: 0x{session.ModuleBaseAddress:X}");

                TracePointerChain(
                    memory,
                    "SESSION CHAIN",
                    sessionRoot,
                    new[] { 0x258, 0x10, 0x6574 });

                TracePointerChain(
                    memory,
                    "DAMAGE CHAIN",
                    sessionRoot,
                    new[] { 0x258, 0x38, 0x450, 0x8, 0x48 });

                ulong partyRoot =
                    session.ModuleBaseAddress + 0x05013530;
                ulong partyArrayAddress = 0;

                TracePointerChain(
                    memory,
                    "PARTY CHAIN",
                    partyRoot,
                    new[] { 0x1AB0 });

                // Dynamically inspect the current pointer structure.
                // Do not use hardcoded heap addresses.
                if (TryReadPointer(
                    memory,
                    partyRoot,
                    out ulong partyPointer,
                    out error))
                {
                    partyArrayAddress = partyPointer + 0x1AB0;

                    Console.WriteLine();
                    Console.WriteLine("================================");
                    Console.WriteLine(" PARTY MEMORY DUMP");
                    Console.WriteLine("================================");

                    Console.WriteLine($"Party Pointer : 0x{partyPointer:X}");
                    Console.WriteLine($"Array Address : 0x{partyArrayAddress:X}");

                    DumpMemory(
                        memory,
                        partyArrayAddress,
                        0x200);

                    Console.WriteLine();
                    Console.WriteLine("================================");
                    Console.WriteLine(" PARTY MEMBER POINTER TARGETS");
                    Console.WriteLine("================================");
                }
                else
                {
                    Console.WriteLine("PARTY POINTER READ FAILED");
                    Console.WriteLine(error);
                }

                Console.WriteLine();
                Console.WriteLine("================================");
                Console.WriteLine(" END DIAGNOSTIC");
                Console.WriteLine("================================");

                Console.WriteLine();
                Console.WriteLine();
                Console.WriteLine("================================");
                Console.WriteLine(" DAMAGE CHANGE TEST");
                Console.WriteLine("================================");

                Console.WriteLine("BASELINE: Joan structure before attack");

                if (TryReadPointer(
                    memory,
                    partyArrayAddress,
                    out ulong joanAddress,
                    out error))
                {
                    DumpMemory(memory, joanAddress, 0x2A0);
                    DumpPointerTargets(memory, joanAddress);

                    Console.WriteLine("\n========== HUNTER DATA BASELINE ==========");

                    DumpMemory(memory, 0x108D58710, 0x200);
                    DumpMemory(memory, 0x108D587A0, 0x200);

                    Console.WriteLine();
                    Console.WriteLine("================================");
                    Console.WriteLine(" ACTION REQUIRED");
                    Console.WriteLine("================================");
                    Console.WriteLine("1. Return to the game.");
                    Console.WriteLine("2. Hit the monster ONCE.");
                    Console.WriteLine("3. Return here and press any key.");

                    Console.ReadKey();

                    Console.WriteLine();
                    Console.WriteLine("AFTER ATTACK: Joan structure");

                    if (TryReadPointer(
                        memory,
                        partyArrayAddress,
                        out joanAddress,
                        out error))
                    {
                        DumpMemory(memory, joanAddress, 0x2A0);
                        DumpPointerTargets(memory, joanAddress);

                        Console.WriteLine("\n========== HUNTER DATA AFTER ATTACK ==========");

                        DumpMemory(memory, 0x108D58710, 0x200);
                        DumpMemory(memory, 0x108D587A0, 0x200);
                    }
                    else
                    {
                        Console.WriteLine("JOAN POINTER READ FAILED");
                        Console.WriteLine(error);
                    }
                }
                else
                {
                    Console.WriteLine("JOAN POINTER READ FAILED");
                    Console.WriteLine(error);
                }

                Console.WriteLine();
                Console.WriteLine("Press any key to start monitoring...");
                Console.ReadKey();

                var questReader = new MhwQuestDataReader(memory, session);
                var timerReader = new MhwQuestTimerReader(memory, session);
                var monsterReader = new MhwMonsterReader(memory, session);
                var partyReader = new MhwPartyDamageReader(memory, session);

                var stopwatch = Stopwatch.StartNew();

                Console.WriteLine();
                Console.WriteLine("Starting Quest Data monitoring...");
                Console.WriteLine("Duration: 30 seconds");
                Console.WriteLine("Refresh: 1000 ms");
                Console.WriteLine();
                Thread.Sleep(1500);

                while (stopwatch.Elapsed.TotalSeconds < 30)
                {
                    Console.Clear();

                    Console.WriteLine("================================");
                    Console.WriteLine(" JoanHunter Quest Data Test");
                    Console.WriteLine("================================");

                    Console.WriteLine(
                        $"Elapsed : {stopwatch.Elapsed.TotalSeconds:F1}/30 sec");

                    Console.WriteLine();

                    // Quest timer and state
                    if (timerReader.TryReadQuestData(
                        out int questState,
                        out double elapsedSeconds,
                        out error))
                    {
                        Console.WriteLine($"Quest State : {GetQuestStateName(questState)}");
                        Console.WriteLine($"Quest Timer : {FormatTime(elapsedSeconds)}");
                    }
                    else
                    {
                        Console.WriteLine("QUEST TIMER READ FAILED");
                        Console.WriteLine(error);
                    }

                    Console.WriteLine();

                    // Faint counter
                    if (questReader.TryReadDeaths(
                        out int deaths,
                        out int maxDeaths,
                        out error))
                    {
                        Console.WriteLine("--------------------------------");
                        Console.WriteLine(" FAINT COUNTER");
                        Console.WriteLine("--------------------------------");
                        Console.WriteLine($"Faints     : {deaths}");
                        Console.WriteLine($"Max Faints : {maxDeaths}");
                        Console.WriteLine($"Display    : {deaths} / {maxDeaths}");
                        Console.WriteLine("Read Status: SUCCESS");
                    }
                    else
                    {
                        Console.WriteLine("--------------------------------");
                        Console.WriteLine(" FAINT COUNTER");
                        Console.WriteLine("--------------------------------");
                        Console.WriteLine("Read Status: FAILED");
                        Console.WriteLine(error);
                    }

                    Console.WriteLine();

                    // Monster reader regression check
                    if (monsterReader.TryReadMonsters(
                        out IReadOnlyList<MhwMonsterInfo> monsters,
                        out error))
                    {
                        Console.WriteLine("--------------------------------");
                        Console.WriteLine($"MONSTERS FOUND: {monsters.Count}");

                        foreach (MhwMonsterInfo monster in monsters)
                        {
                            Console.WriteLine(
                                $"{monster.Data.MonsterName} | " +
                                $"HP {monster.Data.CurrentHp:N0}/" +
                                $"{monster.Data.MaxHp:N0}");
                        }
                    }
                    else
                    {
                        Console.WriteLine("MONSTER READ FAILED");
                        Console.WriteLine(error);
                    }

                    Console.WriteLine();

                    // Party member details
                    Console.WriteLine("--------------------------------");
                    Console.WriteLine(" PARTY MEMBERS");
                    Console.WriteLine("--------------------------------");

                    if (partyReader.TryReadPartyMembers(
                        out IReadOnlyList<MhwPartyMemberDamage> partyMembers,
                        out error))
                    {
                        Console.WriteLine($"Party Members: {partyMembers.Count}");

                        foreach (MhwPartyMemberDamage member in partyMembers)
                        {
                            double averageDps = 0;

                            // Use the actual quest elapsed time, not monitor uptime.
                            if (timerReader.TryReadQuestData(
                                out _,
                                out double questElapsed,
                                out _)
                                && questElapsed > 0)
                            {
                                averageDps = member.TotalDamage / questElapsed;
                            }

                            Console.WriteLine();
                            Console.WriteLine(
                                $"[{member.Slot + 1}] {member.Name}");

                            Console.WriteLine(
                                $"    Weapon       : {member.Weapon}");

                            Console.WriteLine(
                                $"    HR           : {member.HunterRank}");

                            Console.WriteLine(
                                $"    MR           : {member.MasterRank}");

                            Console.WriteLine(
                                $"    Total Damage : {member.TotalDamage:N0}");

                            Console.WriteLine(
                                $"    Average DPS  : {averageDps:N1}");
                        }

                        Console.WriteLine();
                        Console.WriteLine("Read Status: SUCCESS");
                    }
                    else
                    {
                        Console.WriteLine("Read Status: FAILED");
                        Console.WriteLine(error);
                    }


                    Console.WriteLine();
                    Console.WriteLine("ACCESS: READ ONLY");

                    Thread.Sleep(1000);
                }

                stopwatch.Stop();

                Console.WriteLine();
                Console.WriteLine("================================");
                Console.WriteLine(" QUEST DATA TEST FINISHED");
                Console.WriteLine("================================");
                Console.WriteLine("ACCESS: READ ONLY");
            }

            Console.WriteLine("Memory handle released.");
        }

        private static bool TryReadPointer(
            ProcessMemoryReader memory,
            ulong address,
            out ulong pointer,
            out string error)
        {
            pointer = 0;
            error = string.Empty;

            if (!memory.TryReadBytes(
                address,
                8,
                out byte[] bytes,
                out error))
            {
                return false;
            }

            pointer = BitConverter.ToUInt64(bytes, 0);
            return true;
        }

        private static void DumpPointerTargets(
            ProcessMemoryReader memory,
            ulong structureAddress)
        {
            const int structureSize = 0x80;

            DumpMemory(memory, structureAddress, structureSize);

            Console.WriteLine();
            Console.WriteLine("========== POINTER TARGETS ==========");

            for (int offset = 0; offset < structureSize; offset += 8)
            {
                ulong address = structureAddress + (ulong)offset;

                if (!TryReadPointer(
                    memory,
                    address,
                    out ulong pointer,
                    out _))
                {
                    continue;
                }

                // Heap pointer range. Ignore executable/module addresses.
                if (pointer < 0x10000 ||
                    pointer > 0x00007FFFFFFFFFFF)
                {
                    continue;
                }

                Console.WriteLine();
                Console.WriteLine(
                    $"Candidate +0x{offset:X2} => 0x{pointer:X}");

                DumpMemory(memory, pointer, 0x100);
            }

            Console.WriteLine();
            Console.WriteLine("========== END POINTER TARGETS ==========");
        }

        private static void TracePointerChain(
            ProcessMemoryReader memory,
            string name,
            ulong rootAddress,
            int[] offsets)
        {
            Console.WriteLine();
            Console.WriteLine($"[{name}]");
            Console.WriteLine($"Root: 0x{rootAddress:X}");

            ulong address = rootAddress;

            for (int i = 0; i < offsets.Length; i++)
            {
                if (!memory.TryReadBytes(
                    address,
                    8,
                    out byte[] bytes,
                    out string error))
                {
                    Console.WriteLine(
                        $"Step {i + 1}: READ FAILED at 0x{address:X} | {error}");
                    return;
                }

                ulong pointer = BitConverter.ToUInt64(bytes, 0);

                Console.WriteLine(
                    $"Step {i + 1}: " +
                    $"Read [0x{address:X}] = 0x{pointer:X} | " +
                    $"Offset = 0x{offsets[i]:X}");

                if (pointer < 0x10000 ||
                    pointer > 0x00007FFFFFFFFFFF)
                {
                    Console.WriteLine("Chain stopped: invalid pointer.");
                    return;
                }

                address = pointer + (ulong)offsets[i];
            }

            Console.WriteLine($"Final Address: 0x{address:X}");
        }

        private static string GetQuestStateName(int state)
        {
            return state switch
            {
                0 => "NONE",
                1 => "READY",
                2 => "IN QUEST",
                3 => "SUCCESS",
                4 => "COMPLETED",
                5 => "FAILED",
                6 => "ABANDONED",
                7 => "QUIT",
                _ => "UNKNOWN"
            };
        }

        private static string FormatTime(double seconds)
        {
            TimeSpan time = TimeSpan.FromSeconds(
                Math.Max(0, seconds));

            return time.TotalHours >= 1
                ? time.ToString(@"hh\:mm\:ss")
                : time.ToString(@"mm\:ss");
        }
        private static void DumpMemory(
            ProcessMemoryReader memory,
            ulong address,
            int length)
        {
            Console.WriteLine();
            Console.WriteLine($"Memory Dump: 0x{address:X}");

            if (!memory.TryReadBytes(
                address, length, out byte[] bytes, out string error))
            {
                Console.WriteLine($"READ FAILED: {error}");
                return;
            }

            for (int i = 0; i < bytes.Length; i += 8)
            {
                int count = Math.Min(8, bytes.Length - i);
                byte[] chunk = new byte[count];
                Array.Copy(bytes, i, chunk, 0, count);

                string hex = BitConverter.ToString(chunk).Replace("-", " ");
                Console.WriteLine($"+0x{i:X3}: {hex}");
            }
        }

        private static void DumpPartyEntries(
            ProcessMemoryReader memory,
            ulong partyArrayAddress)
        {
            const int entrySize = 0x58;
            const int memberCount = 4;

            Console.WriteLine();
            Console.WriteLine("========== PARTY ENTRY STRUCTURES ==========");

            for (int slot = 0; slot < memberCount; slot++)
            {
                ulong entryAddress =
                    partyArrayAddress + ((ulong)slot * entrySize);

                Console.WriteLine();
                Console.WriteLine($"HUNTER SLOT {slot + 1}");
                Console.WriteLine($"Entry Address: 0x{entryAddress:X}");

                if (!memory.TryReadBytes(
                    entryAddress,
                    entrySize,
                    out byte[] bytes,
                    out string error))
                {
                    Console.WriteLine($"READ FAILED: {error}");
                    continue;
                }

                for (int offset = 0; offset < entrySize; offset += 8)
                {
                    ulong value =
                        BitConverter.ToUInt64(bytes, offset);

                    Console.WriteLine(
                        $"+0x{offset:X2}: " +
                        $"{BitConverter.ToString(bytes, offset, 8).Replace("-", " ")}" +
                        $" | U64: 0x{value:X16}");
                }
            }

            Console.WriteLine();
            Console.WriteLine("========== END PARTY ENTRIES ==========");
        }
    }
    
}
