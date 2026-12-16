
using System;
using System.Buffers.Binary;

using JoanHunter.Memory;

namespace JoanHunter.Game
{
    public sealed class MhwQuestTimerReader
    {
        // MHW Build 421810
        private const ulong QuestDataAddressRva = 0x0500ED30;

        private const ulong QuestTimerOffset = 0x13180;
        private const ulong QuestStateOffset = 0x54;

        private readonly ProcessMemoryReader _memory;
        private readonly ulong _moduleBaseAddress;

        private static readonly uint[] MaxQuestTimers =
        {
            54000,
            72000,
            108000,
            126000,
            180000
        };

        public MhwQuestTimerReader(
            ProcessMemoryReader memory,
            MhwGameSessionInfo session)
        {
            _memory = memory;
            _moduleBaseAddress = session.ModuleBaseAddress;
        }

        public bool TryReadQuestData(
            out int questState,
            out double elapsedSeconds,
            out string error)
        {
            questState = 0;
            elapsedSeconds = 0;
            error = string.Empty;

            // 1. Quest data root
            ulong rootAddress =
                _moduleBaseAddress + QuestDataAddressRva;

            // 2. Read quest data pointer
            if (!TryReadPointer(
                rootAddress,
                out ulong questDataPointer,
                out error))
            {
                error = $"QUEST DATA POINTER FAILED: {error}";
                return false;
            }

            // 3. Read quest state
            ulong stateAddress =
                questDataPointer + QuestStateOffset;

            if (!_memory.TryReadBytes(
                stateAddress,
                4,
                out byte[] stateBytes,
                out error))
            {
                error = $"QUEST STATE READ FAILED: {error}";
                return false;
            }

            int state =
                BinaryPrimitives.ReadInt32LittleEndian(stateBytes);

            if (state < 0 || state > 7)
            {
                error = $"UNKNOWN QUEST STATE: {state}";
                return false;
            }

            questState = state;

            // 4. Resolve timer pointer
            ulong timerAddress =
                questDataPointer + QuestTimerOffset;

            // 5. Read remaining timer
            if (!_memory.TryReadBytes(
                timerAddress,
                8,
                out byte[] timerBytes,
                out error))
            {
                error = $"QUEST TIMER READ FAILED: {error}";
                return false;
            }

            ulong timerRaw =
                BinaryPrimitives.ReadUInt64LittleEndian(timerBytes);

            // 6. Read maximum quest timer
            if (!_memory.TryReadBytes(
                timerAddress + 0x10,
                4,
                out byte[] maxTimerBytes,
                out error))
            {
                error = $"QUEST MAX TIMER READ FAILED: {error}";
                return false;
            }

            uint maxTimerRaw =
                BinaryPrimitives.ReadUInt32LittleEndian(maxTimerBytes);

            // 7. Match HunterPie's ApproximateHigh behavior
            uint maxTimer = FindMaxQuestTimer(maxTimerRaw);

            // 8. Convert remaining time and maximum time to seconds
            double remainingSeconds = timerRaw / 60.0;
            double maxSeconds = maxTimer / 60.0;

            // 9. Calculate elapsed time
            elapsedSeconds = Math.Max(
                0,
                maxSeconds - remainingSeconds
            );

            return true;
        }

        public bool TryReadQuestState(
            out int questState,
            out string error)
        {
            return TryReadQuestData(
                out questState,
                out _,
                out error
            );
        }

        private bool TryReadPointer(
            ulong address,
            out ulong pointer,
            out string error)
        {
            pointer = 0;
            error = string.Empty;

            if (!_memory.TryReadBytes(
                address,
                8,
                out byte[] bytes,
                out error))
            {
                return false;
            }

            pointer =
                BinaryPrimitives.ReadUInt64LittleEndian(bytes);

            if (pointer < 0x10000 ||
                pointer > 0x00007FFFFFFFFFFF)
            {
                error = $"INVALID POINTER: 0x{pointer:X}";
                return false;
            }

            return true;
        }

        private static uint FindMaxQuestTimer(uint value)
        {
            foreach (uint candidate in MaxQuestTimers)
            {
                if (candidate >= value)
                    return candidate;
            }

            return value;
        }
    }
}
