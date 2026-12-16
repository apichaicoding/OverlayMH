
using System;
using System.Buffers.Binary;

using JoanHunter.Memory;

namespace JoanHunter.Game
{
    public sealed class MhwQuestDataReader
    {
        // MHW Build 421810
        private const ulong QuestDataAddressRva = 0x0500ED30;

        // HunterPie: QUEST_EXTRA_DATA_OFFSETS
        private const ulong QuestExtraDataOffset = 0x17370;

        // MHWQuestDataStructure
        private const int MaxDeathsOffset = 0x0;
        private const int DeathsOffset = 0x4;
        private const int StructureSize = 8;

        private readonly ProcessMemoryReader _memory;
        private readonly ulong _moduleBaseAddress;

        public MhwQuestDataReader(
            ProcessMemoryReader memory,
            MhwGameSessionInfo session)
        {
            _memory = memory;
            _moduleBaseAddress = session.ModuleBaseAddress;
        }

        public bool TryReadDeaths(
            out int deaths,
            out int maxDeaths,
            out string error)
        {
            deaths = 0;
            maxDeaths = 0;
            error = string.Empty;

            // 1. Quest data root
            ulong rootAddress =
                _moduleBaseAddress + QuestDataAddressRva;

            // 2. Read root pointer
            if (!TryReadPointer(
                rootAddress,
                out ulong questDataPointer,
                out error))
            {
                error = $"QUEST DATA POINTER FAILED: {error}";
                return false;
            }

            // 3. Resolve extra quest data address
            ulong extraDataAddress =
                questDataPointer + QuestExtraDataOffset;

            // 4. Read MHWQuestDataStructure
            if (!_memory.TryReadBytes(
                extraDataAddress,
                StructureSize,
                out byte[] data,
                out error))
            {
                error = $"QUEST EXTRA DATA READ FAILED: {error}";
                return false;
            }

            // 5. Parse structure
            maxDeaths =
                BinaryPrimitives.ReadInt32LittleEndian(
                    data.AsSpan(MaxDeathsOffset, 4));

            deaths =
                BinaryPrimitives.ReadInt32LittleEndian(
                    data.AsSpan(DeathsOffset, 4));

            // 6. Validate values
            if (maxDeaths < 0 || maxDeaths > 99 ||
                deaths < 0 || deaths > 99)
            {
                deaths = 0;
                maxDeaths = 0;
                error = "INVALID QUEST DEATH DATA";
                return false;
            }

            return true;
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
    }
}
